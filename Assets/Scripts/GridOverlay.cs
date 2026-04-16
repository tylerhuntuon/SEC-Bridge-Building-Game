using UnityEngine;

/// Keeps a grid plane positioned, rotated, and scaled to fill an orthographic camera view.
public class GridOverlay : MonoBehaviour
{
    public Camera targetCamera;
    public float distanceFromCamera;

    private void LateUpdate()
    {
        if (targetCamera == null)
        {
            return;
        }

        // Place the grid just in front of the camera so it stays visually locked to the build view.
        transform.position = targetCamera.transform.position + targetCamera.transform.forward * distanceFromCamera;

        // Match the camera rotation so the grid remains parallel to the view plane.
        transform.rotation = targetCamera.transform.rotation;

        // Orthographic height is half-size, so double it and apply aspect ratio to cover the full view.
        float height = targetCamera.orthographicSize * 2f;
        float width = height * targetCamera.aspect;

        transform.localScale = new Vector3(width, height, 1f);
    }
}
