using UnityEngine;

/// <summary>
/// COURSE CONCEPT: Jump tuning / playtesting. All hero numbers in one ScriptableObject
/// (Assets/Generated/PlayerTuning.asset) so the team can change ONE value, playtest, and compare.
/// </summary>
[CreateAssetMenu(menuName = "Zombie Infection/Player Tuning", fileName = "PlayerTuning")]
public class PlayerTuning : ScriptableObject
{
    [Header("Movement")]
    public float runSpeed = 6f;
    public float groundAcceleration = 60f;
    public float airAcceleration = 35f;

    [Header("Jump (see JumpDesign)")]
    public float jumpHeight = 2f;
    public float timeToApex = 0.5f;
    public float coyoteTime = 0.1f;
    public float jumpBufferTime = 0.12f;
    [Tooltip("Releasing Space early cuts the jump (short hop), like Mario.")]
    [Range(0.2f, 1f)] public float jumpCutMultiplier = 0.5f;
    public float stompBounceSpeed = 7f;
    public float maxFallSpeed = 16f;

    [Header("Health")]
    public float maxHealth = 100f;
    public float invulnerableTime = 1.0f;
    public float contactDamage = 15f;
    public Vector2 knockback = new Vector2(6f, 5f);

    [Header("Attacks")]
    public float scratchDamage = 15f;
    public float scratchCooldown = 0.25f;
    public float scratchRange = 1.0f;
    public float biteDamage = 45f;
    public float biteCooldown = 0.9f;
    public float biteRange = 0.8f;
    public float stompDamageToBoss = 25f;
}
