using UnityEngine;

/// <summary>One effect object: moves, falls a little, shrinks and fades, then removes itself.</summary>
public class FxParticle : MonoBehaviour
{
    Vector2 velocity;
    float life, age, gravity;
    bool shrink;
    Vector3 startScale;
    SpriteRenderer sr;
    TextMesh tm;
    Color startColor;

    public void Init(Vector2 v, float lifetime, float gravityAmount, bool shrinkOverTime)
    {
        velocity = v;
        life = Mathf.Max(0.01f, lifetime);
        gravity = gravityAmount;
        shrink = shrinkOverTime;
        startScale = transform.localScale;
        sr = GetComponent<SpriteRenderer>();
        tm = GetComponent<TextMesh>();
        startColor = sr != null ? sr.color : tm != null ? tm.color : Color.white;
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = age / life;
        if (t >= 1f) { Destroy(gameObject); return; }

        velocity += Vector2.down * gravity * Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        if (shrink) transform.localScale = startScale * (1f - t * 0.6f);
        Color c = startColor;
        c.a *= 1f - t * t;
        if (sr != null) sr.color = c;
        if (tm != null) tm.color = c;
    }
}
