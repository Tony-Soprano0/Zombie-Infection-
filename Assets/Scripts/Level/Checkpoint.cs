using UnityEngine;

/// <summary>
/// COURSE CONCEPT: Checkpoints. A flag ("K" in the level text). Touching it activates it:
/// the flag turns green and waves, "Checkpoint saved" is shown, and GameManager stores the
/// checkpoint (position, score, takedowns, time, keycard, removed objects) and saves to disk.
/// </summary>
public class Checkpoint : MonoBehaviour
{
    public string levelId;
    public SpriteRenderer flag;
    public Sprite offSprite, onSpriteA, onSpriteB;
    public SpriteRenderer glow;

    public bool IsActive { get; private set; }

    /// <summary>Show as active. 'announce' = play sound and message (false when restoring from a save).</summary>
    public void SetActive(bool announce)
    {
        IsActive = true;
        if (glow != null) glow.enabled = true;
        if (announce)
        {
            AudioManager.Play(Sfx.Checkpoint);
            Fx.Burst(transform.position + Vector3.up * 1.2f, new Color(0.4f, 1f, 0.5f), 14, 4f);
        }
    }

    void Update()
    {
        if (flag == null) return;
        if (!IsActive) { flag.sprite = offSprite; return; }
        flag.sprite = Mathf.FloorToInt(Time.time * 4f) % 2 == 0 ? onSpriteA : onSpriteB;   // waving
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (IsActive) return;
        ZombieController hero = other.GetComponentInParent<ZombieController>();
        if (hero == null || GameManager.Instance == null) return;
        if (GameManager.Instance.ActivateCheckpoint(this)) SetActive(true);
    }
}
