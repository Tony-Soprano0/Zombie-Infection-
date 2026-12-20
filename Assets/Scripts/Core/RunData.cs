/// <summary>
/// COURSE CONCEPT: Scenes. Static data that survives scene loads (MainMenu -> Gameplay -> GameOver).
/// Static fields are not destroyed when a scene is unloaded, so this is how scenes pass values to each other.
/// SaveSystem is used for values that must survive closing the game.
/// </summary>
public static class RunData
{
    public static int FloorIndex = 0;            // 0 = floor 1
    public static int Score = 0;
    public static int ScoreAtFloorStart = 0;     // "Restart floor" goes back to this score
    public static int BestScore = 0;

    /// <summary>When true, the Gameplay scene starts at RunData.Checkpoint instead of the floor start.</summary>
    public static bool ResumeFromCheckpoint = false;
    public static CheckpointData Checkpoint = null;

    /// <summary>Show the story intro before floor 1 (New Game only).</summary>
    public static bool ShowIntro = false;
    /// <summary>Skip the memory-fragment screen (used when retrying).</summary>
    public static bool SkipStory = false;

    // Filled in before loading the GameOver scene.
    public static GameState Result = GameState.GameOver;
    public static string ResultText = "";

    /// <summary>Starts a fresh run on the given floor.</summary>
    public static void StartFloor(int floorIndex, int score)
    {
        FloorIndex = floorIndex;
        Score = score;
        ScoreAtFloorStart = score;
        ResumeFromCheckpoint = false;
        Checkpoint = null;
    }
}
