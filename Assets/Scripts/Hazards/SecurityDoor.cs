using UnityEngine;

/// <summary>
/// Containment system: a locked door ("C"). Opens when the hero touches it while holding the keycard
/// that a guard ("Y") drops. Stays open after a checkpoint (its id is remembered).
/// </summary>
public class SecurityDoor : MonoBehaviour
{
    public string levelId;
    public SpriteRenderer panel;
    public SpriteRenderer lockIcon;
    public BoxCollider2D col;
    float messageCooldown;
    bool opening;
    float openT;

    public void SetHeight(int tiles)
    {
        panel.size = new Vector2(panel.size.x, tiles);
        panel.transform.localPosition = new Vector3(0, tiles / 2f, 0);
        col.size = new Vector2(0.9f, tiles);
        col.offset = new Vector2(0, tiles / 2f);
        lockIcon.transform.localPosition = new Vector3(0, Mathf.Min(1.2f, tiles / 2f), 0);
    }

    void Update()
    {
        if (messageCooldown > 0f) messageCooldown -= Time.deltaTime;
        if (opening)
        {
            // Slide down into the floor.
            openT += Time.deltaTime;
            transform.position += Vector3.down * Time.deltaTime * 4f;
            if (openT > 1.5f) Destroy(gameObject);
        }
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        if (opening) return;
        if (collision.collider.GetComponentInParent<ZombieController>() == null) return;
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (gm.HasKeycard)
        {
            opening = true;
            col.enabled = false;
            gm.SetKeycard(false);
            gm.MarkRemoved(levelId);
            AudioManager.Play(Sfx.Door);
            ScoreEvents.RaiseMessage("Security door opened");
        }
        else if (messageCooldown <= 0f)
        {
            AudioManager.Play(Sfx.Locked);
            ScoreEvents.RaiseMessage("LOCKED - a guard on this floor carries the keycard");
            messageCooldown = 3f;
        }
    }
}
