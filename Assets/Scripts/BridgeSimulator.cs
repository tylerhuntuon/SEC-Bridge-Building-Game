using UnityEngine;
using System.Collections.Generic;

/// Builds a temporary physics copy of the bridge, runs the 2D simulation, and restores the editable bridge afterward.
public class BridgeSimulator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BridgeBuilder bridgeBuilder;
    [SerializeField] private Transform simulationRoot;

    [Header("Prefabs")]
    [SerializeField] private SimulationNode simulationNodePrefab;
    [SerializeField] private SimulationLink simulationLinkPrefab;
    [SerializeField] private GameObject roadVisualPrefab;
    [SerializeField] private GameObject steelVisualPrefab;

    [Header("Simulation")]
    [SerializeField] private float defaultNodeMass = 0.25f;
    [SerializeField] private Vector2 gravity = new Vector2(0f, -9.81f);

    [Header("Load Test")]
    [SerializeField] private bool applyTestLoad;
    [SerializeField] private Transform loadTestPoint;
    [SerializeField] private float loadForce = 100f;
    [SerializeField] private float maxLoadDistance = 2f;

    // Maps editable bridge points to their runtime physics clones.
    private readonly Dictionary<Point, SimulationNode> runtimeNodes = new();

    // Everything spawned for simulation is tracked so StopSimulation can cleanly remove it.
    private readonly List<GameObject> spawnedObjects = new();

    // Build-mode renderers/colliders are disabled during simulation and restored with their original enabled state.
    private readonly List<RendererState> hiddenRenderers = new();
    private readonly List<ColliderState> hiddenColliders = new();
    private readonly List<Collider2DState> hiddenColliders2D = new();

    private Vector2 previousGravity;
    private bool gravityCached;

    public bool IsSimulating { get; private set; }

    private void Awake()
    {
        if (bridgeBuilder == null)
        {
            bridgeBuilder = FindFirstObjectByType<BridgeBuilder>();
        }
    }

    private void FixedUpdate()
    {
        if (!IsSimulating || !applyTestLoad || loadTestPoint == null || bridgeBuilder == null)
        {
            return;
        }

        ApplyLoadToNearestRoad(loadTestPoint.position);
    }

    /// Creates physics nodes and constraints from the editable bridge, then hides the editable objects.
    public void StartSimulation()
    {
        if (IsSimulating)
        {
            return;
        }

        if (bridgeBuilder == null)
        {
            Debug.LogWarning("BridgeSimulator needs a BridgeBuilder reference.", this);
            return;
        }

        EnsureSimulationRoot();
        CacheAndApplyPhysicsSettings();

        Point[] points = bridgeBuilder.GetAllPoints();
        Bar[] bars = bridgeBuilder.GetAllBars();

        HideBuildBridge(points, bars);
        CreateRuntimeNodes(points);
        CreateRuntimeLinks(bars);

        IsSimulating = true;
    }

    /// Removes the runtime physics copy and re-enables the editable build bridge.
    public void StopSimulation()
    {
        if (!IsSimulating)
        {
            return;
        }

        for (int i = spawnedObjects.Count - 1; i >= 0; i--)
        {
            if (spawnedObjects[i] != null)
            {
                Destroy(spawnedObjects[i]);
            }
        }

        spawnedObjects.Clear();
        runtimeNodes.Clear();
        ShowBuildBridge();
        RestorePhysicsSettings();
        IsSimulating = false;
    }

    /// Creates a parent transform for simulation-only objects when one was not assigned in the scene.
    private void EnsureSimulationRoot()
    {
        if (simulationRoot != null)
        {
            return;
        }

        GameObject root = new GameObject("SimulationRoot");
        simulationRoot = root.transform;
    }

    /// Clones each editable point into a Rigidbody2D-backed simulation node.
    private void CreateRuntimeNodes(Point[] points)
    {
        foreach (Point point in points)
        {
            if (point == null)
            {
                continue;
            }

            if (runtimeNodes.ContainsKey(point))
            {
                continue;
            }

            SimulationNode nodeInstance;
            if (simulationNodePrefab != null)
            {
                nodeInstance = Instantiate(
                    simulationNodePrefab,
                    point.transform.position,
                    Quaternion.identity,
                    simulationRoot);
            }
            else
            {
                GameObject nodeObject = new GameObject($"SimNode_{point.name}");
                nodeObject.transform.SetParent(simulationRoot);
                nodeObject.transform.position = point.transform.position;
                nodeInstance = nodeObject.AddComponent<SimulationNode>();
            }

            nodeInstance.Initialize(point, defaultNodeMass);
            runtimeNodes.Add(point, nodeInstance);
            spawnedObjects.Add(nodeInstance.gameObject);
        }
    }

    /// Converts every editable bar into a DistanceJoint2D constraint and matching runtime visual.
    private void CreateRuntimeLinks(Bar[] bars)
    {
        foreach (Bar bar in bars)
        {
            if (bar == null || !bar.IsInitialized)
            {
                continue;
            }

            Point startPoint = bar.StartPoint;
            Point endPoint = bar.EndPoint;

            if (startPoint == null || endPoint == null)
            {
                continue;
            }

            if (!runtimeNodes.TryGetValue(startPoint, out SimulationNode startNode) ||
                !runtimeNodes.TryGetValue(endPoint, out SimulationNode endNode))
            {
                continue;
            }

            SimulationLink linkInstance;
            if (simulationLinkPrefab != null)
            {
                linkInstance = Instantiate(simulationLinkPrefab, simulationRoot);
            }
            else
            {
                GameObject linkObject = new GameObject($"SimLink_{bar.name}");
                linkObject.transform.SetParent(simulationRoot);
                linkInstance = linkObject.AddComponent<SimulationLink>();
            }

            linkInstance.Initialize(bar, startNode, endNode);
            GameObject visualPrefab = bar.Type == Bar.BarType.Steel ? steelVisualPrefab : roadVisualPrefab;
            linkInstance.SetVisualPrefab(visualPrefab);
            spawnedObjects.Add(linkInstance.gameObject);
        }
    }

    /// Applies a downward test force to the nearest road segment, split between endpoints by hit position.
    private void ApplyLoadToNearestRoad(Vector3 worldPosition)
    {
        Bar[] bars = bridgeBuilder.GetAllBars();
        Bar nearestBar = null;
        float nearestDistance = float.MaxValue;
        Vector2 loadPosition = worldPosition;

        foreach (Bar bar in bars)
        {
            if (bar == null || !bar.IsInitialized || bar.Type != Bar.BarType.Road)
            {
                continue;
            }

            Vector2 start = bar.StartPoint.transform.position;
            Vector2 end = bar.EndPoint.transform.position;
            Vector2 nearestPoint = GetClosestPointOnSegment(start, end, loadPosition);
            float distance = Vector2.Distance(loadPosition, nearestPoint);

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestBar = bar;
            }
        }

        if (nearestBar == null || nearestDistance > maxLoadDistance)
        {
            return;
        }

        if (!runtimeNodes.TryGetValue(nearestBar.StartPoint, out SimulationNode startNode) ||
            !runtimeNodes.TryGetValue(nearestBar.EndPoint, out SimulationNode endNode))
        {
            return;
        }

        Vector2 startPosition = nearestBar.StartPoint.transform.position;
        Vector2 endPosition = nearestBar.EndPoint.transform.position;
        Vector2 segment = endPosition - startPosition;
        float segmentLengthSqr = segment.sqrMagnitude;

        if (segmentLengthSqr <= Mathf.Epsilon)
        {
            return;
        }

        // t is the normalized position along the road, so force can be distributed between both endpoints.
        float t = Mathf.Clamp01(Vector2.Dot(loadPosition - startPosition, segment) / segmentLengthSqr);
        Vector2 downwardForce = Vector2.down * loadForce;

        if (startNode.CachedRigidbody.bodyType == RigidbodyType2D.Dynamic)
        {
            startNode.CachedRigidbody.AddForce(downwardForce * (1f - t));
        }

        if (endNode.CachedRigidbody.bodyType == RigidbodyType2D.Dynamic)
        {
            endNode.CachedRigidbody.AddForce(downwardForce * t);
        }
    }

    /// Projects a point onto a finite line segment and clamps the result to the segment endpoints.
    private Vector2 GetClosestPointOnSegment(Vector2 segmentStart, Vector2 segmentEnd, Vector2 point)
    {
        Vector2 segment = segmentEnd - segmentStart;
        float sqrLength = segment.sqrMagnitude;

        if (sqrLength <= Mathf.Epsilon)
        {
            return segmentStart;
        }

        float t = Mathf.Clamp01(Vector2.Dot(point - segmentStart, segment) / sqrLength);
        return segmentStart + segment * t;
    }

    /// Stores the current global Physics2D gravity once, then applies the simulator's configured gravity.
    private void CacheAndApplyPhysicsSettings()
    {
        if (!gravityCached)
        {
            previousGravity = Physics2D.gravity;
            gravityCached = true;
        }

        Physics2D.gravity = gravity;
    }

    /// Restores the scene's original Physics2D gravity after simulation ends.
    private void RestorePhysicsSettings()
    {
        if (!gravityCached)
        {
            return;
        }

        Physics2D.gravity = previousGravity;
    }

    /// Hides edit-mode bridge visuals and colliders so only the runtime physics copy is visible/interactable.
    private void HideBuildBridge(Point[] points, Bar[] bars)
    {
        hiddenRenderers.Clear();
        hiddenColliders.Clear();
        hiddenColliders2D.Clear();

        foreach (Point point in points)
        {
            if (point == null)
            {
                continue;
            }

            CacheAndDisable(point.GetComponentsInChildren<Renderer>(true));
            CacheAndDisable(point.GetComponentsInChildren<Collider>(true));
            CacheAndDisable(point.GetComponentsInChildren<Collider2D>(true));
        }

        foreach (Bar bar in bars)
        {
            if (bar == null)
            {
                continue;
            }

            CacheAndDisable(bar.GetComponentsInChildren<Renderer>(true));
            CacheAndDisable(bar.GetComponentsInChildren<Collider>(true));
            CacheAndDisable(bar.GetComponentsInChildren<Collider2D>(true));
        }
    }

    /// Re-applies the exact enabled/disabled state each build component had before simulation began.
    private void ShowBuildBridge()
    {
        foreach (RendererState state in hiddenRenderers)
        {
            if (state.Renderer != null)
            {
                state.Renderer.enabled = state.WasEnabled;
            }
        }

        foreach (ColliderState state in hiddenColliders)
        {
            if (state.Collider != null)
            {
                state.Collider.enabled = state.WasEnabled;
            }
        }

        foreach (Collider2DState state in hiddenColliders2D)
        {
            if (state.Collider != null)
            {
                state.Collider.enabled = state.WasEnabled;
            }
        }

        hiddenRenderers.Clear();
        hiddenColliders.Clear();
        hiddenColliders2D.Clear();
    }

    /// Records renderer state before disabling it for the simulation pass.
    private void CacheAndDisable(Renderer[] renderers)
    {
        foreach (Renderer renderer in renderers)
        {
            if (renderer == null)
            {
                continue;
            }

            hiddenRenderers.Add(new RendererState(renderer, renderer.enabled));
            renderer.enabled = false;
        }
    }

    /// Records 3D collider state before disabling it for the simulation pass.
    private void CacheAndDisable(Collider[] colliders)
    {
        foreach (Collider collider in colliders)
        {
            if (collider == null)
            {
                continue;
            }

            hiddenColliders.Add(new ColliderState(collider, collider.enabled));
            collider.enabled = false;
        }
    }

    /// Records 2D collider state before disabling it for the simulation pass.
    private void CacheAndDisable(Collider2D[] colliders)
    {
        foreach (Collider2D collider in colliders)
        {
            if (collider == null)
            {
                continue;
            }

            hiddenColliders2D.Add(new Collider2DState(collider, collider.enabled));
            collider.enabled = false;
        }
    }

    /// Small immutable snapshot for restoring renderer enabled states after simulation.
    private readonly struct RendererState
    {
        public RendererState(Renderer renderer, bool wasEnabled)
        {
            Renderer = renderer;
            WasEnabled = wasEnabled;
        }

        public Renderer Renderer { get; }
        public bool WasEnabled { get; }
    }

    /// Small immutable snapshot for restoring 3D collider enabled states after simulation.
    private readonly struct ColliderState
    {
        public ColliderState(Collider collider, bool wasEnabled)
        {
            Collider = collider;
            WasEnabled = wasEnabled;
        }

        public Collider Collider { get; }
        public bool WasEnabled { get; }
    }

    /// Small immutable snapshot for restoring 2D collider enabled states after simulation.
    private readonly struct Collider2DState
    {
        public Collider2DState(Collider2D collider, bool wasEnabled)
        {
            Collider = collider;
            WasEnabled = wasEnabled;
        }

        public Collider2D Collider { get; }
        public bool WasEnabled { get; }
    }
}
