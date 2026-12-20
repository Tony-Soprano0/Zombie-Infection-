using UnityEngine;

/// <summary>The lift at the right end of each floor: the goal. Locked until enough staff are down.</summary>
public class Lift : MonoBehaviour
{
    public SpriteRenderer door, doorTop, light;
    public Sprite closedSprite, closedTopSprite, openSprite, openTopSprite;
    float messageCooldown;

    void Update()
    {
        if (messageCooldown > 0f) messageCooldown -= Time.deltaTime;
        GameManager gm = GameManager.Instance;
        bool open = gm != null && gm.LiftUnlocked;
        door.sprite = open ? openSprite : closedSprite;
        doorTop.sprite = open ? openTopSprite : closedTopSprite;
        if (light != null)
        {
            Color c = open ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.25f, 0.2f);
            c.a = 0.35f + 0.15f * Mathf.Sin(Time.time * 4f);
            light.color = c;
        }
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (other.GetComponentInParent<ZombieController>() == null) return;
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        if (gm.LiftUnlocked) gm.PlayerReachedLift();
        else if (messageCooldown <= 0f)
        {
            gm.PlayerReachedLift();      // shows the "locked" message
            messageCooldown = 2.5f;
        }
    }
}
