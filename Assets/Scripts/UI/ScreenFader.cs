using UnityEngine;
using UnityEngine.UI;

/// <summary>Fades the screen in from black when a scene starts.</summary>
public class ScreenFader : MonoBehaviour
{
    public Image image;
    public float duration = 0.5f;
    float t;

    void Start()
    {
        image.enabled = true;
        image.color = Color.black;
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        float a = 1f - Mathf.Clamp01(t / duration);
        image.color = new Color(0, 0, 0, a);
        if (a <= 0f) { image.enabled = false; enabled = false; }
    }
}
