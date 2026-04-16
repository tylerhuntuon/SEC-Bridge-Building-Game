using UnityEngine;

/// Represents one buildable bridge segment between two points.
/// Stores both construction rules, such as max length, and the visual state used while building.
public class Bar : MonoBehaviour
{
    /// Separates road pieces from support steel so the simulator can apply loads and choose visuals correctly.
    public enum BarType
    {
        Road,
        Steel
    }

    [Header("Build Rules")]
    [SerializeField] private float maxLength = 4f;

    [Header("Simulation Settings")]
    [SerializeField] private float stiffness = 50000f;
    [SerializeField] private float damping = 5000f;
    [SerializeField] private float breakForce = 50000f;

    [Header("Preview Visuals")]
    [SerializeField] private Renderer[] renderers;
    [SerializeField] private Material validPreviewMaterial;
    [SerializeField] private Material invalidPreviewMaterial;

    private Point startPoint;
    private Point endPoint;
    private BarType type;
    private bool isPreview;

    public Point StartPoint => startPoint;
    public Point EndPoint => endPoint;
    public BarType Type => type;
    public float MaxLength => maxLength;
    public float Stiffness => stiffness;
    public float Damping => damping;
    public float BreakForce => breakForce;
    public bool IsPreview => isPreview;
    public bool IsInitialized => startPoint != null && endPoint != null;

    /// Current world-space distance between the endpoints. Returns zero for uninitialized preview/placeholder bars.
    public float CurrentLength => startPoint != null && endPoint != null
        ? Vector3.Distance(startPoint.transform.position, endPoint.transform.position)
        : 0f;

    /// Assigns the two endpoints and material type, then immediately stretches the visual mesh between them.
    public void Initialize(Point start, Point end, BridgeBuilder.BuildMode mode)
    {
        startPoint = start;
        endPoint = end;
        type = mode == BridgeBuilder.BuildMode.Steel ? BarType.Steel : BarType.Road;

        RefreshVisual();
    }

    private void LateUpdate()
    {
        // Keep built bars attached if their points move in edit mode or during future gameplay changes.
        if (!isPreview && startPoint != null && endPoint != null)
        {
            RefreshVisual();
        }
    }

    /// Returns true when this bar joins the two supplied points, regardless of direction.
    public bool Connects(Point a, Point b)
    {
        return (startPoint == a && endPoint == b) || (startPoint == b && endPoint == a);
    }

    /// Finds the endpoint on the opposite side of this bar from the supplied point.
    public Point GetOtherPoint(Point point)
    {
        if (point == startPoint)
        {
            return endPoint;
        }

        if (point == endPoint)
        {
            return startPoint;
        }

        return null;
    }

    private void RefreshVisual()
    {
        if (startPoint == null || endPoint == null)
        {
            return;
        }

        RefreshVisual(startPoint.transform.position, endPoint.transform.position);
    }

    /// Positions this object halfway between two points, rotates it to face the endpoint, and stretches its local X axis.
    private void RefreshVisual(Vector3 a, Vector3 b)
    {
        Vector3 delta = b - a;
        if (delta.sqrMagnitude <= Mathf.Epsilon)
        {
            return;
        }

        transform.position = (a + b) * 0.5f;
        transform.right = delta.normalized;

        Vector3 scale = transform.localScale;
        scale.x = delta.magnitude;
        transform.localScale = scale;
    }

    /// Marks this bar as temporary so builder queries and simulation setup can ignore it.
    public void SetPreviewMode(bool preview)
    {
        isPreview = preview;
    }

    /// Updates the temporary build preview and swaps to valid/invalid feedback materials.
    public void UpdatePreview(Vector3 start, Vector3 end, bool valid)
    {
        RefreshVisual(start, end);

        if (renderers != null && renderers.Length > 0)
        {
            Material material = valid ? validPreviewMaterial : invalidPreviewMaterial;
            if (material != null)
            {
                foreach (Renderer renderer in renderers)
                {
                    renderer.sharedMaterial = material;
                }
            }
        }
    }
}
