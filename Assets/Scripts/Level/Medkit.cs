using UnityEngine;

/// <summary>Med-kit released from a crate: pops up, falls to the floor, and restores health when touched.</summary>
public class Medkit : MonoBehaviour
{
    public float heal = 40f;
    Vector2 velocity = new Vector2(1.5f, 5f);
    bool landed;

    public void Launch(Vector2 v) { velocity = v; landed = false; }

    void Update()
    {
        if (landed) { transform.localScale = Vector3.one * (0.55f + Mathf.Sin(Time.time * 5f) * 0.03f); return; }
        velocity += Vector2.down * 18f * Time.deltaTime;
        Vector2 step = velocity * Time.deltaTime;
        // Stop on the floor (raycast so it never falls through).
        if (velocity.y < 0f)
        {
            RaycastHit2D h = Physics2D.Raycast(transform.position, Vector2.down, -step.y + 0.3f, Solid.Mask);
            if (h.collider != null && !h.collider.isTrigger && h.collider.GetComponentInParent<SupplyCrate>() == null)
            {
                transform.position = new Vector3(transform.position.x, h.point.y + 0.3f, 0f);
                landed = true;
                return;
            }
        }
        if (Solid.Blocks(transform.position, new Vector2(Mathf.Sign(velocity.x), 0f), Mathf.Abs(step.x) + 0.3f)) velocity.x = 0f;
        transform.position += (Vector3)step;
        if (transform.position.y < -3f) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        ZombieHealth zh = other.GetComponentInParent<ZombieHealth>();
        if (zh == null) return;
        zh.Heal(heal);
        AudioManager.Play(Sfx.Medkit);
        Fx.Popup(transform.position, "+" + heal + " HP", new Color(1f, 0.5f, 0.5f));
        Destroy(gameObject);
    }
}
