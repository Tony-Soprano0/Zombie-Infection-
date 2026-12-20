using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// COURSE CONCEPT: UI + events (CRC: HUDController).
/// The ONLY class that writes to HUD controls. Health, score, takedowns, keycard, vials, boss bar and
/// messages arrive as ScoreEvents; the timer is POLLED every frame from GameManager.TimeLeft.
/// Health bar = Image type Filled; fill = (float)current / max (cast first, or int division gives 0).
/// </summary>
public class HUDController : MonoBehaviour
{
    [Header("Health")]
    public Image healthFill;
    public Image healthFillDelayed;     // white "damage taken" bar that catches up slowly
    public Text healthText;

    [Header("Top bar")]
    public Text scoreText;
    public Text takedownText;
    public Text floorText;
    public Text timerText;
    public Text vialText;
    public Image keycardIcon;

    [Header("Boss")]
    public GameObject bossPanel;
    public Text bossName;
    public Image bossFill;

    [Header("Messages")]
    public Text messageText;
    public CanvasGroup messageGroup;

    float messageTimer;
    float targetFill = 1f;
    int shownScore, targetScore;

    void OnEnable()
    {
        ScoreEvents.HealthChanged += OnHealth;
        ScoreEvents.ScoreChanged += OnScore;
        ScoreEvents.TakedownsChanged += OnTakedowns;
        ScoreEvents.FloorStarted += OnFloor;
        ScoreEvents.Message += OnMessage;
        ScoreEvents.BossHealthChanged += OnBoss;
        ScoreEvents.KeycardChanged += OnKeycard;
        ScoreEvents.VialsChanged += OnVials;
    }

    void OnDisable()
    {
        ScoreEvents.HealthChanged -= OnHealth;
        ScoreEvents.ScoreChanged -= OnScore;
        ScoreEvents.TakedownsChanged -= OnTakedowns;
        ScoreEvents.FloorStarted -= OnFloor;
        ScoreEvents.Message -= OnMessage;
        ScoreEvents.BossHealthChanged -= OnBoss;
        ScoreEvents.KeycardChanged -= OnKeycard;
        ScoreEvents.VialsChanged -= OnVials;
    }

    void Awake()
    {
        if (bossPanel != null) bossPanel.SetActive(false);
        if (messageGroup != null) messageGroup.alpha = 0f;
        if (keycardIcon != null) keycardIcon.enabled = false;
    }

    void Update()
    {
        // ---- Timer: polled every frame ----
        GameManager gm = GameManager.Instance;
        if (gm != null && timerText != null)
        {
            float t = Mathf.Max(0f, gm.TimeLeft);
            int m = Mathf.FloorToInt(t / 60f), s = Mathf.FloorToInt(t % 60f);
            timerText.text = m.ToString("0") + ":" + s.ToString("00");
            bool low = t < 30f;
            timerText.color = low && Mathf.FloorToInt(Time.unscaledTime * 4f) % 2 == 0 ? new Color(1f, 0.3f, 0.3f) : (low ? new Color(1f, 0.6f, 0.4f) : Color.white);
        }

        // ---- Smooth bars / counters ----
        if (healthFillDelayed != null)
            healthFillDelayed.fillAmount = Mathf.MoveTowards(healthFillDelayed.fillAmount, targetFill, Time.unscaledDeltaTime * 0.6f);
        if (shownScore != targetScore)
        {
            shownScore = (int)Mathf.MoveTowards(shownScore, targetScore, Mathf.Max(1f, Mathf.Abs(targetScore - shownScore) * 8f * Time.unscaledDeltaTime));
            scoreText.text = shownScore.ToString("D5");
        }

        // ---- Message fade ----
        if (messageTimer > 0f)
        {
            messageTimer -= Time.unscaledDeltaTime;
            messageGroup.alpha = Mathf.Clamp01(messageTimer / 0.4f);
        }
    }

    void OnHealth(float current, float max)
    {
        targetFill = max > 0f ? (float)current / max : 0f;
        healthFill.fillAmount = targetFill;
        healthFill.color = Color.Lerp(new Color(1f, 0.25f, 0.25f), new Color(0.45f, 1f, 0.35f), targetFill);
        if (healthFillDelayed != null && healthFillDelayed.fillAmount < targetFill) healthFillDelayed.fillAmount = targetFill;
        if (healthText != null) healthText.text = Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(max);
    }

    void OnScore(int score)
    {
        targetScore = score;
        if (score < shownScore) { shownScore = score; scoreText.text = score.ToString("D5"); }
    }

    void OnTakedowns(int done, int required)
    {
        takedownText.text = Mathf.Min(done, 999) + "/" + required;
        takedownText.color = done >= required ? new Color(0.45f, 1f, 0.45f) : Color.white;
    }

    void OnFloor(int floor, string area)
    {
        floorText.text = "FLOOR " + floor + "  <color=#8FA3C7>" + area.ToUpper() + "</color>";
    }

    void OnVials(int vials)
    {
        if (vialText != null) vialText.text = "x" + vials.ToString("00");
    }

    void OnKeycard(bool has)
    {
        if (keycardIcon != null) keycardIcon.enabled = has;
    }

    void OnBoss(string name, float current, float max)
    {
        if (bossPanel == null) return;
        bool show = max > 0f && current > 0f;
        bossPanel.SetActive(show);
        if (!show) return;
        bossName.text = name.ToUpper();
        bossFill.fillAmount = (float)current / max;
    }

    void OnMessage(string text)
    {
        if (messageText == null) return;
        messageText.text = text;
        messageTimer = 2.8f;
        messageGroup.alpha = 1f;
    }
}
