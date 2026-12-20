using UnityEngine;

/// <summary>
/// Enemy bullet. Flies in a straight line, damages the Subject through ZombieHealth, stops at walls.
/// Guards fire LOW (about knee height) so the hero can jump over the shots.
/// Uses a short raycast each frame so fast bullets never skip through walls.
/// </summary>
public class Projectile : MonoBehaviour
{
    Vector2 direction;
    float speed, damage, rangeLeft;
    string cause = "Shot";

    public void Launch(Vector2 dir, float projectileSpeed, float projectileDamage, float range, string deathCause = "Shot")
    {
        direction = dir.normalized;
        speed = projectileSpeed;
        damage = projectileDamage;
        rangeLeft = range;
        cause = deathCause;
        transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    void Update()
    {
        float step = speed * Time.deltaTime;
        Vector2 pos = transform.position;

        // Hit the hero? (small circle around the bullet)
        foreach (Collider2D c in Physics2D.OverlapCircleAll(pos, 0.12f))
        {
            ZombieHealth zh = c.GetComponentInParent<ZombieHealth>();
            if (zh != null)
            {
                zh.TakeDamage(damage, pos.x, cause);
                Fx.Burst(pos, new Color(1f, 0.6f, 0.3f), 5, 2.5f);
                Destroy(gameObject);
                return;
            }
        }
        // Hit a wall?
        RaycastHit2D wall = Physics2D.Raycast(pos, direction, step, Solid.Mask);
        if (wall.collider != null && !wall.collider.isTrigger)
        {
            Fx.Burst(wall.point, new Color(1f, 0.85f, 0.4f), 4, 2.5f);
            Destroy(gameObject);
            return;
        }

        transform.position = pos + direction * step;
        rangeLeft -= step;
        if (rangeLeft <= 0f) Destroy(gameObject);
    }
}
