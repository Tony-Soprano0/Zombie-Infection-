using UnityEngine;

/// <summary>
/// Taken down: the staff member stops, turns infected-green and slumps to the floor, then is removed.
/// Stylised, no gore.
/// </summary>
public class InfectedState : SurvivorState
{
    public InfectedState(Survivor owner) : base(owner) { }

    public override void Enter()
    {
        // Freeze in place and switch off the collider: no more stomps, hits or blocking.
        survivor.Body.linearVelocity = Vector2.zero;
        survivor.Body.bodyType = RigidbodyType2D.Kinematic;
        survivor.Col.enabled = false;
        survivor.anim?.Play(SpriteAnimator.Mode.Down);
        if (survivor.body != null) survivor.body.color = new Color(0.55f, 1f, 0.45f);
        survivor.Remove(1.2f);
    }

    public override void Update() { }
}
