using System.Collections.Generic;
using UnityEngine;

/// Handles player input for bridge construction: placing points, connecting bars, deleting, and previewing builds.
public class BridgeBuilder : MonoBehaviour
{
    /// Determines which prefab/action a left click should perform.
    public enum BuildMode
    {
        Road,
        Steel,
        Delete
    }

    [Header("Scene References")]
    [SerializeField] private Camera buildCamera;
    [SerializeField] private BridgeSimulator bridgeSimulator;
    [SerializeField] private LayerMask pointLayerMask;
    [SerializeField] private LayerMask buildPanelLayerMask;

    [Header("Prefabs")]
    [SerializeField] private Point pointPrefab;
    [SerializeField] private Bar roadBarPrefab;
    [SerializeField] private Bar steelBarPrefab;

    [Header("Parents")]
    [SerializeField] private Transform pointParent;
    [SerializeField] private Transform barParent;

    [Header("Grid")]
    [SerializeField] private float gridSize = 1f;

    [Header("State")]
    [SerializeField] private BuildMode currentMode = BuildMode.Road;

    // Grid lookup prevents multiple Point objects from occupying the same snapped position.
    private readonly Dictionary<Vector2Int, Point> pointsByGrid = new();

    // Tracks bars created through this builder. Public queries still scan the scene to include pre-placed bars.
    private readonly List<Bar> bars = new();

    private Point selectedPoint;
    private Bar previewBar;
    private Point previewEndPoint;

    private void Awake()
    {
        if (buildCamera == null)
        {
            buildCamera = Camera.main;
        }

        // Include points already placed in the scene before play mode starts.
        CacheExistingPoints();
    }

    private void Update()
    {
        // Space toggles between edit mode and physics simulation.
        if (Input.GetKeyDown(KeyCode.Space) && bridgeSimulator != null)
        {
            if (bridgeSimulator.IsSimulating)
            {
                bridgeSimulator.StopSimulation();
            }
            else
            {
                CancelSelection();
                bridgeSimulator.StartSimulation();
            }
        }

        // Building is disabled during simulation so the static build data cannot drift from the runtime copy.
        if (bridgeSimulator != null && bridgeSimulator.IsSimulating)
        {
            HidePreviewBar();
            return;
        }

        if (buildCamera == null)
        {
            return;
        }

        HandleModeSwitch();

        if (Input.GetMouseButtonDown(0))
        {
            HandleLeftClick();
        }

        if (Input.GetMouseButtonDown(1))
        {
            CancelSelection();
        }

        UpdatePreviewBar();
    }

