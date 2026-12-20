using System;
using UnityEngine;

/// <summary>
/// COURSE CONCEPT: Saving. Turns a SaveData object into JSON with JsonUtility and stores it in PlayerPrefs.
/// A missing or damaged save never crashes the game: Load() returns a fresh SaveData instead.
/// RunData carries values between scenes; SaveSystem keeps them after the game is closed.
/// </summary>
public static class SaveSystem
{
    const string Key = "ZombieInfection_Save_v1";
    static SaveData cached;

    /// <summary>True if a real game save exists (used to enable the Continue button).</summary>
    public static bool HasSave
    {
        get
        {
            if (!PlayerPrefs.HasKey(Key)) return false;
            SaveData d = Load();
            return d.currentFloor > 0 || d.hasCheckpoint || d.highestFloorUnlocked > 0;
        }
    }

    public static SaveData Load()
    {
        if (cached != null) return cached;
        try
        {
            string json = PlayerPrefs.GetString(Key, "");
            cached = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json);
            if (cached == null) cached = new SaveData();
            if (cached.checkpoint == null) cached.checkpoint = new CheckpointData();
            if (cached.checkpoint.removedIds == null) cached.checkpoint.removedIds = new System.Collections.Generic.List<string>();
        }
        catch (Exception e)
        {
            // Damaged save: start a new game instead of crashing.
            Debug.LogWarning("[SaveSystem] Save could not be read, starting fresh. " + e.Message);
            cached = new SaveData();
        }
        return cached;
    }

    public static void Save(SaveData data)
    {
        cached = data;
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    /// <summary>Erase game progress (New Game) but keep settings like volume and tester name.</summary>
    public static void EraseProgress()
    {
        SaveData old = Load();
        SaveData fresh = new SaveData
        {
            musicVolume = old.musicVolume,
            sfxVolume = old.sfxVolume,
            testerName = old.testerName,
            bestScore = old.bestScore
        };
        Save(fresh);
    }

    // ---------- helpers used by the game ----------

    public static void SaveCheckpoint(CheckpointData cp)
    {
        SaveData d = Load();
        d.currentFloor = cp.floorIndex;
        d.score = cp.score;
        d.scoreAtFloorStart = cp.scoreAtFloorStart;
        d.hasCheckpoint = true;
        d.checkpoint = cp.Copy();
        d.bestScore = Mathf.Max(d.bestScore, cp.score);
        Save(d);
    }

    public static void ClearCheckpoint()
    {
        SaveData d = Load();
        d.hasCheckpoint = false;
        d.checkpoint = new CheckpointData();
        Save(d);
    }

    /// <summary>Called when a floor is completed: unlocks the next floor.</summary>
    public static void SaveFloorComplete(int completedFloorIndex, int score, int floorCount)
    {
        SaveData d = Load();
        int next = Mathf.Min(completedFloorIndex + 1, floorCount - 1);
        d.highestFloorUnlocked = Mathf.Max(d.highestFloorUnlocked, next);
        d.currentFloor = next;
        d.score = score;
        d.scoreAtFloorStart = score;
        d.hasCheckpoint = false;
        d.checkpoint = new CheckpointData();
        d.bestScore = Mathf.Max(d.bestScore, score);
        Save(d);
    }

    public static void SaveVolumes(float music, float sfx)
    {
        SaveData d = Load();
        d.musicVolume = music;
        d.sfxVolume = sfx;
        Save(d);
    }
}
