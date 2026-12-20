using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// COURSE CONCEPT: Playtesting data. Records WHERE and WHY the Subject dies, so level problems show up as numbers:
///  - every death: floor, x/y position, cause, tester,
///  - deaths per 10-unit zone of each floor (a death at the very end of the level is clamped into the
///    last zone, so it can never go out of range),
///  - how many distinct testers have played (each install gets a random tester id).
/// Saved as JSON to: %USERPROFILE%/AppData/LocalLow/DefaultCompany/Zombie Infection/playtest_log.json
/// </summary>
public class PlaytestLog : MonoBehaviour
{
    [Tooltip("Width of one zone in world units for the death heat-map.")]
    public float zoneSize = 10f;

    [Serializable]
    public class DeathRecord
    {
        public string tester;
        public int floor;
        public float x, y;
        public string cause;
        public string time;
    }

    [Serializable]
    public class FloorZones
    {
        public int floor;
        public int[] deathsPerZone = new int[0];
        public int completions;
        public float bestTimeSeconds;
    }

    [Serializable]
    public class LogData
    {
        public List<string> testers = new List<string>();
        public List<DeathRecord> deaths = new List<DeathRecord>();
        public List<FloorZones> floors = new List<FloorZones>();
    }

    LogData data;
    string path;
    int currentFloor;
    float currentWidth;

    public int DistinctTesters => data != null ? data.testers.Count : 0;

    void Awake()
    {
        path = Path.Combine(Application.persistentDataPath, "playtest_log.json");
        Load();
        string me = TesterId;
        if (!data.testers.Contains(me)) { data.testers.Add(me); Save(); }
    }

    /// <summary>A random id made once per computer (no personal data).</summary>
    public static string TesterId
    {
        get
        {
            const string key = "ZombieInfection_TesterId";
            if (!PlayerPrefs.HasKey(key))
            {
                PlayerPrefs.SetString(key, "Tester-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpper());
                PlayerPrefs.Save();
            }
            return PlayerPrefs.GetString(key);
        }
    }

    public void BeginFloor(int floorNumber, float levelWidth)
    {
        currentFloor = floorNumber;
        currentWidth = levelWidth;
        Zones(floorNumber);
    }

    FloorZones Zones(int floorNumber)
    {
        FloorZones z = data.floors.Find(f => f.floor == floorNumber);
        int count = Mathf.Max(1, Mathf.CeilToInt(currentWidth / zoneSize));
        if (z == null) { z = new FloorZones { floor = floorNumber, deathsPerZone = new int[count] }; data.floors.Add(z); }
        if (z.deathsPerZone.Length < count) Array.Resize(ref z.deathsPerZone, count);
        return z;
    }

    public void RecordDeath(int floorNumber, Vector2 position, string cause)
    {
        data.deaths.Add(new DeathRecord
        {
            tester = TesterId, floor = floorNumber, x = position.x, y = position.y, cause = cause,
            time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        });
        FloorZones z = Zones(floorNumber);
        // Clamp: a death exactly at the right edge (x == width) would otherwise be index == length.
        int zone = Mathf.Clamp(Mathf.FloorToInt(position.x / zoneSize), 0, z.deathsPerZone.Length - 1);
        z.deathsPerZone[zone]++;
        Save();
        Debug.Log($"[Playtest] Floor {floorNumber} death at x={position.x:0.0} (zone {zone}) cause: {cause}");
    }

    public void RecordFloorComplete(int floorNumber, float seconds)
    {
        FloorZones z = Zones(floorNumber);
        z.completions++;
        if (z.bestTimeSeconds <= 0f || seconds < z.bestTimeSeconds) z.bestTimeSeconds = seconds;
        Save();
    }

    void Load()
    {
        try
        {
            data = File.Exists(path) ? JsonUtility.FromJson<LogData>(File.ReadAllText(path)) : null;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Playtest] Log damaged, starting a new one: " + e.Message);
            data = null;
        }
        if (data == null) data = new LogData();
    }

    void Save()
    {
        try { File.WriteAllText(path, JsonUtility.ToJson(data, true)); }
        catch (Exception e) { Debug.LogWarning("[Playtest] Could not save log: " + e.Message); }
    }
}