    /// Maps number keys to the active build tool.
    private void HandleModeSwitch()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) currentMode = BuildMode.Road;
        if (Input.GetKeyDown(KeyCode.Alpha2)) currentMode = BuildMode.Steel;
        if (Input.GetKeyDown(KeyCode.Alpha3)) currentMode = BuildMode.Delete;
    }

    /// Handles the main build click, prioritizing existing points before creating a new grid point.
    private void HandleLeftClick()
    {
        Point clickedPoint = TryGetClickedPoint();

        if (currentMode == BuildMode.Delete)
        {
            if (clickedPoint != null)
            {
                DeletePointOrConnection(clickedPoint);
            }
            return;
        }

        if (clickedPoint != null)
        {
            HandlePointClicked(clickedPoint);
            return;
        }

        Vector2Int gridPosition;
        if (!TryGetMouseGridPosition(out gridPosition))
        {
            return;
        }

        Point point = GetOrCreatePoint(gridPosition);
        HandlePointClicked(point);
    }

    /// Reuses an existing snapped point or instantiates a new one at the requested grid coordinate.
    private Point GetOrCreatePoint(Vector2Int gridPosition)
    {
        if (pointsByGrid.TryGetValue(gridPosition, out Point existingPoint))
        {
            return existingPoint;
        }

        Vector3 worldPosition = new Vector3(gridPosition.x * gridSize, gridPosition.y * gridSize, 0f);
        Point newPoint = Instantiate(pointPrefab, worldPosition, Quaternion.identity, pointParent);
        pointsByGrid.Add(gridPosition, newPoint);

        return newPoint;
    }

    /// Converts the mouse position to the nearest grid coordinate by raycasting against the build panel.
    private bool TryGetMouseGridPosition(out Vector2Int gridPosition)
    {
        gridPosition = default;

        Ray ray = buildCamera.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, 1000f, buildPanelLayerMask))
        {
            return false;
        }

        gridPosition = new Vector2Int(
            Mathf.RoundToInt(hit.point.x / gridSize),
            Mathf.RoundToInt(hit.point.y / gridSize)
        );
        return true;
    }

    /// Snaps a world-space position onto the builder grid while keeping bars on the 2D plane.
    private Vector3 SnapToGrid(Vector3 worldPosition)
    {
        float x = Mathf.Round(worldPosition.x / gridSize) * gridSize;
        float y = Mathf.Round(worldPosition.y / gridSize) * gridSize;
        return new Vector3(x, y, 0f);
    }

    /// Placeholder for delete-mode behavior. This is where point/bar removal should be implemented.
    private void DeletePointOrConnection(Point point)
    {

    }

    /// Selects a first point, cancels when clicking it again, or connects it to a second point.
    private void HandlePointClicked(Point point)
    {
        if (selectedPoint == null)
        {
            selectedPoint = point;
            return;
        }

        if (selectedPoint == point)
        {
            CancelSelection();
            return;
        }

        CreateBar(selectedPoint, point, currentMode);
        CancelSelection();
    }

    /// Instantiates a road or steel bar and registers it with both endpoint points.
    private void CreateBar(Point a, Point b, BuildMode mode)
    {
        if (!CanCreateBar(a, b, mode))
        {
            return;
        }

        Bar prefab = mode == BuildMode.Steel ? steelBarPrefab : roadBarPrefab;
        Bar bar = Instantiate(prefab, barParent);
        bar.Initialize(a, b, mode);

        bars.Add(bar);
        a.RegisterBar(bar);
        b.RegisterBar(bar);
    }

    /// Raycasts against the point layer to find the point currently under the cursor.
    private Point TryGetClickedPoint()
    {
        Ray ray = buildCamera.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, 1000f, pointLayerMask))
        {
            return hit.collider.GetComponent<Point>();
        }

        return null;
    }

    /// Clears the active endpoint and removes any temporary preview bar.
    private void CancelSelection()
    {
        selectedPoint = null;
        HidePreviewBar();
    }

    /// Populates the grid lookup with points that were authored manually in the scene.
    private void CacheExistingPoints()
    {
        Point[] existingPoints = FindObjectsByType<Point>(FindObjectsSortMode.None);

        foreach (Point point in existingPoints)
        {
            Vector2Int gridPos = new Vector2Int(
                Mathf.RoundToInt(point.transform.position.x / gridSize),
                Mathf.RoundToInt(point.transform.position.y / gridSize)
            );

            if (!pointsByGrid.ContainsKey(gridPos))
            {
                pointsByGrid.Add(gridPos, point);
            }
        }
    }

    /// Validates endpoint uniqueness, duplicate connections, prefab availability, and max segment length.
    private bool CanCreateBar(Point a, Point b, BuildMode mode)
    {
        if (a == null || b == null || a == b)
        {
            return false;
        }

        if (a.HasConnectionTo(b))
        {
            return false;
        }

        Bar prefab = mode == BuildMode.Steel ? steelBarPrefab : roadBarPrefab;
        if (prefab == null)
        {
            return false;
        }

        float distance = Vector3.Distance(a.transform.position, b.transform.position);
        return distance <= prefab.MaxLength;
    }

    /// Updates the temporary bar from the selected point to the hovered point or snapped mouse position.
    private void UpdatePreviewBar()
    {
        if (selectedPoint == null || currentMode == BuildMode.Delete)
        {
            HidePreviewBar();
            return;
        }

        Point hoveredPoint = TryGetClickedPoint();
        Vector3 endPosition;

        if (hoveredPoint != null && hoveredPoint != selectedPoint)
        {
            endPosition = hoveredPoint.transform.position;
        }
        else if (TryGetMouseWorldPosition(out Vector3 mouseWorld))
        {
            endPosition = SnapToGrid(mouseWorld);
        }
        else
        {
            HidePreviewBar();
            return;
        }

        ShowPreviewBar(endPosition);
    }

    /// Raycasts against the build panel and returns the raw world point under the cursor.
    private bool TryGetMouseWorldPosition(out Vector3 worldPosition)
    {
        worldPosition = default;

        Ray ray = buildCamera.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, 1000f, buildPanelLayerMask))
        {
            return false;
        }

        worldPosition = hit.point;
        return true;
    }

    /// Lazily creates the preview bar and colors it according to whether it fits within the prefab's max length.
    private void ShowPreviewBar(Vector3 endPosition)
    {
        if (previewBar == null)
        {
            Bar prefab = currentMode == BuildMode.Steel ? steelBarPrefab : roadBarPrefab;
            if (prefab == null)
            {
                return;
            }

            previewBar = Instantiate(prefab, barParent);
            previewBar.SetPreviewMode(true);
        }

        float distance = Vector3.Distance(selectedPoint.transform.position, endPosition);
        bool valid = distance <= previewBar.MaxLength;

        previewBar.UpdatePreview(selectedPoint.transform.position, endPosition, valid);
    }

    /// Returns all unique scene points so simulation includes both runtime-built and pre-authored pieces.
    public Point[] GetAllPoints()
    {
        Point[] allPoints = FindObjectsByType<Point>(FindObjectsSortMode.None);
        List<Point> uniquePoints = new List<Point>(allPoints.Length);
        HashSet<int> seenInstanceIds = new HashSet<int>();

        foreach (Point point in allPoints)
        {
            if (point == null)
            {
                continue;
            }

            int instanceId = point.GetInstanceID();
            if (seenInstanceIds.Add(instanceId))
            {
                uniquePoints.Add(point);
            }
        }

        return uniquePoints.ToArray();
    }

    /// Returns all unique, fully initialized, non-preview bars for simulation setup.
    public Bar[] GetAllBars()
    {
        Bar[] allBars = FindObjectsByType<Bar>(FindObjectsSortMode.None);
        List<Bar> validBars = new List<Bar>(allBars.Length);
        HashSet<int> seenInstanceIds = new HashSet<int>();

        foreach (Bar bar in allBars)
        {
            if (bar == null || !bar.IsInitialized || bar.IsPreview)
            {
                continue;
            }

            int instanceId = bar.GetInstanceID();
            if (seenInstanceIds.Add(instanceId))
            {
                validBars.Add(bar);
            }
        }

        return validBars.ToArray();
    }

    /// Destroys the temporary preview object when selection ends or simulation starts.
    private void HidePreviewBar()
    {
        if (previewBar != null)
        {
            Destroy(previewBar.gameObject);
            previewBar = null;
        }
    }
}
