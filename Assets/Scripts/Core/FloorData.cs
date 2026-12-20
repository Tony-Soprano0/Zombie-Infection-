using UnityEngine;

/// <summary>
/// COURSE CONCEPT: Levels as text + ScriptableObjects. One asset per floor.
/// The level itself is rows of text (see the legend in Level.cs); the other fields are the floor's rules.
/// All floors are played in the same Gameplay scene.
/// </summary>
[CreateAssetMenu(menuName = "Zombie Infection/Floor Data", fileName = "Floor")]
public class FloorData : ScriptableObject
{
    [Header("Info")]
    public int floorNumber = 1;
    public string areaName = "Holding Cells";
    [TextArea(3, 8)] public string memoryFragment = "";
    [TextArea(2, 4)] public string tutorialHint = "";

    [Header("Rules (change one at a time when playtesting)")]
    [Tooltip("Lockdown timer in seconds. Reaching zero restarts the floor.")]
    public float timeLimit = 240f;
    [Tooltip("Staff that must be taken down before the lift opens.")]
    public int requiredTakedowns = 5;
    [Tooltip("Use the boss music on this floor.")]
    public bool bossMusic = false;

    [Header("Look")]
    public Color backgroundTint = new Color(0.25f, 0.2f, 0.4f);

    [Header("Level text: top row = top of the level")]
    [TextArea(16, 30)] public string levelText = "";

    public string[] Rows => levelText.Replace("\r", "").Split('\n');
}
