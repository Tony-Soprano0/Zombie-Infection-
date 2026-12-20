using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// COURSE CONCEPT: Scenes. Loads scenes by name. All three scenes are in Build Settings
/// (added by the Editor build script). Time scale is reset so a paused game never stays frozen.
/// </summary>
public static class SceneLoader
{
    public const string MainMenu = "MainMenu";
    public const string Gameplay = "Gameplay";
    public const string GameOver = "GameOver";

    public static void Load(string sceneName)
    {
        Time.timeScale = 1f;
        ScoreEvents.ClearAll();          // static events would otherwise keep listeners from the old scene
        SceneManager.LoadScene(sceneName);
    }

    public static void LoadMainMenu() => Load(MainMenu);
    public static void LoadGameplay() => Load(Gameplay);
    public static void LoadGameOver() => Load(GameOver);
}
