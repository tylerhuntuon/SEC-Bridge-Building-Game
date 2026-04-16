using UnityEngine;

/// Runtime physics representation of a build-mode Point.
/// Adds and configures the Rigidbody2D/Collider2D needed by the bridge simulation.
public class SimulationNode : MonoBehaviour
{
    private Point sourcePoint;
    private Rigidbody2D cachedRigidbody;
    private CircleCollider2D cachedCollider;

    public Point SourcePoint => sourcePoint;
    public Rigidbody2D CachedRigidbody => cachedRigidbody;
    public CircleCollider2D CachedCollider => cachedCollider;

    /// Connects this simulation node back to its source point and prepares its physics components.
    public void Initialize(Point point, float mass)
    {
        sourcePoint = point;
        cachedRigidbody = GetComponent<Rigidbody2D>();

        if (cachedRigidbody == null)
        {
            cachedRigidbody = gameObject.AddComponent<Rigidbody2D>();
        }

        cachedCollider = GetComponent<CircleCollider2D>();
        if (cachedCollider == null)
        {
            cachedCollider = gameObject.AddComponent<CircleCollider2D>();
        }

        cachedCollider.radius = 0.15f;
        cachedRigidbody.mass = mass;
        cachedRigidbody.gravityScale = 1f;
        cachedRigidbody.linearDamping = 0.2f;
        cachedRigidbody.angularDamping = 0.2f;
        cachedRigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;
        cachedRigidbody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // Anchors become immovable supports; regular points are dynamic and can fall under gravity/load.
        if (sourcePoint != null && sourcePoint.IsAnchor)
        {
            cachedRigidbody.bodyType = RigidbodyType2D.Static;
        }
        else
        {
            cachedRigidbody.bodyType = RigidbodyType2D.Dynamic;
        }
    }
}
