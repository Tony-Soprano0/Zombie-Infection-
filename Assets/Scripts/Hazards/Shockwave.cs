using UnityEngine;

/// <summary>
/// Adam Smasher's ground slam sends one of these along the floor in each direction.
/// It is low (about 0.7 units), so the hero can jump over it.
/// </summary>
public class Shockwave : MonoBehaviour
{
    public float speed = 8f;
    public float damage = 20f;
    public float maxDistance = 16f;
    public SpriteRenderer sprite;

    float dir = 1f;
    float travelled;
    bool hit;

    public void Launch(float direction, float waveSpeed)
    {
        dir = Mathf.Sign(direction);
        speed = waveSpeed;
        if (sprite != null) sprite.flipX = dir < 0;
    }

    void Update()
    {
        float step = speed * Time.deltaTime;
        Vector2 pos = transform.position;

        // Stop at walls.
        if (Solid.Blocks(pos + Vector2.up * 0.3f, new Vector2(dir, 0), step + 0.3f)) { Destroy(gameObject); return; }

        transform.position = pos + new Vector2(dir * step, 0);
        travelled += step;

        if (!hit)
        {
            foreach (Collider2D c in Physics2D.OverlapBoxAll(pos + new Vector2(0, 0.35f), new Vector2(0.7f, 0.7f), 0f))
            {
                ZombieHealth zh = c.GetComponentInParent<ZombieHealth>();
                if (zh != null) { zh.TakeDamage(damage, pos.x, "Smasher's shockwave"); hit = true; break; }
            }
        }

        // Fade out near the end.
        if (sprite != null)
        {
            Color col = sprite.color;
            col.a = Mathf.Clamp01((maxDistance - travelled) / 3f);
            sprite.color = col;
        }
        if (travelled >= maxDistance) Destroy(gameObject);
    }
}
