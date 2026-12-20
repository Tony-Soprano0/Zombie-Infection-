using System.Collections;
using UnityEngine;

/// <summary>
/// COURSE CONCEPT: Inheritance / polymorphism (CRC: ArmedSurvivor).
/// A Survivor that patrols instead of wandering and attacks instead of fleeing.
/// Every weapon has a clear warning before it hurts:
///   Pistol  (Guard):          raises the gun, then fires LOW shots on a timer - jump over them.
///   Shotgun (Heavy):          slow, short range, 3 pellets, high damage - keep your distance or jump in after a blast.
///   Laser   (Laser Trooper):  shows a thin aiming line, then fires a beam along it.
/// </summary>
public class ArmedSurvivor : Survivor
{
    public enum Weapon { Pistol, Shotgun, Laser }

    [Header("Weapon")]
    public Weapon weapon = Weapon.Pistol;
    public float fireCooldown = 1.6f;
    public float windup = 0.45f;
    public float damage = 12f;
    public float projectileSpeed = 9f;
    public float attackRange = 9f;
    public float preferredDistance = 5f;
    public float shotHeight = 0.45f;
    public Projectile projectilePrefab;
    public LineRenderer aimLine;
    public Transform muzzle;

    /// <summary>True while a shot is being prepared or fired (don't change state in the middle).</summary>
    public bool IsBusy { get; protected set; }
    protected float nextFire;

    protected override SurvivorState CreateStartState() => new PatrolState(this);
    public override SurvivorState CreateAlertState() => new AttackState(this);

    protected override void Awake()
    {
        base.Awake();
        hurtsOnContact = true;
        if (aimLine != null) aimLine.enabled = false;
    }

    public virtual void OnAttackStart() { nextFire = Time.time + windup + 0.2f; }

    public virtual void OnAttackEnd()
    {
        StopAllCoroutines();
        IsBusy = false;
        if (aimLine != null) aimLine.enabled = false;
    }

    /// <summary>Called every frame by AttackState.</summary>
    public virtual void UpdateAttack(bool canSee)
    {
        if (IsBusy) { StopMoving(); return; }

        float dir = Detection.DirectionToHero;
        float dist = Detection.DistanceToHero;
        Facing = dir;

        // Keep a comfortable distance (Heavies walk in close, others hold back).
        if (dist > preferredDistance + 1f && !ShouldTurn(dir)) { Move(dir, walkSpeed * 1.3f); anim?.Play(SpriteAnimator.Mode.Walk); }
        else if (dist < preferredDistance - 1.5f && weapon != Weapon.Shotgun && !ShouldTurn(-dir)) { Move(-dir, walkSpeed); Facing = dir; anim?.Play(SpriteAnimator.Mode.Walk); }
        else { StopMoving(); anim?.Play(SpriteAnimator.Mode.Aim); }

        if (canSee && dist <= attackRange && Time.time >= nextFire)
            StartCoroutine(FireRoutine());
    }

    protected IEnumerator FireRoutine()
    {
        IsBusy = true;
        StopMoving();
        anim?.Play(SpriteAnimator.Mode.Aim);

        switch (weapon)
        {
            case Weapon.Pistol:
                yield return Telegraph(windup);
                FireBullet(Facing, 0f, damage);
                break;
            case Weapon.Shotgun:
                yield return Telegraph(windup);
                for (int i = -1; i <= 1; i++) FireBullet(Facing, i * 9f, damage, attackRange * 0.9f);
                AudioManager.Play(Sfx.Shotgun);
                CameraFollow.Shake(0.12f, 0.12f);
                Body.linearVelocity = new Vector2(-Facing * 2f, Body.linearVelocity.y);   // recoil
                break;
            case Weapon.Laser:
                yield return LaserRoutine(windup, damage);
                break;
        }

        anim?.Play(SpriteAnimator.Mode.Attack);
        yield return new WaitForSeconds(0.25f);
        nextFire = Time.time + fireCooldown;
        IsBusy = false;
    }

