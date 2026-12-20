using UnityEngine;

/// <summary>
/// COURSE CONCEPT: Raycasts / senses (CRC: SurvivorDetection).
/// Can this staff member see the Subject? Checks distance, facing (sees further in front than behind),
/// height difference, and that no wall is in between (line of sight).
/// </summary>
public class SurvivorDetection : MonoBehaviour
{
    [Tooltip("How far the staff member sees in front.")]
    public float viewRange = 8f;
    [Tooltip("How far they notice the Subject behind them (hearing).")]
    public float rearRange = 2.5f;
    [Tooltip("Max height difference they notice.")]
    public float verticalRange = 3.5f;

    Survivor owner;

    void Awake() { owner = GetComponent<Survivor>(); }

    public Transform Hero => GameManager.Instance != null && GameManager.Instance.Hero != null ? GameManager.Instance.Hero.transform : null;

    public float DistanceToHero => Hero == null ? float.MaxValue : Vector2.Distance(transform.position, Hero.position);

    /// <summary>-1 if the Subject is to the left, +1 to the right.</summary>
    public float DirectionToHero => Hero == null ? owner.Facing : Mathf.Sign(Hero.position.x - transform.position.x);

    public bool CanSeeHero()
    {
        Transform hero = Hero;
        if (hero == null) return false;
        GameManager gm = GameManager.Instance;
        if (gm.Hero.GetComponent<ZombieHealth>().IsDead) return false;

        Vector2 me = (Vector2)transform.position + Vector2.up * owner.EyeHeight;
        Vector2 him = (Vector2)hero.position + Vector2.up * 0.6f;
        float dx = him.x - me.x;
        if (Mathf.Abs(him.y - me.y) > verticalRange) return false;

        bool inFront = Mathf.Sign(dx) == owner.Facing;
        float range = inFront ? viewRange : rearRange;
        if (Mathf.Abs(dx) > range) return false;
        return Solid.HasLineOfSight(me, him);
    }
}
