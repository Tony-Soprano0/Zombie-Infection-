using UnityEngine;

/// <summary>Unarmed staff: stand around, then wander a few steps. Seeing the Subject switches to the alert state (flee).</summary>
public class IdleWanderState : SurvivorState
{
    float timer;
    bool walking;
    float direction;

    public IdleWanderState(Survivor owner) : base(owner) { }

    public override void Enter()
    {
        walking = false;
        timer = Random.Range(0.5f, 2f);
        direction = survivor.Facing;
    }

    public override void Update()
    {
        if (survivor.Detection != null && survivor.Detection.CanSeeHero())
        {
            survivor.ChangeState(survivor.CreateAlertState());
            return;
        }

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            walking = !walking;
            timer = walking ? Random.Range(1f, 2.5f) : Random.Range(1f, 2.5f);
            if (walking && Random.value < 0.5f) direction = -direction;
        }

        if (walking)
        {
            if (survivor.ShouldTurn(direction)) direction = -direction;
            survivor.Move(direction, survivor.walkSpeed);
            survivor.anim?.Play(SpriteAnimator.Mode.Walk);
        }
        else
        {
            survivor.StopMoving();
            survivor.anim?.Play(SpriteAnimator.Mode.Idle);
        }
    }
}
