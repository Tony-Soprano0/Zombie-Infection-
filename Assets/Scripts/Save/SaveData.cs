using System;
using System.Collections.Generic;

/// <summary>
/// Everything a checkpoint remembers. Serializable so JsonUtility can turn it into text.
/// </summary>
[Serializable]
public class CheckpointData
{
    public int floorIndex;
    public string checkpointId;          // which flag (its level cell id)
    public float x, y;                   // respawn position
    public int score;
    public int scoreAtFloorStart;
    public int takedowns;
    public int vials;
    public float timeLeft;
    public bool hasKeycard;
    /// <summary>Level ids ("x_y") of staff, crates, vials, doors and turrets that are already used or removed.</summary>
    public List<string> removedIds = new List<string>();

    public CheckpointData Copy()
    {
        CheckpointData c = (CheckpointData)MemberwiseClone();
        c.removedIds = new List<string>(removedIds);
        return c;
    }
}

/// <summary>
/// COURSE CONCEPT: Saving. The whole save file. SaveSystem turns it into JSON and stores it in PlayerPrefs.
/// </summary>
[Serializable]
public class SaveData
{
    public int version = 1;
    public int highestFloorUnlocked = 0;   // 0 = floor 1 only
    public int currentFloor = 0;
    public int score = 0;
    public int scoreAtFloorStart = 0;
    public int bestScore = 0;
    public bool hasCheckpoint = false;
    public CheckpointData checkpoint = new CheckpointData();
    public float musicVolume = 0.7f;
    public float sfxVolume = 0.9f;
    public string testerName = "Tester 1";
}
