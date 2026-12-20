using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Testing helpers read from the command line (ignored in normal play):
///   -floor N      start directly on floor N (1-7), skipping the menu and story
///   -autoplay     a simple bot runs right, jumps and scratches (checks a level can be crossed)
///   -shot PATH    save a screenshot of the game window to PATH after 6 seconds
/// </summary>
public class CommandLineTools : MonoBehaviour
{
    static string shotPath;
    static float shotDelay = 6f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        string[] args = Environment.GetCommandLineArgs();
        int floor = -1;
        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i].ToLowerInvariant();
            if (a == "-floor" && i + 1 < args.Length && int.TryParse(args[i + 1], out int f)) floor = f;
            if (a == "-autoplay") ZombieController.Autoplay = true;
            if (a == "-shot" && i + 1 < args.Length) shotPath = args[i + 1].Trim('"');
            if (a == "-shotcount" && i + 1 < args.Length && int.TryParse(args[i + 1], out int n)) shotCount = Mathf.Clamp(n, 1, 20);
            if (a == "-shotinterval" && i + 1 < args.Length && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float si)) shotInterval = si;
            if (a == "-shotdelay" && i + 1 < args.Length && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float d)) shotDelay = d;
        }

        if (!string.IsNullOrEmpty(shotPath))
        {
            GameObject go = new GameObject("CommandLineTools");
            DontDestroyOnLoad(go);
            go.AddComponent<CommandLineTools>();
        }

        if (floor >= 1 && SceneManager.GetActiveScene().name == SceneLoader.MainMenu)
        {
            RunData.StartFloor(floor - 1, 0);
            RunData.SkipStory = true;
            SceneLoader.LoadGameplay();
        }
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(shotDelay);
        for (int i = 0; i < shotCount; i++)
        {
            string path = shotCount == 1 ? shotPath : shotPath.Replace(".png", "_" + (i + 1) + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[CommandLineTools] Screenshot saved to " + path);
            yield return new WaitForSecondsRealtime(shotInterval);
        }
    }

    static int shotCount = 1;
    static float shotInterval = 2f;
}
