using UnityEngine;

/// <summary>
/// A platform that slides left and right. Kinematic Rigidbody2D moved with MovePosition in FixedUpdate.
/// The hero adds Velocity to his own speed while standing on it, so he rides along.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class MovingPlatform : MonoBehaviour
{
    [Tooltip("How many tiles to the right it travels before coming back.")]
    public float travel = 6f;
    public float speed = 2.2f;
    public SpriteRenderer body;

    public Vector2 Velocity { get; private set; }

    Rigidbody2D rb;
    Vector2 start;
    float t;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        start = rb.position;
    }

    public void SetWidth(int tiles)
    {
        GetComponent<BoxCollider2D>().size = new Vector2(tiles, 0.5f);
        GetComponent<BoxCollider2D>().offset = new Vector2(0, 0.25f);
        if (body != null) body.size = new Vector2(tiles, body.size.y);
    }

    void FixedUpdate()
    {
        // Ping-pong between start and start + travel, easing at the ends.
        t += Time.fixedDeltaTime * speed / Mathf.Max(0.1f, travel);
        float k = (1f - Mathf.Cos(t * Mathf.PI)) * 0.5f;      // 0..1..0 smoothly
        Vector2 target = start + new Vector2(travel * k, 0f);
        Velocity = (target - rb.position) / Time.fixedDeltaTime;
        rb.MovePosition(target);
    }
}
