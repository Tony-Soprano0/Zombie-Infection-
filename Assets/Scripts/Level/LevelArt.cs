using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// ScriptableObject with every tile and prefab the LevelBuilder needs (filled in by the Editor build script).
/// Ground tiles are picked automatically from their neighbours ("auto-tiling").
/// </summary>
[CreateAssetMenu(menuName = "Zombie Infection/Level Art", fileName = "LevelArt")]
public class LevelArt : ScriptableObject
{
    [Header("Ground tiles (picked by neighbours)")]
    public TileBase single, top, topLeft, topRight, center, left, right, bottom, bottomLeft, bottomRight;
    public TileBase columnTop, columnMiddle, columnBottom;
    [Header("One-way platform tiles")]
    public TileBase platformLeft, platformMiddle, platformRight;

    [Header("Decoration sprites")]
    public Sprite[] floorProps;      // standing on the floor (monitors, signs...)
    public Sprite[] ceilingProps;    // hanging from the ceiling (lamps)
    public Sprite[] wallProps;       // on the back wall (screens, arrows)
    public Sprite bossDoorClosed, bossDoorOpen;

    [Header("Prefabs")]
    public GameObject hero;
    public GameObject scientist, labRunner, guard, heavy, laserTrooper, smasher, director;
    public GameObject crate, vial, medkit, keycard, checkpoint, lift, movingPlatform;
    public GameObject sedativeGas, laserGrid, turret, securityDoor, bossGate;
}
