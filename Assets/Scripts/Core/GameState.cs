/// <summary>
/// States of the gameplay scene. Playing, LevelComplete, GameOver and Victory come from the CRC card;
/// Story (memory fragment screen), Paused and BossIntro were added.
/// </summary>
public enum GameState
{
    Story,
    Playing,
    Paused,
    BossIntro,
    LevelComplete,
    GameOver,
    Victory
}
