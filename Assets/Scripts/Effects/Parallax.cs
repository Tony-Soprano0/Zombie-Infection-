using UnityEngine;

/// <summary>
/// Background layer that moves slower than the camera, which makes it look far away.
/// factor 0 = glued to the camera (infinitely far), 1 = fixed in the world (as close as the level).
/// A tiled layer stretches itself so it always covers the whole level.
/// </summary>
public class Parallax : MonoBehaviour
{
    [Range(0f, 1f)] public float factor = 0.2f;
    [Tooltip("How much the layer follows the camera up and down.")]
    public float yFollow = 0.9f;
    public float baseY = 5.625f;

    Transform cam;
    CameraFollow follow;
    SpriteRenderer sr;
    const float Margin = 30f;

    void Start()
    {
        cam = Camera.main.transform;
        follow = cam.GetComponent<CameraFollow>();
        sr = GetComponent<SpriteRenderer>();
    }

    void LateUpdate()
    {
        if (cam == null) return;
        float originX = cam.position.x * (1f - factor);
        float centerOffset = 0f;
        if (sr != null && sr.drawMode == SpriteDrawMode.Tiled)
        {
            // Cover everything the camera can see over the whole level.
            float width = (follow != null ? follow.levelWidth : 200f) * factor + Margin * 2f + 40f;
            if (Mathf.Abs(sr.size.x - width) > 0.5f) sr.size = new Vector2(width, sr.size.y);
            centerOffset = -Margin + width / 2f;
        }
        transform.position = new Vector3(originX + centerOffset, baseY + (cam.position.y - 5.625f) * yFollow, transform.position.z);
    }
}
