using UnityEngine;

/// <summary>
/// A column of bars ("|" in the level text). Open (no collision) until a boss fight starts.
/// </summary>
public class BossGate : MonoBehaviour
{
    public SpriteRenderer bars;
    public BoxCollider2D col;
    public bool IsClosed { get; private set; }

    public void SetHeight(int tiles)
    {
        bars.size = new Vector2(bars.size.x, tiles);
        bars.transform.localPosition = new Vector3(0, tiles / 2f, 0);
        col.size = new Vector2(0.6f, tiles);
        col.offset = new Vector2(0, tiles / 2f);
        SetClosed(false);
    }

    public void SetClosed(bool closed)
    {
        IsClosed = closed;
        col.enabled = closed;
        bars.color = closed ? new Color(1f, 0.35f, 0.3f, 1f) : new Color(1f, 1f, 1f, 0.12f);
    }
}
