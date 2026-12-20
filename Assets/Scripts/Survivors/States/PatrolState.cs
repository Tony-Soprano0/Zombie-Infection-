using UnityEngine;

/// <summary>Armed staff walk back and forth, turning at walls and platform edges, until they see the Subject.</summary>
public class PatrolState : SurvivorState
{
    float direction;
    float pauseTimer;

    public PatrolState(Survivor owner) : base(owner) { }

    public override void Enter()
    {
        direction = survivor.Facing;
        pauseTimer = 0f;
    }

    public override void Update()
    {
        if (survivor.Detection != null && survivor.Detection.CanSeeHero())
        {
            survivor.ChangeState(survivor.CreateAlertState());
            return;
        }

        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.deltaTime;
            survivor.StopMoving();
            survivor.anim?.Play(SpriteAnimator.Mode.Idle);
            if (pauseTimer <= 0f) direction = -direction;
            return;
        }

        if (survivor.ShouldTurn(direction))
        {
            pauseTimer = 0.6f;     // stop, look around, turn
            return;
        }
        survivor.Move(direction, survivor.walkSpeed);
        survivor.anim?.Play(SpriteAnimator.Mode.Walk);
    }
}
