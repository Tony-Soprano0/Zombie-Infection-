using System;

/// <summary>
/// COURSE CONCEPT: Events (observer pattern). Gameplay scripts RAISE these C# events,
/// HUDController LISTENS. Health and score use events; the timer is polled every frame by the HUD.
/// </summary>
public static class ScoreEvents
{
    public static event Action<float, float> HealthChanged;          // (current, max)
    public static event Action<int, int> TakedownsChanged;           // (done, required)
    public static event Action<int> ScoreChanged;                    // total score
    public static event Action<float> TimerChanged;                  // seconds left (optional, HUD polls)
    public static event Action<int, string> FloorStarted;            // (floor number, area name)
    public static event Action<GameState> LevelEnded;                // LevelComplete, GameOver or Victory
    public static event Action<string> Message;                      // short on-screen hint
    public static event Action<string, float, float> BossHealthChanged; // (name, current, max); max <= 0 hides
    public static event Action<bool> KeycardChanged;                 // keycard held or not
    public static event Action<int> VialsChanged;                    // serum vials collected this floor

    public static void RaiseHealthChanged(float c, float m) => HealthChanged?.Invoke(c, m);
    public static void RaiseTakedownsChanged(int d, int r) => TakedownsChanged?.Invoke(d, r);
    public static void RaiseScoreChanged(int s) => ScoreChanged?.Invoke(s);
    public static void RaiseTimerChanged(float t) => TimerChanged?.Invoke(t);
    public static void RaiseFloorStarted(int f, string a) => FloorStarted?.Invoke(f, a);
    public static void RaiseLevelEnded(GameState s) => LevelEnded?.Invoke(s);
    public static void RaiseMessage(string t) => Message?.Invoke(t);
    public static void RaiseBossHealthChanged(string n, float c, float m) => BossHealthChanged?.Invoke(n, c, m);
    public static void RaiseKeycardChanged(bool has) => KeycardChanged?.Invoke(has);
    public static void RaiseVialsChanged(int n) => VialsChanged?.Invoke(n);

    /// <summary>Static events keep their listeners between scenes; clear them when a scene starts.</summary>
    public static void ClearAll()
    {
        HealthChanged = null; TakedownsChanged = null; ScoreChanged = null; TimerChanged = null;
        FloorStarted = null; LevelEnded = null; Message = null; BossHealthChanged = null;
        KeycardChanged = null; VialsChanged = null;
    }
}
