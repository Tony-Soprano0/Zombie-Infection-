using UnityEngine;

/// <summary>Serum vial: floats along the route like a coin. Touch to collect (score).</summary>
public class Vial : MonoBehaviour
{
    public string levelId;
    public int score = 50;
    Vector3 basePos;
    float phase;

    void Start()
    {
        basePos = transform.position;
        phase = transform.position.x * 0.7f;
    }

    void Update()
    {
        transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 3f + phase) * 0.08f;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<ZombieController>() == null) return;
        GameManager gm = GameManager.Instance;
        if (gm != null) { gm.MarkRemoved(levelId); gm.CollectVials(1, score); }
        AudioManager.Play(Sfx.Vial, 0.7f);
        Fx.Burst(transform.position, new Color(0.4f, 1f, 0.5f), 6, 2.5f);
        Destroy(gameObject);
    }
}
