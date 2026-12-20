using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// COURSE CONCEPT: Menus + scene flow (CRC: ScreenManager).
/// Shows and hides the panels of whichever scene it is in, and handles every menu button:
///   Main Menu : Continue (only with a save), New Game (asks first if a save exists), Level Select
///               (unlocked floors only), Settings (music / SFX sliders, saved), Quit.
///   Gameplay  : story / memory fragment, pause (Resume, Restart floor, Settings, Main Menu),
///               boss intro, level complete (Next floor).
///   Game Over : Retry from checkpoint, Restart floor, Main Menu.  Victory: New Game, Main Menu.
/// Fields that a scene doesn't use are simply left empty.
/// </summary>
public class ScreenManager : MonoBehaviour
{
    [Header("Main menu")]
    public GameObject mainPanel;
    public Button continueButton, newGameButton, levelSelectButton, settingsButton, quitButton;
    public Text continueInfo;
    public GameObject confirmPanel;
    public Button confirmYes, confirmNo;
    public GameObject levelSelectPanel;
    public Button[] levelButtons;
    public Button levelBackButton;
    public Text bestScoreText;

    [Header("Settings (any scene)")]
    public GameObject settingsPanel;
    public Slider musicSlider, sfxSlider;
    public Button settingsBackButton;

    [Header("Gameplay")]
    public GameObject storyPanel;
    public Text storyTitle, storyLabel, storyBody;
    public Button storyContinue;
    public GameObject pausePanel;
    public Button resumeButton, pauseRestartButton, pauseSettingsButton, pauseMenuButton;
    public GameObject bossIntroPanel;
    public Text bossIntroName, bossIntroSubtitle;
    public GameObject levelCompletePanel;
    public Text completeTitle, completeStats;
    public Button nextFloorButton, completeMenuButton;
    public GameObject dimmer;

    [Header("Game Over / Victory")]
    public GameObject resultPanel;
    public Text resultTitle, resultBody, resultScore;
    public Button retryCheckpointButton, restartFloorButton, resultMenuButton, playAgainButton;

    GameObject settingsReturnPanel;
    bool storyIntroStep;
    FloorData storyFloor;

    const string IntroText =
        "Night City. A sealed research tower, forty floors under the neon.\n\n" +
        "They called it Project Lazarus: a virus that rewrites the body. You were the test subject. " +
        "Tonight the containment failed and you woke up hungry, fast and very angry.\n\n" +
        "Seven floors stand between you and the roof. The staff will run. Security will shoot. " +
        "Adam Smasher is waiting near the top, and the Director who signed your papers is right behind him.";

    void Awake()
    {
        if (bossIntroPanel != null) bossIntroPanel.SetActive(false);
        Wire(continueButton, OnContinue);
        Wire(newGameButton, OnNewGame);
        Wire(levelSelectButton, () => Show(levelSelectPanel, FirstUnlockedLevelButton()));
        Wire(settingsButton, () => OpenSettings(mainPanel));
        Wire(quitButton, () => { Click(); Application.Quit(); });
        Wire(confirmYes, StartNewGame);
        Wire(confirmNo, () => Show(mainPanel, newGameButton));
        Wire(levelBackButton, () => Show(mainPanel, levelSelectButton));
        if (levelButtons != null)
            for (int i = 0; i < levelButtons.Length; i++) { int floor = i; Wire(levelButtons[i], () => StartFloorFromMenu(floor)); }

        Wire(settingsBackButton, CloseSettings);
        if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => { if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(v); });
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(v => { if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume(v); });

        Wire(storyContinue, OnStoryContinue);
        Wire(resumeButton, () => GameManager.Instance.Resume());
        Wire(pauseRestartButton, () => GameManager.Instance.RestartFloor());
        Wire(pauseSettingsButton, () => OpenSettings(pausePanel));
        Wire(pauseMenuButton, () => GameManager.Instance.QuitToMenu());
        Wire(nextFloorButton, () => GameManager.Instance.NextFloor());
        Wire(completeMenuButton, () => GameManager.Instance.QuitToMenu());

