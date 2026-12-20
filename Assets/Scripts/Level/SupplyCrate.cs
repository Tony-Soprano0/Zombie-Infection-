using UnityEngine;

/// <summary>
/// Supply crate ("?" or "M" in the level text). Hit it from below with the head (like a Mario block)
/// to release serum vials (score) or a med-kit (health). After that it stays as an empty block.
/// </summary>
public class SupplyCrate : MonoBehaviour
{
    public string levelId;
    public bool containsMedkit;
    public int vialCount = 3;
    public SpriteRenderer body;
    public Sprite fullSprite, usedSprite;
    public GameObject medkitPrefab;

    public bool Used { get; private set; }
    float bumpTimer;
    Vector3 basePos;

    void Start()
    {
        basePos = body.transform.localPosition;
    }

    public void SetUsed()
    {
        Used = true;
        if (body != null) body.sprite = usedSprite;
    }

    /// <summary>Called by ZombieController when his head hits the crate from below.</summary>
    public void Hit()
    {
        bumpTimer = 0.18f;
        if (Used) { AudioManager.Play(Sfx.Crate, 0.5f); return; }

        SetUsed();
        AudioManager.Play(Sfx.Crate);
        GameManager gm = GameManager.Instance;
        if (gm != null) gm.MarkRemoved(levelId);

        Vector3 top = transform.position + Vector3.up * 0.9f;
        if (containsMedkit)
        {
            GameObject m = Instantiate(medkitPrefab, top, Quaternion.identity, transform.parent);
            Medkit kit = m.GetComponent<Medkit>();
            if (kit != null) kit.Launch(new Vector2(1.8f, 5f));
            ScoreEvents.RaiseMessage("MED-KIT!");
        }
        else
        {
            // Vials pop out and are collected straight away (like Mario's coin blocks).
            for (int i = 0; i < vialCount; i++) Fx.Popup(top + Vector3.up * (0.3f * i), "+50", new Color(0.5f, 1f, 0.6f));
            if (gm != null) gm.CollectVials(vialCount, 50);
            Fx.Burst(top, new Color(0.4f, 1f, 0.5f), 12, 4f);
            AudioManager.Play(Sfx.Vial);
        }
    }

    void Update()
    {
        // Little bump animation.
        if (bumpTimer > 0f)
        {
            bumpTimer -= Time.deltaTime;
            float k = Mathf.Sin(Mathf.Clamp01(1f - bumpTimer / 0.18f) * Mathf.PI);
            body.transform.localPosition = basePos + Vector3.up * 0.25f * k;
        }
    }
}
