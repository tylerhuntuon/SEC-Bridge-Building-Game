using System.Collections.Generic;
using UnityEngine;

/// Build-mode bridge node. Points can be anchors, know which bars connect to them, and optionally snap in edit mode.
[ExecuteInEditMode]
public class Point : MonoBehaviour
{
    [SerializeField] private bool isAnchor;

    // The builder uses this list to prevent duplicate bars and to navigate from a point to its connected segments.
    private readonly List<Bar> connectedBars = new();

    public bool IsAnchor => isAnchor;
    public IReadOnlyList<Bar> ConnectedBars => connectedBars;

    // When false in edit mode, moving the point by hand snaps it to whole-number coordinates.
    public bool Runtime = true;

    private void Update()
    {
        if (Runtime == false)
        {
            if (transform.hasChanged == true)
            {
                transform.hasChanged = false;
                transform.position = Vector3Int.RoundToInt(transform.position);
            }
        }
    }

    /// Checks whether any registered bar already connects this point to the supplied point.
    public bool HasConnectionTo(Point other)
    {
        foreach (Bar bar in connectedBars)
        {
            if (bar != null && bar.Connects(this, other))
            {
                return true;
            }
        }
        return false;
    }

    /// Adds a bar to this point's connection list if it is not already present.
    public void RegisterBar(Bar bar)
    {
        if (!connectedBars.Contains(bar))
        {
            connectedBars.Add(bar);
        }
    }

    /// Removes a bar reference when a connection is deleted or destroyed.
    public void UnregisterBar(Bar bar)
    {
        connectedBars.Remove(bar);
    }
}
