using UnityEngine;

/// <summary>
/// Containment system: a vertical laser barrier ("x"). It switches on and off; while on it hurts.
/// It flickers for half a second before switching on, so the player can time the run.
/// </summary>
public class LaserGrid : MonoBehaviour
{
    public float onTime = 1.6f;
    public float offTime = 1.8f;
    public float damage = 20f;
    public float startOffset;
    public SpriteRenderer beam;
    public SpriteRenderer glow;
    public SpriteRenderer topEmitter;
    public BoxCollider2D zone;

    public bool IsOn { get; private set; }
    float clock;

    public void SetHeight(int tiles)
    {
        beam.size = new Vector2(beam.size.x, tiles);
        beam.transform.localPosition = new Vector3(0, tiles / 2f, 0);
        glow.transform.localScale = new Vector3(1.4f, tiles + 0.5f, 1f);
        glow.transform.localPosition = new Vector3(0, tiles / 2f, 0);
        topEmitter.transform.localPosition = new Vector3(0, tiles, 0);
        zone.size = new Vector2(0.35f, tiles);
        zone.offset = new Vector2(0, tiles / 2f);
    }

    void Start() { clock = startOffset; }

    void Update()
    {
        clock += Time.deltaTime;
        float cycle = onTime + offTime;
        float t = clock % cycle;
        bool wasOn = IsOn;
        IsOn = t < onTime;
        bool warning = !IsOn && cycle - t < 0.5f;

        float a = IsOn ? 0.95f : warning ? (Mathf.FloorToInt(Time.time * 20f) % 2 == 0 ? 0.5f : 0.1f) : 0.06f;
        beam.color = new Color(1f, 0.15f, 0.25f, a);
        glow.color = new Color(1f, 0.1f, 0.2f, a * 0.35f);
        if (IsOn && !wasOn && IsVisible()) AudioManager.Play(Sfx.LaserCharge, 0.25f);
    }

    bool IsVisible()
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        Vector3 v = cam.WorldToViewportPoint(transform.position);
        return v.x > -0.1f && v.x < 1.1f;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!IsOn) return;
        ZombieHealth zh = other.GetComponentInParent<ZombieHealth>();
        if (zh != null) zh.TakeDamage(damage, transform.position.x, "Laser grid");   // ZombieHealth's invulnerability limits repeat hits
    }
}