    /// <summary>Warning before a shot: the gun flashes so the player knows to jump.</summary>
    protected IEnumerator Telegraph(float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            if (Mathf.FloorToInt(t * 12f) % 2 == 0) Fx.Flash(MuzzlePos, new Color(1f, 0.85f, 0.3f, 0.5f), 0.35f, 0.04f);
            yield return null;
        }
    }

    protected Vector2 MuzzlePos => muzzle != null
        ? new Vector2(transform.position.x + Facing * Mathf.Abs(muzzle.localPosition.x) * Mathf.Abs(transform.localScale.x), transform.position.y + shotHeight)
        : (Vector2)transform.position + new Vector2(Facing * 0.5f, shotHeight);

    protected void FireBullet(float dir, float angleDeg, float dmg, float range = -1f)
    {
        if (projectilePrefab == null) return;
        Vector2 d = Quaternion.Euler(0, 0, angleDeg * dir) * new Vector2(dir, 0f);
        Projectile p = Instantiate(projectilePrefab, MuzzlePos, Quaternion.identity, transform.parent);
        p.Launch(d, projectileSpeed, dmg, range > 0f ? range : attackRange + 4f, displayName + "'s shot");
        Fx.Flash(MuzzlePos + d * 0.15f, new Color(1f, 0.75f, 0.3f), 0.6f, 0.06f);
        if (weapon == Weapon.Pistol) AudioManager.Play(Sfx.Shoot, 0.5f);
    }

    /// <summary>Laser: aiming line for 'aimTime' (it follows the Subject, then locks), then a beam.</summary>
    protected IEnumerator LaserRoutine(float aimTime, float dmg)
    {
        if (aimLine == null) yield break;
        AudioManager.Play(Sfx.LaserCharge, 0.6f);
        aimLine.enabled = true;
        Vector2 dir = Vector2.right * Facing;
        float t = 0f;
        while (t < aimTime)
        {
            t += Time.deltaTime;
            bool locked = t > aimTime * 0.7f;                 // last 30%: aim is locked - dodge now!
            if (!locked && Detection.Hero != null)
            {
                Vector2 to = (Vector2)Detection.Hero.position + Vector2.up * 0.5f - MuzzlePos;
                to.x = Mathf.Abs(to.x) < 0.5f ? Facing * 0.5f : to.x;
                Facing = Mathf.Sign(to.x);
                // Only aim within ±25 degrees of horizontal, so jumping or ducking under it is possible.
                float ang = Mathf.Clamp(Mathf.Atan2(to.y, Mathf.Abs(to.x)) * Mathf.Rad2Deg, -25f, 25f);
                dir = Quaternion.Euler(0, 0, ang * Facing) * new Vector2(Facing, 0f);
            }
            Vector2 end = BeamEnd(dir);
            aimLine.SetPosition(0, MuzzlePos);
            aimLine.SetPosition(1, end);
            float w = locked ? 0.06f : 0.025f;
            aimLine.startWidth = aimLine.endWidth = w;
            Color c = locked && Mathf.FloorToInt(t * 20f) % 2 == 0 ? Color.white : new Color(1f, 0.2f, 0.6f, 0.8f);
            aimLine.startColor = aimLine.endColor = c;
            yield return null;
        }

        // FIRE
        Vector2 beamEnd = BeamEnd(dir);
        AudioManager.Play(Sfx.LaserFire);
        CameraFollow.Shake(0.1f, 0.12f);
        aimLine.startWidth = aimLine.endWidth = 0.22f;
        aimLine.startColor = aimLine.endColor = new Color(1f, 0.3f, 0.8f, 1f);
        RaycastHit2D[] hits = Physics2D.RaycastAll(MuzzlePos, dir, Vector2.Distance(MuzzlePos, beamEnd));
        foreach (RaycastHit2D h in hits)
        {
            ZombieHealth zh = h.collider.GetComponentInParent<ZombieHealth>();
            if (zh != null) { zh.TakeDamage(dmg, transform.position.x, displayName + "'s laser"); break; }
        }
        Fx.Flash(beamEnd, new Color(1f, 0.4f, 0.9f), 1f, 0.15f);
        float f = 0f;
        while (f < 0.18f) { f += Time.deltaTime; aimLine.startWidth = aimLine.endWidth = Mathf.Lerp(0.22f, 0f, f / 0.18f); yield return null; }
        aimLine.enabled = false;
    }

    Vector2 BeamEnd(Vector2 dir)
    {
        float range = attackRange + 6f;
        foreach (RaycastHit2D h in Physics2D.RaycastAll(MuzzlePos, dir, range, Solid.Mask))
            if (!h.collider.isTrigger) return h.point;
        return MuzzlePos + dir * range;
    }
}
