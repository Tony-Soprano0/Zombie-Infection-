using UnityEngine;

/// <summary>
/// Run away from the Subject. At a wall or platform edge they turn (and are now cornered, running past him).
/// When the Subject is far away for a while they calm down and go back to wandering.
/// </summary>
public class FleeState : SurvivorState
{
    float calmTimer;
    float direction;
    float turnLock;

    public FleeState(Survivor owner) : base(owner) { }

    public override void Enter()
    {
        direction = survivor.Detection != null ? -survivor.Detection.DirectionToHero : -survivor.Facing;
        calmTimer = 0f;
        AudioManager.Play(Sfx.UiSelect, 0.15f);    // tiny "!" blip
        Fx.Popup(survivor.transform.position + Vector3.up * (survivor.EyeHeight + 0.7f), "!", new Color(1f, 0.9f, 0.3f));
    }

    public override void Update()
    {
        SurvivorDetection d = survivor.Detection;
        if (turnLock > 0f) turnLock -= Time.deltaTime;
        else if (d != null && d.DistanceToHero < 6f) direction = -d.DirectionToHero;   // keep running away

        if (survivor.ShouldTurn(direction))
        {
            direction = -direction;
            turnLock = 0.8f;      // commit to the new direction for a moment
        }
        survivor.Move(direction, survivor.fleeSpeed);
        survivor.anim?.Play(SpriteAnimator.Mode.Run);

        if (d == null || d.DistanceToHero > 12f) calmTimer += Time.deltaTime;
        else calmTimer = 0f;
        if (calmTimer > 3f) survivor.ChangeState(new IdleWanderState(survivor));
    }
}
