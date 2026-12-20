using UnityEngine;

/// <summary>
/// Armed staff: face the Subject and use their weapon (ArmedSurvivor decides how: pistol, shotgun or laser).
/// If they lose sight of him for a few seconds they go back to patrolling.
/// </summary>
public class AttackState : SurvivorState
{
    readonly ArmedSurvivor armed;
    float lostTimer;

    public AttackState(ArmedSurvivor owner) : base(owner) { armed = owner; }

    public override void Enter()
    {
        lostTimer = 0f;
        armed.OnAttackStart();
        Fx.Popup(armed.transform.position + Vector3.up * (armed.EyeHeight + 0.7f), "!", new Color(1f, 0.35f, 0.3f));
    }

    public override void Update()
    {
        if (armed.Detection.CanSeeHero()) lostTimer = 0f;
        else lostTimer += Time.deltaTime;

        if (lostTimer > 2.5f && !armed.IsBusy)
        {
            armed.ChangeState(new PatrolState(armed));
            return;
        }
        armed.UpdateAttack(lostTimer <= 0.01f);
    }

    public override void Exit() { armed.OnAttackEnd(); }
}
