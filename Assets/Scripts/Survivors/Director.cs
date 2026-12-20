using System.Collections;
using UnityEngine;

/// <summary>
/// The Director: final boss. Alternates between three moves, each with a warning:
///   LASER  - aiming line, locks, fires a beam (jump or move out of the line),
///   GUN    - flashes the pistol, then three low shots (jump them),
///   CALL   - "Security!" - two guards run in from the arena edges (max 3 alive).
/// Stomps hurt him but cannot finish him.
/// </summary>
public class Director : ArmedSurvivor
{
    [Header("Director")]
    public GameObject guardPrefab;
    public float stompDamage = 20f;
    public int maxGuards = 3;

    bool running;
    float arenaLeft, arenaRight;
    readonly System.Collections.Generic.List<Survivor> called = new System.Collections.Generic.List<Survivor>();

    public override float EyeHeight => 0.9f;

    protected override void Awake()
    {
        base.Awake();
        isBoss = true;
        hurtsOnContact = true;
    }

    protected override void Start() { }

    /// <summary>Arena edges = nearest walls / closed gates left and right (where called guards appear).</summary>
    void FindArenaEdges()
    {
        Vector2 p = (Vector2)transform.position + Vector2.up * 0.5f;
        RaycastHit2D l = Physics2D.Raycast(p, Vector2.left, 40f, Solid.Mask);
        RaycastHit2D r = Physics2D.Raycast(p, Vector2.right, 40f, Solid.Mask);
        arenaLeft = l.collider != null ? l.point.x + 1.5f : p.x - 12f;
        arenaRight = r.collider != null ? r.point.x - 1.5f : p.x + 12f;
    }

    protected override SurvivorState CreateStartState() => null;

    protected override void Update()
    {
        base.Update();
        GameManager gm = GameManager.Instance;
        if (IsInfected || IsDormant || gm == null || !gm.IsPlaying) return;
        if (!running) { running = true; StartCoroutine(Pattern()); }
        body.flipX = Facing < 0f;
    }

    IEnumerator Pattern()
    {
        ScoreEvents.RaiseBossHealthChanged(displayName, Health, maxHealth);
        yield return new WaitForSeconds(0.6f);
        int step = 0;
        while (!IsInfected)
        {
            Facing = Detection.DirectionToHero;
            switch (step % 3)
            {
                case 0:
                    anim.Play(SpriteAnimator.Mode.Aim);
                    yield return LaserRoutine(Health < maxHealth * 0.5f ? 0.8f : 1.1f, 22f);
                    break;
                case 1:
                    anim.Play(SpriteAnimator.Mode.Aim);
                    yield return Telegraph(0.5f);
                    for (int i = 0; i < 3 && !IsInfected; i++)
                    {
                        Facing = Detection.DirectionToHero;
                        FireBullet(Facing, 0f, 12f);
                        yield return new WaitForSeconds(0.3f);
                    }
                    break;
                case 2:
                    yield return CallGuards();
                    break;
            }
            step++;

            // Reposition: keep away from the Subject.
            float t = 0f;
            while (t < 1.2f && !IsInfected)
            {
                t += Time.deltaTime;
                float away = -Detection.DirectionToHero;
                if (Detection.DistanceToHero < 6f && !ShouldTurn(away)) { Move(away, walkSpeed * 2f); anim.Play(SpriteAnimator.Mode.Run); }
                else { StopMoving(); anim.Play(SpriteAnimator.Mode.Idle); Facing = Detection.DirectionToHero; }
                yield return null;
            }
        }
    }

    IEnumerator CallGuards()
    {
        StopMoving();
        called.RemoveAll(g => g == null || g.IsInfected);
        if (called.Count >= maxGuards || guardPrefab == null) yield break;

        FindArenaEdges();
        anim.Play(SpriteAnimator.Mode.Cheer);
        AudioManager.Play(Sfx.CallGuards);
        ScoreEvents.RaiseMessage("DIRECTOR: \"SECURITY!\"");
        yield return new WaitForSeconds(0.9f);

        float[] xs = { arenaLeft, arenaRight };
        foreach (float x in xs)
        {
            if (called.Count >= maxGuards) break;
            Vector3 pos = new Vector3(x, transform.position.y + 0.2f, 0f);
            Survivor g = Instantiate(guardPrefab, pos, Quaternion.identity, transform.parent).GetComponent<Survivor>();
            g.scoreValue = 50;
            called.Add(g);
            Fx.Burst(pos + Vector3.up * 0.6f, new Color(0.4f, 0.7f, 1f), 10, 3f);
        }
    }

    public override void OnStomped(ZombieController hero)
    {
        float dmg = Mathf.Min(stompDamage, Health - 1f);
        if (dmg > 0f) TakeDamage(dmg);
        else ScoreEvents.RaiseMessage("Stomping won't finish him - SCRATCH or BITE!");
    }

    protected override void OnInfected()
    {
        StopAllCoroutines();
        if (aimLine != null) aimLine.enabled = false;
        // Called guards give up.
        foreach (Survivor g in called) if (g != null && !g.IsInfected) g.Infect();
        ScoreEvents.RaiseMessage("THE DIRECTOR IS DOWN - GET TO THE LIFT!");
        CameraFollow.Shake(0.4f, 0.5f);
    }
}
