using UnityEngine;

/// Runtime physics link between two SimulationNodes.
/// Owns the DistanceJoint2D constraint and keeps a visual segment aligned with the moving nodes.
public class SimulationLink : MonoBehaviour
{
    private Bar sourceBar;
    private DistanceJoint2D distanceJoint;
    private LineRenderer lineRenderer;
    private SimulationNode startNode;
    private SimulationNode endNode;
    private float restLength;
    private float visualZ;
    private Transform visualRoot;

    /// Captures the source bar data, creates the physics constraint, and prepares the fallback line visual.
    public void Initialize(Bar bar, SimulationNode start, SimulationNode end)
    {
        sourceBar = bar;
        startNode = start;
        endNode = end;
        restLength = Vector2.Distance(start.transform.position, end.transform.position);
        visualZ = 0f;

        CreateConstraint(bar, start, end);

        GameObject visualAnchor = new GameObject("Visual");
        visualAnchor.transform.SetParent(transform, false);
        visualRoot = visualAnchor.transform;

        CreateVisual();
        UpdateVisual();
    }

    /// Replaces the simple LineRenderer with a prefab-based visual while stripping build/simulation components from it.
    public void SetVisualPrefab(GameObject prefab)
    {
        if (prefab == null || visualRoot == null)
        {
            if (lineRenderer != null)
            {
                lineRenderer.enabled = true;
            }
            return;
        }

        GameObject visualInstance = Instantiate(prefab, visualRoot);
        visualInstance.name = $"{prefab.name}_Visual";
        visualInstance.transform.localPosition = Vector3.zero;
        visualInstance.transform.localRotation = Quaternion.identity;

        // The prefab is reused for looks only; gameplay components would duplicate build data or add unwanted collisions.
        foreach (Bar bar in visualInstance.GetComponentsInChildren<Bar>(true))
        {
            Destroy(bar);
        }

        foreach (Point point in visualInstance.GetComponentsInChildren<Point>(true))
        {
            Destroy(point);
        }

        foreach (Collider collider in visualInstance.GetComponentsInChildren<Collider>(true))
        {
            Destroy(collider);
        }

        foreach (Collider2D collider2D in visualInstance.GetComponentsInChildren<Collider2D>(true))
        {
            Destroy(collider2D);
        }

        if (lineRenderer != null)
        {
            lineRenderer.enabled = false;
        }
    }

    private void LateUpdate()
    {
        // LateUpdate lets physics move the nodes first, then aligns visuals to the final frame positions.
        UpdateVisual();
    }

    private void OnDestroy()
    {
        if (distanceJoint != null)
        {
            Destroy(distanceJoint);
        }
    }

    /// Creates a simple line fallback, copying the source bar material when available.
    private void CreateVisual()
    {
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
        }

        lineRenderer.useWorldSpace = true;
        lineRenderer.positionCount = 2;
        lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;
        lineRenderer.startWidth = 0.12f;
        lineRenderer.endWidth = 0.12f;
        lineRenderer.alignment = LineAlignment.View;
        lineRenderer.enabled = true;

        if (sourceBar.TryGetComponent(out Renderer renderer))
        {
            lineRenderer.sharedMaterial = renderer.sharedMaterial;
        }
    }

    /// Keeps this link centered, rotated, scaled, and drawn between the two live simulation nodes.
    private void UpdateVisual()
    {
        if (lineRenderer == null || startNode == null || endNode == null)
        {
            return;
        }

        Vector3 startPosition = startNode.transform.position;
        Vector3 endPosition = endNode.transform.position;
        transform.position = (startPosition + endPosition) * 0.5f;

        Vector3 delta = endPosition - startPosition;
        if (delta.sqrMagnitude > Mathf.Epsilon)
        {
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        startPosition.z = visualZ;
        endPosition.z = visualZ;

        if (visualRoot != null)
        {
            visualRoot.localScale = new Vector3(delta.magnitude, 1f, 1f);
        }

        lineRenderer.SetPosition(0, startPosition);
        lineRenderer.SetPosition(1, endPosition);
    }

    /// Adds the DistanceJoint2D that holds both endpoint nodes at the bar's original rest length.
    private void CreateConstraint(Bar bar, SimulationNode start, SimulationNode end)
    {
        distanceJoint = start.gameObject.AddComponent<DistanceJoint2D>();
        distanceJoint.autoConfigureDistance = false;
        distanceJoint.connectedBody = end.CachedRigidbody;
        distanceJoint.anchor = Vector2.zero;
        distanceJoint.connectedAnchor = Vector2.zero;
        distanceJoint.distance = restLength;
        distanceJoint.maxDistanceOnly = false;
        distanceJoint.enableCollision = false;
        distanceJoint.breakForce = bar.BreakForce;
    }
}
