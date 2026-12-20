using UnityEngine;

/// <summary>
/// Tiny frame animator for the staff (they only need a few poses, so a full Animator Controller per
/// character type would be overkill). Survivor sets the Mode; this picks the sprite.
/// </summary>
public class SpriteAnimator : MonoBehaviour
{
    public enum Mode { Idle, Walk, Run, Attack, Aim, Hurt, Down, Jump, Duck, Cheer }

    public SpriteRenderer target;
    public Sprite idle, jump, hurt, down, duck, aim;
    public Sprite[] walk, run, attack, cheer;
    public float fps = 10f;

    public Mode Current { get; private set; } = Mode.Idle;
    float modeStart;
    float hurtUntil;

    public void Play(Mode mode)
    {
        if (mode == Current) return;
        Current = mode;
        modeStart = Time.time;
    }

    /// <summary>Show the hurt pose briefly on top of whatever is playing.</summary>
    public void FlashHurt(float seconds = 0.2f) { hurtUntil = Time.time + seconds; }

    void LateUpdate()
    {
        if (target == null) return;
        if (Time.time < hurtUntil && hurt != null && Current != Mode.Down) { target.sprite = hurt; return; }

        int frame = Mathf.FloorToInt((Time.time - modeStart) * fps);
        Sprite s = Current switch
        {
            Mode.Walk => Pick(walk, frame),
            Mode.Run => Pick(run, frame) ?? Pick(walk, frame),
            Mode.Attack => Pick(attack, frame),
            Mode.Aim => aim ?? Pick(attack, 0),
            Mode.Hurt => hurt,
            Mode.Down => down,
            Mode.Jump => jump,
            Mode.Duck => duck,
            Mode.Cheer => Pick(cheer, frame),
            _ => idle
        };
        target.sprite = s != null ? s : idle;
    }

    static Sprite Pick(Sprite[] frames, int frame)
    {
        if (frames == null || frames.Length == 0) return null;
        return frames[frame % frames.Length];
    }
}
