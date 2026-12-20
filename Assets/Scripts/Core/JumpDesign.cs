using UnityEngine;

/// <summary>
/// COURSE CONCEPT: Jump tuning. Designers choose the jump HEIGHT and the TIME to reach the top;
/// physics values are calculated from them (instead of guessing gravity and jump force):
///
///   gravity      g = -2h / t^2      (h = 2, t = 0.5  ->  g = -16)
///   jump speed   v =  2h / t        (h = 2, t = 0.5  ->  v =  8)
///   gravityScale   = g / Physics2D.gravity.y   (-16 / -9.81 = about 1.63)
///
/// With run speed 6 and 1 s in the air the hero can cross about 6 tiles, so level gaps are at most
/// 4 tiles and steps the player MUST climb are at most 1 tile high.
/// </summary>
public static class JumpDesign
{
    public static float Gravity(float height, float timeToApex) => -2f * height / (timeToApex * timeToApex);

    public static float JumpSpeed(float height, float timeToApex) => 2f * height / timeToApex;

    public static float GravityScale(float height, float timeToApex) => Gravity(height, timeToApex) / Physics2D.gravity.y;

    /// <summary>Total time in the air for a full jump that lands at the same height.</summary>
    public static float AirTime(float timeToApex) => 2f * timeToApex;

    /// <summary>Furthest horizontal distance of a full jump at run speed.</summary>
    public static float MaxJumpDistance(float runSpeed, float timeToApex) => runSpeed * AirTime(timeToApex);
}
