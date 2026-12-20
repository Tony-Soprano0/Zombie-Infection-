using UnityEngine;

/// <summary>
/// COURSE CONCEPT: Camera. Orthographic camera (Size 5.625 = 1080 px / 2 / 96 px per unit) that follows
/// the hero with a little look-ahead, and stops at the level edges so nothing outside the level is shown.
/// Also adds screen shake.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothTime = 0.15f;
    public float lookAhead = 2.5f;
    public float verticalOffset = 1.5f;

    [HideInInspector] public float levelWidth = 100f;
    [HideInInspector] public float levelHeight = 14f;

    static CameraFollow instance;
    Camera cam;
    Vector3 velocity;
    float lookX;
    float shakeStrength, shakeTime, shakeDuration;

    void Awake()
    {
        instance = this;
        cam = GetComponent<Camera>();
    }

    public void SnapToTarget()
    {
        if (target == null) return;
        transform.position = Clamp(new Vector3(target.position.x, target.position.y + verticalOffset, -10f));
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Look ahead in the direction the hero is moving.
        Rigidbody2D rb = target.GetComponent<Rigidbody2D>();
        float vx = rb != null ? rb.linearVelocity.x : 0f;
        lookX = Mathf.Lerp(lookX, Mathf.Clamp(vx / 6f, -1f, 1f) * lookAhead, Time.deltaTime * 2f);

        Vector3 desired = new Vector3(target.position.x + lookX, target.position.y + verticalOffset, -10f);
        if (lockedX.HasValue) desired.x = lockedX.Value;      // boss fight: show the whole arena
        Vector3 basePos = Vector3.SmoothDamp(transform.position - ShakeOffset(false), desired, ref velocity, smoothTime);
        basePos = Clamp(basePos);
        transform.position = basePos + ShakeOffset(true);
    }

    /// <summary>Keeps the view inside the level (or centred if the level is smaller than the view).</summary>
    Vector3 Clamp(Vector3 p)
    {
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        p.x = levelWidth <= halfW * 2f ? levelWidth / 2f : Mathf.Clamp(p.x, halfW, levelWidth - halfW);
        p.y = levelHeight <= halfH * 2f ? levelHeight / 2f : Mathf.Clamp(p.y, halfH, levelHeight - halfH);
        p.z = -10f;
        return p;
    }

    Vector3 lastShake;
    Vector3 ShakeOffset(bool advance)
    {
        if (!advance) return lastShake;
        if (shakeTime > 0f)
        {
            shakeTime -= Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(shakeTime / shakeDuration);
            lastShake = (Vector3)(Random.insideUnitCircle * shakeStrength * k);
        }
        else lastShake = Vector3.zero;
        return lastShake;
    }

    float? lockedX;

    /// <summary>Hold the camera on a fixed x (boss arenas). Pass null to follow the hero again.</summary>
    public static void LockX(float? x)
    {
        if (instance != null) instance.lockedX = x;
    }

    public static void Shake(float strength, float duration = 0.2f)
    {
        if (instance == null) return;
        if (instance.shakeTime > 0f && strength < instance.shakeStrength) return;
        instance.shakeStrength = strength;
        instance.shakeDuration = duration;
        instance.shakeTime = duration;
    }
}
