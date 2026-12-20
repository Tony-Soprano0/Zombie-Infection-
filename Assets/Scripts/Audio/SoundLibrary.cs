using UnityEngine;

/// <summary>All sound ids used by the game.</summary>
public enum Sfx
{
    Jump, Land, Step, Stomp, Scratch, Bite, Hurt, Death, Vial, Medkit, Crate, Takedown,
    Shoot, Shotgun, LaserCharge, LaserFire, TurretShot, Explosion,
    Checkpoint, Keycard, Door, GateClose, Locked, Gas,
    BossEntrance, Slam, Charge, WallHit, CallGuards, MetalHit,
    UiClick, UiSelect, Pause, Unpause,
    LevelComplete, Victory, GameOver
}

/// <summary>
/// ScriptableObject that maps each Sfx id to one or more clips (one is picked at random for variety)
/// and holds the music tracks. Filled in by the Editor build script.
/// </summary>
[CreateAssetMenu(menuName = "Zombie Infection/Sound Library", fileName = "SoundLibrary")]
public class SoundLibrary : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        public Sfx id;
        public AudioClip[] clips;
        [Range(0f, 1.5f)] public float volume = 1f;
    }

    public Entry[] effects;

    [Header("Music (generated WAV loops)")]
    public AudioClip menuMusic;
    public AudioClip levelMusic;
    public AudioClip bossMusic;
    public AudioClip storyMusic;

    public Entry Find(Sfx id)
    {
        if (effects == null) return null;
        foreach (Entry e in effects) if (e.id == id) return e;
        return null;
    }
}
