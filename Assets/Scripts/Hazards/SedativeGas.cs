using UnityEngine;

/// <summary>Containment system: a cloud of sedative gas ("g"). Slows the hero while he is inside it.</summary>
[RequireComponent(typeof(Collider2D))]
public class SedativeGas : MonoBehaviour
{
    [Range(0.1f, 1f)] public float slowFactor = 0.45f;
    public SpriteRenderer[] puffs;
    float soundCooldown;

    void Update()
    {
        // Slowly drifting puffs so the cloud looks alive.
        for (int i = 0; i < puffs.Length; i++)
        {
            float t = Time.time * 0.8f + i * 1.7f;
            puffs[i].transform.localPosition = new Vector3(Mathf.Sin(t) * 0.35f + (i - 1) * 0.7f, Mathf.Cos(t * 1.3f) * 0.2f, 0);
            Color c = puffs[i].color;
            c.a = 0.3f + Mathf.Sin(t * 1.5f) * 0.08f;
            puffs[i].color = c;
        }
        if (soundCooldown > 0f) soundCooldown -= Time.deltaTime;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        ZombieController zc = other.GetComponentInParent<ZombieController>();
        if (zc == null) return;
        zc.ApplySlow(slowFactor);
        if (soundCooldown <= 0f) { AudioManager.Play(Sfx.Gas, 0.5f); soundCooldown = 1.5f; }
    }
}
