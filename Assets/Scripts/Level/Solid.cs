using UnityEngine;

/// <summary>
/// Marks something the hero and staff can stand on or bump into (tilemap ground, crates, doors, gates,
/// moving platforms). Also holds the ground layer mask used by all raycasts.
/// </summary>
public class Solid : MonoBehaviour
{
    /// <summary>Everything solid lives on the Default layer; characters are on Player / Enemy layers.</summary>
    public static int Mask => LayerMask.GetMask("Default");

    /// <summary>True if a solid collider is within 'distance' of 'origin' in 'direction'.</summary>
    public static bool Blocks(Vector2 origin, Vector2 direction, float distance)
    {
        foreach (RaycastHit2D hit in Physics2D.RaycastAll(origin, direction, distance, Mask))
            if (!hit.collider.isTrigger) return true;
        return false;
    }

    /// <summary>True if nothing solid stands between a and b.</summary>
    public static bool HasLineOfSight(Vector2 a, Vector2 b)
    {
        Vector2 d = b - a;
        return !Blocks(a, d.normalized, d.magnitude);
    }
}