        Wire(retryCheckpointButton, RetryFromCheckpoint);
        Wire(restartFloorButton, RestartFloorFromResult);
        Wire(resultMenuButton, SceneLoader.LoadMainMenu);
        Wire(playAgainButton, StartNewGame);
    }

    void Start()
    {
        if (mainPanel != null) SetupMainMenu();
        if (resultPanel != null) SetupResult();
    }

    void Wire(Button b, UnityEngine.Events.UnityAction action)
    {
        if (b == null) return;
        b.onClick.AddListener(() => { Click(); action(); });
    }

    static void Click() => AudioManager.Play(Sfx.UiClick, 0.6f);

    // ======================= Panels =======================

    GameObject[] AllPanels => new[] { mainPanel, confirmPanel, levelSelectPanel, settingsPanel, storyPanel, pausePanel, levelCompletePanel, resultPanel };

    void Show(GameObject panel, Selectable select)
    {
        foreach (GameObject p in AllPanels) if (p != null) p.SetActive(p == panel);
        if (dimmer != null) dimmer.SetActive(panel != null && panel != mainPanel && panel != resultPanel);
        Select(select);
    }

    void Select(Selectable s)
    {
        if (EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        if (s != null && s.gameObject.activeInHierarchy) EventSystem.current.SetSelectedGameObject(s.gameObject);
    }

    public void HideAll()
    {
        Show(null, null);
    }

    // ======================= Main menu =======================

    void SetupMainMenu()
    {
        AudioManager.PlayMusic(AudioManager.Track.Menu);
        SaveData save = SaveSystem.Load();
        bool hasSave = SaveSystem.HasSave;
        continueButton.gameObject.SetActive(hasSave);
        if (continueInfo != null)
            continueInfo.text = hasSave ? "FLOOR " + (save.currentFloor + 1) + (save.hasCheckpoint ? "  -  CHECKPOINT" : "") : "";
        if (bestScoreText != null) bestScoreText.text = save.bestScore > 0 ? "BEST " + save.bestScore.ToString("D5") : "";

        for (int i = 0; i < levelButtons.Length; i++)
        {
            bool unlocked = i <= save.highestFloorUnlocked;
            levelButtons[i].interactable = unlocked;
            Text label = levelButtons[i].GetComponentInChildren<Text>();
            if (label != null && !unlocked) label.text = "LOCKED";
        }
        SetSliders(save);
        Show(mainPanel, hasSave ? continueButton : newGameButton);
    }

    Selectable FirstUnlockedLevelButton()
    {
        int best = SaveSystem.Load().highestFloorUnlocked;
        return levelButtons[Mathf.Clamp(best, 0, levelButtons.Length - 1)];
    }

    void SetSliders(SaveData save)
    {
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(save.musicVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(save.sfxVolume);
    }

    void OnContinue()
    {
        SaveData save = SaveSystem.Load();
        RunData.StartFloor(save.currentFloor, save.scoreAtFloorStart);
        RunData.BestScore = save.bestScore;
        if (save.hasCheckpoint && save.checkpoint != null && save.checkpoint.floorIndex == save.currentFloor)
        {
            RunData.Checkpoint = save.checkpoint.Copy();
            RunData.ResumeFromCheckpoint = true;
            RunData.Score = save.checkpoint.score;
            RunData.ScoreAtFloorStart = save.checkpoint.scoreAtFloorStart;
        }
        SceneLoader.LoadGameplay();
    }

    void OnNewGame()
    {
        if (SaveSystem.HasSave) Show(confirmPanel, confirmNo);   // ask before erasing
        else StartNewGame();
    }

    void StartNewGame()
    {
        SaveSystem.EraseProgress();
        RunData.StartFloor(0, 0);
        RunData.ShowIntro = true;
        SceneLoader.LoadGameplay();
    }

    void StartFloorFromMenu(int floor)
    {
        SaveData save = SaveSystem.Load();
        if (floor > save.highestFloorUnlocked) return;
        RunData.StartFloor(floor, 0);
        SceneLoader.LoadGameplay();
    }

    // ======================= Settings =======================

    void OpenSettings(GameObject returnTo)
    {
        settingsReturnPanel = returnTo;
        SetSliders(SaveSystem.Load());
        Show(settingsPanel, musicSlider);
    }

    void CloseSettings()
    {
        Selectable back = settingsReturnPanel == pausePanel ? resumeButton : (Selectable)settingsButton;
        Show(settingsReturnPanel, back);
    }

    // ======================= Gameplay panels =======================

    public void ShowStory(FloorData floor, bool withIntro)
    {
        storyFloor = floor;
        storyIntroStep = withIntro;
        FillStory();
        Show(storyPanel, storyContinue);
    }

    void FillStory()
    {
        if (storyIntroStep)
        {
            storyTitle.text = "ZOMBIE INFECTION";
            storyLabel.text = "PROLOGUE";
            storyBody.text = IntroText;
        }
        else
        {
            storyTitle.text = "FLOOR " + storyFloor.floorNumber + "  -  " + storyFloor.areaName.ToUpper();
            storyLabel.text = "MEMORY FRAGMENT";
            storyBody.text = storyFloor.memoryFragment +
                             "\n\n<color=#FFD54A>GOAL:</color> take down " + storyFloor.requiredTakedowns +
                             " staff, then reach the lift.  Time: " + Mathf.RoundToInt(storyFloor.timeLimit) + "s";
        }
        StartCoroutine(TypeIn(storyBody));
    }

    IEnumerator TypeIn(Text text)
    {
        // Fade the body text in.
        Color c = text.color;
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
        {
            text.color = new Color(c.r, c.g, c.b, t / 0.5f);
            yield return null;
        }
        text.color = new Color(c.r, c.g, c.b, 1f);
    }

    void OnStoryContinue()
    {
        if (storyIntroStep)
        {
            storyIntroStep = false;
            FillStory();
            Select(storyContinue);
            return;
        }
        GameManager.Instance.BeginPlay();
    }

    public void ShowPause() => Show(pausePanel, resumeButton);

    public void ShowBossIntro(string name, string subtitle)
    {
        if (bossIntroPanel == null) return;
        bossIntroPanel.SetActive(true);
        bossIntroName.text = name.ToUpper();
        bossIntroSubtitle.text = subtitle;
        if (dimmer != null) dimmer.SetActive(true);
    }

    public void HideBossIntro()
    {
        if (bossIntroPanel != null) bossIntroPanel.SetActive(false);
        if (dimmer != null) dimmer.SetActive(false);
    }

    public void ShowLevelComplete(FloorData floor, int takedowns, int vials, int timeBonus, int score)
    {
        completeTitle.text = "FLOOR " + floor.floorNumber + " CLEARED";
        completeStats.text =
            "TAKEDOWNS   <color=#FFFFFF>" + takedowns + "</color>\n" +
            "SERUM VIALS   <color=#FFFFFF>" + vials + "</color>\n" +
            "TIME BONUS   <color=#FFFFFF>+" + timeBonus + "</color>\n\n" +
            "<size=46><color=#FFD54A>SCORE  " + score.ToString("D5") + "</color></size>\n\n" +
            "<color=#8FA3C7>Progress saved. Health refills on the next floor.</color>";
        Show(levelCompletePanel, nextFloorButton);
    }

    // ======================= Game Over / Victory scene =======================

    void SetupResult()
    {
        bool victory = RunData.Result == GameState.Victory;
        string[] parts = (RunData.ResultText ?? "").Split('\n');
        resultTitle.text = victory ? "VICTORY" : (parts.Length > 0 && parts[0].Length > 0 ? parts[0] : "GAME OVER");
        resultTitle.color = victory ? new Color(0.45f, 1f, 0.45f) : new Color(1f, 0.3f, 0.35f);
        resultBody.text = victory ? RunData.ResultText : (parts.Length > 1 ? string.Join("\n", parts, 1, parts.Length - 1) : "");
        int best = Mathf.Max(RunData.BestScore, SaveSystem.Load().bestScore);
        resultScore.text = "SCORE " + RunData.Score.ToString("D5") + "     BEST " + Mathf.Max(best, RunData.Score).ToString("D5");

        bool hasCheckpoint = !victory && RunData.Checkpoint != null && RunData.Checkpoint.floorIndex == RunData.FloorIndex;
        retryCheckpointButton.gameObject.SetActive(hasCheckpoint);
        restartFloorButton.gameObject.SetActive(!victory);
        playAgainButton.gameObject.SetActive(victory);

        AudioManager.PlayMusic(AudioManager.Track.None);
        if (victory) AudioManager.PlayMusic(AudioManager.Track.Menu);
        else AudioManager.Play(Sfx.GameOver, 0.8f);

        Show(resultPanel, hasCheckpoint ? retryCheckpointButton : (victory ? playAgainButton : restartFloorButton));
    }

    /// <summary>Back to the last flag: full health, boss at full health, everything else as it was then.</summary>
    void RetryFromCheckpoint()
    {
        CheckpointData cp = RunData.Checkpoint;
        if (cp == null) { RestartFloorFromResult(); return; }
        RunData.FloorIndex = cp.floorIndex;
        RunData.Score = cp.score;
        RunData.ScoreAtFloorStart = cp.scoreAtFloorStart;
        RunData.ResumeFromCheckpoint = true;
        RunData.SkipStory = true;
        SceneLoader.LoadGameplay();
    }

    void RestartFloorFromResult()
    {
        RunData.Checkpoint = null;
        SaveSystem.ClearCheckpoint();
        RunData.StartFloor(RunData.FloorIndex, RunData.ScoreAtFloorStart);
        RunData.SkipStory = true;
        SceneLoader.LoadGameplay();
    }
}
