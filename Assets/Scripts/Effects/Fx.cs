using UnityEngine;

/// <summary>
/// Cosmetic effects made from sprites: sparks, flashes, glows and floating "+100" text.
/// Nothing in the game rules depends on it.
/// </summary>
public class Fx : MonoBehaviour
{
    public static Fx Instance { get; private set; }

    public Sprite glowSprite;
    public Sprite sparkSprite;
    public Font popupFont;

    void Awake() { Instance = this; }

    /// <summary>Sparks flying outwards (hits, pickups). No gore.</summary>
    public static void Burst(Vector2 position, Color color, int count = 8, float speed = 4f)
    {
        if (Instance == null) return;
        for (int i = 0; i < count; i++)
        {
            Vector2 v = Random.insideUnitCircle.normalized * speed * Random.Range(0.4f, 1f) + Vector2.up * 1.5f;
            Instance.Spawn(Instance.sparkSprite, position, color, Random.Range(0.06f, 0.13f), 0.45f, v, 2.5f);
        }
        Instance.Spawn(Instance.glowSprite, position, color * new Color(1, 1, 1, 0.6f), 1f, 0.15f, Vector2.zero, 0f);
    }

    /// <summary>A short bright glow (muzzle flash, explosion core).</summary>
    public static void Flash(Vector2 position, Color color, float size = 0.8f, float life = 0.08f)
    {
        if (Instance == null) return;
        Instance.Spawn(Instance.glowSprite, position, color, size, life, Vector2.zero, 0f);
    }

    /// <summary>A permanent soft light (lamps). Parented to 'parent' so it is removed with the level.</summary>
    public static void Glow(Transform parent, Vector3 position, Color color, float size)
    {
        if (Instance == null) return;
        GameObject go = new GameObject("Glow");
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = Vector3.one * size;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Instance.glowSprite;
        sr.color = color;
        sr.sortingOrder = -5;
    }

    /// <summary>Floating text such as "+100" that rises and fades.</summary>
    public static void Popup(Vector2 position, string text, Color color)
    {
        if (Instance == null || Instance.popupFont == null) return;
        GameObject go = new GameObject("Popup");
        go.transform.position = position;
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.font = Instance.popupFont;
        tm.text = text;
        tm.fontSize = 48;
        tm.characterSize = 0.06f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = color;
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = Instance.popupFont.material;
        mr.sortingOrder = 50;
        go.AddComponent<FxParticle>().Init(Vector2.up * 1.6f, 0.9f, 0f, false);
    }

    void Spawn(Sprite sprite, Vector2 position, Color color, float size, float life, Vector2 velocity, float gravity)
    {
        if (sprite == null) return;
        GameObject go = new GameObject("fx");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * size;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 40;
        go.AddComponent<FxParticle>().Init(velocity, life, gravity, true);
    }
}
