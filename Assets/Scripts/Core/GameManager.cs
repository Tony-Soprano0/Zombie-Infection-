using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// COURSE CONCEPT: Singleton + game state machine (CRC: GameManager).
/// One per Gameplay scene. Owns the state (Story / Playing / Paused / BossIntro / LevelComplete / GameOver / Victory),
/// the current floor, score, takedowns, lockdown timer, keycard and checkpoint, and checks win / lose:
///   WIN  floor: enough takedowns (and no boss alive) + reach the lift.  Last floor: Victory.
///   LOSE health reaches 0, fall into a pit, or the timer reaches 0 (timer = restart the floor, checkpoint cleared).
/// It never touches HUD controls directly: it raises ScoreEvents and the HUDController listens.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Floors (in order)")]
    public FloorData[] floors;

    [Header("Scene references")]
    public LevelBuilder builder;
    public CameraFollow cameraFollow;
    public ScreenManager screens;
    public PlaytestLog playtestLog;
    public SpriteRenderer backgroundTint;

    [Header("Scoring")]
    public int timeBonusPerSecond = 5;

    public GameState State { get; private set; } = GameState.Story;
    public bool IsPlaying => State == GameState.Playing;
    public ZombieController Hero { get; private set; }
    public FloorData Floor { get; private set; }
    public int FloorIndex { get; private set; }
    public int Score { get; private set; }
    public int Takedowns { get; private set; }
    public int Vials { get; private set; }
    public float TimeLeft { get; private set; }
    public bool HasKeycard { get; private set; }
    public bool IsLastFloor => FloorIndex >= floors.Length - 1;
    public bool LiftUnlocked => Takedowns >= Floor.requiredTakedowns && builder.LivingBosses <= 0;

    readonly HashSet<string> removedIds = new HashSet<string>();
    Checkpoint activeCheckpoint;
    bool liftAnnounced;
    float floorStartTime;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        // Player and staff pass through each other (stomp/contact is checked with overlaps instead).
        int player = LayerMask.NameToLayer("Player"), enemy = LayerMask.NameToLayer("Enemy"), proj = LayerMask.NameToLayer("Projectile");
        if (player >= 0 && enemy >= 0)
        {
            Physics2D.IgnoreLayerCollision(player, enemy, true);
            Physics2D.IgnoreLayerCollision(enemy, enemy, true);
        }
        if (proj >= 0) Physics2D.IgnoreLayerCollision(proj, proj, true);
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        FloorIndex = Mathf.Clamp(RunData.FloorIndex, 0, floors.Length - 1);
        Floor = floors[FloorIndex];
        Score = RunData.Score;
        TimeLeft = Floor.timeLimit;

        // ---- Resume from checkpoint? ----
        CheckpointData cp = null;
        if (RunData.ResumeFromCheckpoint && RunData.Checkpoint != null && RunData.Checkpoint.floorIndex == FloorIndex)
        {
            cp = RunData.Checkpoint;
            foreach (string id in cp.removedIds) removedIds.Add(id);
            Score = cp.score;
            Takedowns = cp.takedowns;
            Vials = cp.vials;
            TimeLeft = cp.timeLeft;
            HasKeycard = cp.hasKeycard;
        }
        RunData.ResumeFromCheckpoint = false;

        // ---- Build the floor from its text ----
        builder.Build(Floor, removedIds, cp);
        Hero = builder.Hero;
        Hero.SetLevelWidth(builder.Level.width);
        cameraFollow.target = Hero.transform;
        cameraFollow.levelWidth = builder.Level.width;
        cameraFollow.levelHeight = builder.Level.height;
        cameraFollow.SnapToTarget();
        if (backgroundTint != null)
        {
            Color t = Floor.backgroundTint;      // each floor has its own colour; darkened so the level stands out
            backgroundTint.color = new Color(t.r * 0.42f, t.g * 0.42f, t.b * 0.48f, 1f);
        }
        if (cp != null) foreach (Checkpoint c in FindObjectsByType<Checkpoint>()) if (c.levelId == cp.checkpointId) activeCheckpoint = c;

        // ---- Tell the HUD ----
        ScoreEvents.RaiseFloorStarted(Floor.floorNumber, Floor.areaName);
        ScoreEvents.RaiseScoreChanged(Score);
        ScoreEvents.RaiseTakedownsChanged(Takedowns, Floor.requiredTakedowns);
        ScoreEvents.RaiseVialsChanged(Vials);
        ScoreEvents.RaiseKeycardChanged(HasKeycard);
        ScoreEvents.RaiseBossHealthChanged("", 0f, 0f);

        if (playtestLog != null) playtestLog.BeginFloor(Floor.floorNumber, builder.Level.width);

        // ---- Story first (memory fragment), unless retrying ----
        bool showStory = !RunData.SkipStory && !ZombieController.Autoplay && cp == null;
        RunData.SkipStory = false;
        if (showStory)
        {
            State = GameState.Story;
            AudioManager.PlayMusic(AudioManager.Track.Story);
            screens.ShowStory(Floor, RunData.ShowIntro);
            RunData.ShowIntro = false;
        }
        else BeginPlay();
    }

    /// <summary>Called by the story panel's Continue button (or directly when the story is skipped).</summary>
    public void BeginPlay()
    {
        State = GameState.Playing;
        floorStartTime = Time.time;
        screens.HideAll();
        AudioManager.PlayMusic(AudioManager.Track.Level);
        string hint = string.IsNullOrEmpty(Floor.tutorialHint) ? "" : Floor.tutorialHint;
        if (activeCheckpoint != null) hint = "Back at the checkpoint";
        if (hint.Length > 0) ScoreEvents.RaiseMessage(hint);
    }

    void Update()
    {
        // Pause with Esc (or Start on a gamepad).
        bool pausePressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                            || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        if (pausePressed)
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        if (State != GameState.Playing) return;

        // Lockdown timer (the HUD polls TimeLeft every frame).
        TimeLeft -= Time.deltaTime;
        if (TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            TimeUp();
        }
    }

    // ======================= Pause =======================

    public void Pause()
    {
        if (State != GameState.Playing) return;
        State = GameState.Paused;
        Time.timeScale = 0f;
        AudioManager.Play(Sfx.Pause);
        screens.ShowPause();
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;
        State = GameState.Playing;
        Time.timeScale = 1f;
        AudioManager.Play(Sfx.Unpause);
        screens.HideAll();
    }

    // ======================= Score / pickups =======================

    public void AddScore(int amount)
    {
        Score += amount;
        RunData.Score = Score;
        ScoreEvents.RaiseScoreChanged(Score);
    }

    public void CollectVials(int count, int scoreEach)
    {
        Vials += count;
        ScoreEvents.RaiseVialsChanged(Vials);
        AddScore(count * scoreEach);
    }

    public void SetKeycard(bool has)
    {
        HasKeycard = has;
        ScoreEvents.RaiseKeycardChanged(has);
    }

    /// <summary>Remember that a level object (by its "x_y" id) was used or removed, for checkpoints.</summary>
    public void MarkRemoved(string id)
    {
        if (!string.IsNullOrEmpty(id)) removedIds.Add(id);
    }

    public void RegisterTakedown(Survivor s)
    {
        MarkRemoved(s.levelId);
        if (s.isBoss) builder.LivingBosses = Mathf.Max(0, builder.LivingBosses - 1);
        Takedowns++;
        AddScore(s.scoreValue);
        ScoreEvents.RaiseTakedownsChanged(Takedowns, Floor.requiredTakedowns);
        if (s.isBoss) ScoreEvents.RaiseBossHealthChanged("", 0f, 0f);

        if (LiftUnlocked && !liftAnnounced)
        {
            liftAnnounced = true;
            ScoreEvents.RaiseMessage("LIFT UNLOCKED - get to the lift on the right");
            AudioManager.Play(Sfx.Checkpoint, 0.6f);
        }
    }

    // ======================= Boss =======================

    public void BeginBossIntro(Survivor boss)
    {
        State = GameState.BossIntro;
        Hero.Body.linearVelocity = new Vector2(0f, Hero.Body.linearVelocity.y);
        screens.ShowBossIntro(boss.displayName, boss is AdamSmasher ? "Arasaka's walking arsenal" : "Head of Project Lazarus");
    }

    public void EndBossIntro(Survivor boss)
    {
        screens.HideBossIntro();
        if (State == GameState.BossIntro) State = GameState.Playing;
        ScoreEvents.RaiseBossHealthChanged(boss.displayName, boss.Health, boss.maxHealth);
    }

    // ======================= Checkpoint =======================

    /// <summary>Snapshot everything needed to respawn here, keep it in RunData and save it to disk.</summary>
    public bool ActivateCheckpoint(Checkpoint cp)
    {
        if (!IsPlaying) return false;
        activeCheckpoint = cp;
        CheckpointData data = new CheckpointData
        {
            floorIndex = FloorIndex,
            checkpointId = cp.levelId,
            x = cp.transform.position.x,
            y = cp.transform.position.y + 0.05f,
            score = Score,
            scoreAtFloorStart = RunData.ScoreAtFloorStart,
            takedowns = Takedowns,
            vials = Vials,
            timeLeft = Mathf.Max(TimeLeft, 30f),
            hasKeycard = HasKeycard,
            removedIds = new List<string>(removedIds)
        };
        RunData.Checkpoint = data;
        SaveSystem.SaveCheckpoint(data);
        ScoreEvents.RaiseMessage("CHECKPOINT SAVED");
        return true;
    }

    // ======================= Win =======================

    public void PlayerReachedLift()
    {
        if (State != GameState.Playing) return;
        if (!LiftUnlocked)
        {
            int need = Floor.requiredTakedowns - Takedowns;
            ScoreEvents.RaiseMessage(builder.LivingBosses > 0
                ? "LIFT LOCKED - take down the boss first"
                : "LIFT LOCKED - take down " + need + " more staff");
            AudioManager.Play(Sfx.Locked);
            return;
        }
        StartCoroutine(CompleteFloor());
    }

    IEnumerator CompleteFloor()
    {
        State = IsLastFloor ? GameState.Victory : GameState.LevelComplete;
        Hero.Freeze();
        int timeBonus = Mathf.CeilToInt(TimeLeft) * timeBonusPerSecond;
        AddScore(timeBonus);
        RunData.BestScore = Mathf.Max(RunData.BestScore, Score);
        SaveSystem.SaveFloorComplete(FloorIndex, Score, floors.Length);
        RunData.Checkpoint = null;
        if (playtestLog != null) playtestLog.RecordFloorComplete(Floor.floorNumber, Time.time - floorStartTime);
        ScoreEvents.RaiseLevelEnded(State);

        AudioManager.PlayMusic(AudioManager.Track.None);
        AudioManager.Play(IsLastFloor ? Sfx.Victory : Sfx.LevelComplete);
        Fx.Burst(Hero.transform.position + Vector3.up, new Color(0.4f, 1f, 0.5f), 30, 6f);

        yield return new WaitForSecondsRealtime(1.2f);
        if (IsLastFloor)
        {
            RunData.Result = GameState.Victory;
            RunData.ResultText = "The Subject reached the roof. Arasaka's Project Lazarus is over.\nFinal score " + Score.ToString("D5");
            SceneLoader.LoadGameOver();
        }
        else screens.ShowLevelComplete(Floor, Takedowns, Vials, timeBonus, Score);
    }

    /// <summary>"Next floor" button.</summary>
    public void NextFloor()
    {
        RunData.StartFloor(FloorIndex + 1, Score);
        SceneLoader.LoadGameplay();
    }

    // ======================= Lose =======================

    public void PlayerFell()
    {
        if (State != GameState.Playing) return;
        Hero.GetComponent<ZombieHealth>().Die("Fell into a pit");
    }

    public void PlayerDied(string cause)
    {
        if (State == GameState.GameOver) return;
        State = GameState.GameOver;
        if (playtestLog != null) playtestLog.RecordDeath(Floor.floorNumber, Hero.transform.position, cause);
        ScoreEvents.RaiseLevelEnded(GameState.GameOver);
        AudioManager.PlayMusic(AudioManager.Track.None);
        AudioManager.Play(Sfx.Death);
        StartCoroutine(GoToGameOver("THE SUBJECT WENT DOWN", "Cause: " + cause, false));
    }

    void TimeUp()
    {
        State = GameState.GameOver;
        Hero.Freeze();
        if (playtestLog != null) playtestLog.RecordDeath(Floor.floorNumber, Hero.transform.position, "Timer ran out");
        // Lockdown complete: the floor restarts from the beginning and the checkpoint is cleared.
        RunData.Checkpoint = null;
        SaveSystem.ClearCheckpoint();
        ScoreEvents.RaiseLevelEnded(GameState.GameOver);
        AudioManager.PlayMusic(AudioManager.Track.None);
        AudioManager.Play(Sfx.GameOver);
        StartCoroutine(GoToGameOver("LOCKDOWN COMPLETE", "The timer ran out. The floor restarts from the beginning.", true));
    }

    IEnumerator GoToGameOver(string title, string text, bool timerOut)
    {
        yield return new WaitForSecondsRealtime(1.6f);
        RunData.Result = GameState.GameOver;
        RunData.ResultText = title + "\n" + text;
        RunData.Score = Score;
        RunData.BestScore = Mathf.Max(RunData.BestScore, Score);
        SceneLoader.LoadGameOver();
    }

    // ======================= Menu buttons in the Gameplay scene =======================

    public void RestartFloor()
    {
        RunData.Checkpoint = null;
        SaveSystem.ClearCheckpoint();
        RunData.StartFloor(FloorIndex, RunData.ScoreAtFloorStart);
        RunData.SkipStory = true;
        SceneLoader.LoadGameplay();
    }

    public void QuitToMenu()
    {
        SceneLoader.LoadMainMenu();
    }
}
