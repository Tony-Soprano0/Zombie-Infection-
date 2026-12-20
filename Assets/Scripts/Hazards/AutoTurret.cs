using UnityEngine;

/// <summary>
/// Containment system: a gun turret ("U"). Fires at the hero when he is in range and visible,
/// with a red warning glow before each shot. Destroyable with Scratch / Bite.
/// </summary>
public class AutoTurret : MonoBehaviour, IDamageable
{
    public string levelId;
    public float range = 9f;
    public float fireCooldown = 1.6f;
    public float warningTime = 0.45f;
    public float damage = 12f;
    public float projectileSpeed = 8f;
    public float maxHealth = 40f;
    public int scoreValue = 150;

    public Projectile projectilePrefab;
    public Transform barrel;
    public SpriteRenderer body;
    public SpriteRenderer eye;

    float health;
    float nextFire;
    float flash;

    void Awake()
    {
        health = maxHealth;
        nextFire = Time.time + 1.5f;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (flash > 0f) { flash -= Time.deltaTime; if (flash <= 0f) body.color = Color.white; }
        if (gm == null || !gm.IsPlaying || gm.Hero == null) return;

        Vector2 muzzle = barrel.position;
        Vector2 target = (Vector2)gm.Hero.transform.position + Vector2.up * 0.6f;
        Vector2 to = target - muzzle;
        bool canSee = to.magnitude < range && Solid.HasLineOfSight(muzzle, target);

        if (canSee)
        {
            float angle = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            barrel.rotation = Quaternion.Euler(0, 0, angle);
        }

        // Warning glow just before firing.
        float untilShot = nextFire - Time.time;
        eye.color = canSee && untilShot < warningTime ? new Color(1f, 0.2f, 0.2f, 1f) : new Color(1f, 0.4f, 0.3f, 0.35f);

        if (canSee && Time.time >= nextFire)
        {
            nextFire = Time.time + fireCooldown;
            Vector2 dir = to.normalized;
            Projectile p = Instantiate(projectilePrefab, muzzle + dir * 0.5f, Quaternion.identity, transform.parent);
            p.Launch(dir, projectileSpeed, damage, range + 3f, "Auto turret");
            Fx.Flash(muzzle + dir * 0.55f, new Color(1f, 0.7f, 0.3f), 0.8f, 0.07f);
            AudioManager.Play(Sfx.TurretShot, 0.5f);
        }
        else if (!canSee && Time.time >= nextFire) nextFire = Time.time + 0.3f;
    }

    public void TakeDamage(float amount)
    {
        health -= amount;
        body.color = new Color(1f, 0.5f, 0.5f);
        flash = 0.08f;
        AudioManager.Play(Sfx.MetalHit, 0.7f);
        if (health > 0f) return;

        Fx.Burst(transform.position + Vector3.up * 0.5f, new Color(1f, 0.6f, 0.2f), 22, 6f);
        Fx.Flash(transform.position + Vector3.up * 0.5f, new Color(1f, 0.7f, 0.3f), 3f, 0.25f);
        Fx.Popup(transform.position + Vector3.up, "+" + scoreValue, Color.white);
        AudioManager.Play(Sfx.Explosion);
        CameraFollow.Shake(0.2f, 0.25f);
        GameManager gm = GameManager.Instance;
        if (gm != null) { gm.AddScore(scoreValue); gm.MarkRemoved(levelId); }
        Destroy(gameObject);
    }
}
