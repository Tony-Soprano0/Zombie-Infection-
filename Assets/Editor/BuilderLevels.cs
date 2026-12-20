using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builder part 3: the seven floors, written as TEXT.
/// Each floor is made from hand-written chunks (12-30 tiles wide). Inside a chunk:
///   e / f = enemy slots, h = hazard slot (filled per floor), everything else uses the Level.cs legend.
/// A chunk lists only its air rows, bottom-aligned (last line = the row the Subject walks in, y = 2),
/// plus one "ground" string: '#' = floor, '.' = pit.
/// The composer adds the ceiling, the two ground rows and the walls at both ends.
///
/// Jump fairness (JumpDesign: height 2, air time 1 s, run 6 => up to ~6 tiles flat):
///   required steps are at most 1 tile, gaps at most 4 tiles, crates 2 tiles above the floor with
///   free space underneath, moving-platform tops 1 tile above the ledge.
/// </summary>
public static partial class ZombieInfectionBuilder
{
    public const int LevelHeight = 14;
    const int AirRows = 11;               // rows y = 12 .. 2

    class Chunk
    {
        public string[] lines;
        public string ground;
        public Chunk(string ground, params string[] lines) { this.ground = ground; this.lines = lines; }
        public int Width => ground.Length;
    }

    // ---------------------------------------------------------------- chunks
    static readonly Dictionary<string, Chunk> Chunks = new Dictionary<string, Chunk>
    {
        ["start"] = new Chunk("############",
            "....o.o.o...",
            "..@........."),

        ["crates"] = new Chunk("################",
            "....?.M.?.......",
            "................",
            "..........e....."),

        ["crates2"] = new Chunk("################",
            ".....?...?......",
            "....o.o.o.o.....",
            "...e.........f.."),

        ["steps"] = new Chunk("################",
            "......o..o......",
            ".......##.......",
            "......####......",
            ".....######...e."),

        ["pit"] = new Chunk("#####....#####",
            "......o.o.....",
            "..............",
            ".............."),

        ["platformpit"] = new Chunk("#.........######",
            "...o.o.o........",
            ".===............"),

        ["raised"] = new Chunk("################",
            ".....o...o......",
            "......f.........",
            "....#######.....",
            "...########....e"),

        ["roof"] = new Chunk("################",
            "...##########...",
            ".?..............",
            "................",
            "......e....h...."),

        ["pillars"] = new Chunk("################",
            "..o.....o....o..",
            "...#....h...#..."),

        ["gaps"] = new Chunk("###...#####...####",
            "........o.........",
            "..................",
            "........e.........",
            ".......###........"),

        ["checkpoint"] = new Chunk("##########",
            "....o.....",
            "....K....."),

        ["keyguard"] = new Chunk("################",
            "....?...........",
            "................",
            "..........Y....."),

        ["door"] = new Chunk("############",
            "........#...",
            "........#...",
            "........#...",
            "........#...",
            "........#...",
            "........#...",
            "........#...",
            "........#...",
            "........C...",
            "........C...",
            "........C..."),

        ["medkit"] = new Chunk("############",
            "...M.....?..",
            "............",
            "............"),

        ["lift"] = new Chunk("##############",
            "......o.o.....",
            "...e......L..."),

        ["arenaA"] = Arena(22, 'A', 14),
        ["arenaD"] = Arena(22, 'D', 14),
    };

    /// <summary>Boss arena: gates ('|', full height) at both ends, flat floor, boss in the middle.</summary>
    static Chunk Arena(int width, char boss, int bossX)
    {
        var lines = new List<string>();
        for (int i = 0; i < AirRows; i++)
        {
            char[] row = Enumerable.Repeat('.', width).ToArray();
            row[1] = '|';
            row[width - 2] = '|';
            if (i == AirRows - 1) row[bossX] = boss;
            lines.Add(new string(row));
        }
        return new Chunk(new string('#', width), lines.ToArray());
    }

    // ---------------------------------------------------------------- floors
    class FloorRecipe
    {
        public string area, memory, hint;
        public float time;
        public Color tint;
        public string[] chunks;
        public char[] e, f, h;
        public bool boss;
    }

    static FloorRecipe[] Recipes => new[]
    {
        new FloorRecipe
        {
            area = "Holding Cells", time = 240f, tint = new Color(0.55f, 0.65f, 0.9f),
            hint = "A/D move  -  SPACE jump  -  land on staff to take them down  -  J scratch, K bite",
            memory = "Cold steel. A number stencilled on your wrist: S-17. Somebody in a white coat says the word \"Lazarus\" " +
                     "and smiles like it's a joke you're not in on.\nThe cell door just clicked open.",
            chunks = new[] { "start", "crates", "steps", "pit", "raised", "roof", "checkpoint", "pillars", "gaps", "crates2", "steps", "lift" },
            e = new[] { 'S' }, f = new[] { 'S' }, h = new[] { '.' }
        },
        new FloorRecipe
        {
            area = "Test Labs", time = 240f, tint = new Color(0.45f, 0.8f, 0.85f),
            hint = "Guards fire LOW shots - jump over them. Lab Runners are fast!",
            memory = "Bright lights. Needles. A monitor counting your heartbeats down instead of up.\n" +
                     "\"Subject shows accelerated regeneration. Increase the dose.\"",
            chunks = new[] { "start", "crates", "raised", "platformpit", "steps", "roof", "checkpoint", "pillars", "gaps", "raised", "pit", "crates2", "lift" },
            e = new[] { 'R', 'G', 'R', 'S' }, f = new[] { 'G' }, h = new[] { '.' }
        },
        new FloorRecipe
        {
            area = "Drug Storage", time = 240f, tint = new Color(0.45f, 0.85f, 0.5f),
            hint = "Green sedative gas slows you down - get through it quickly.",
            memory = "Rows of vials, every one with your number on it. They weren't curing anything.\n" +
                     "They were making more of you.",
            chunks = new[] { "start", "crates", "pillars", "steps", "roof", "platformpit", "checkpoint", "raised", "pillars", "gaps", "roof", "crates2", "lift" },
            e = new[] { 'S', 'G', 'R' }, f = new[] { 'G' }, h = new[] { 'g' }
        },
        new FloorRecipe
        {
            area = "Security Wing", time = 260f, tint = new Color(0.9f, 0.5f, 0.5f),
            hint = "A guard carries the KEYCARD for the security door. Time your run past the laser grids.",
            memory = "A guard's face, the night you tried to run the first time. He had the keys.\n" +
                     "He still has them.",
            chunks = new[] { "start", "crates", "pillars", "raised", "keyguard", "door", "checkpoint", "roof", "steps", "pillars", "platformpit", "crates2", "lift" },
            e = new[] { 'G', 'S', 'G' }, f = new[] { 'G' }, h = new[] { 'x' }
        },
        new FloorRecipe
        {
            area = "Armoury", time = 260f, tint = new Color(0.9f, 0.7f, 0.4f),
            hint = "Heavies hit hard up close. Auto turrets can be destroyed with Scratch and Bite.",
            memory = "Crates of hardware stamped with a corporate logo you were never supposed to see.\n" +
                     "Somebody upstairs is planning a war, and you were the first shipment.",
            chunks = new[] { "start", "crates", "roof", "steps", "pillars", "gaps", "checkpoint", "raised", "platformpit", "roof", "pillars", "crates2", "lift" },
            e = new[] { 'H', 'G' }, f = new[] { 'G', 'H' }, h = new[] { 'U' }
        },
        new FloorRecipe
        {
            area = "Weapons Division", time = 270f, tint = new Color(0.7f, 0.5f, 0.95f),
            hint = "Laser Troopers show an aiming line first - move or jump before it locks.",
            memory = "Smart rifles. Mantis blades. And one file marked with your number and a single word:\n\"PROTOTYPE\".",
            chunks = new[] { "start", "crates", "raised", "pillars", "roof", "steps", "checkpoint", "platformpit", "pillars", "gaps", "roof", "crates2", "lift" },
            e = new[] { 'T', 'G' }, f = new[] { 'T' }, h = new[] { 'x', 'U' }
        },
        new FloorRecipe
        {
            area = "Director's Office", time = 330f, tint = new Color(1f, 0.82f, 0.5f), boss = true,
            hint = "Adam Smasher: jump his charge, jump the shockwave, BITE him when he is stunned.",
            memory = "The Director's voice on every recording: calm, polite, certain.\n" +
                     "\"If it escapes, send Smasher.\"\nIt escaped.",
            chunks = new[] { "start", "crates", "raised", "pillars", "checkpoint", "medkit", "arenaA", "checkpoint", "medkit", "arenaD", "lift" },
            e = new[] { 'G', 'T' }, f = new[] { 'T' }, h = new[] { 'U' }
        },
    };

    static FloorData[] CreateFloors()
    {
        FloorRecipe[] recipes = Recipes;
        var floors = new FloorData[recipes.Length];
        for (int i = 0; i < recipes.Length; i++)
        {
            FloorRecipe r = recipes[i];
            string text = Compose(r);
            FloorData fd = ScriptableObject.CreateInstance<FloorData>();
            fd.floorNumber = i + 1;
            fd.areaName = r.area;
            fd.memoryFragment = r.memory;
            fd.tutorialHint = r.hint;
            fd.timeLimit = r.time;
            fd.bossMusic = r.boss;
            fd.backgroundTint = r.tint;
            fd.levelText = text;

            // About two thirds of the normal staff must be taken down (bosses are required separately).
            int staff = text.Count(c => "SRGYHT".IndexOf(c) >= 0);
            fd.requiredTakedowns = Mathf.Max(1, Mathf.RoundToInt(staff * 0.65f));
            floors[i] = CreateOrReplace(fd, DataDir + "/Floor" + (i + 1) + ".asset");

            int width = text.Split('\n')[0].Length;
            Debug.Log($"[Builder] Floor {i + 1} '{r.area}': {width} x {LevelHeight} tiles, staff {staff}, required {fd.requiredTakedowns}");
        }
        return floors;
    }

    /// <summary>Glue the chunks together into the final level text (top row first).</summary>
    static string Compose(FloorRecipe r)
    {
        int width = 2 + r.chunks.Sum(n => Chunks[n].Width);
        char[,] grid = new char[LevelHeight, width];
        for (int row = 0; row < LevelHeight; row++)
            for (int x = 0; x < width; x++)
                grid[row, x] = (row == 0 || x == 0 || x == width - 1) ? '#' : '.';

        int ei = 0, fi = 0, hi = 0;
        int ox = 1;
        foreach (string name in r.chunks)
        {
            Chunk c = Chunks[name];
            if (c.lines.Length > AirRows) throw new System.Exception("Chunk " + name + " is too tall");
            for (int x = 0; x < c.Width; x++)
            {
                grid[LevelHeight - 2, ox + x] = c.ground[x];     // y = 1
                grid[LevelHeight - 1, ox + x] = c.ground[x];     // y = 0
            }
            for (int k = 0; k < c.lines.Length; k++)
            {
                string line = c.lines[c.lines.Length - 1 - k];   // k = 0 is the bottom air row (y = 2)
                if (line.Length > c.Width) throw new System.Exception($"Chunk {name} line '{line}' is wider than its ground");
                int row = LevelHeight - 3 - k;
                for (int x = 0; x < line.Length; x++)
                {
                    char ch = line[x];
                    if (ch == 'e') ch = r.e[ei++ % r.e.Length];
                    else if (ch == 'f') ch = r.f[fi++ % r.f.Length];
                    else if (ch == 'h') ch = r.h[hi++ % r.h.Length];
                    if (ch != '.') grid[row, ox + x] = ch;
                }
            }
            ox += c.Width;
        }

        var sb = new StringBuilder();
        for (int row = 0; row < LevelHeight; row++)
        {
            for (int x = 0; x < width; x++) sb.Append(grid[row, x]);
            if (row < LevelHeight - 1) sb.Append('\n');
        }
        return sb.ToString();
    }
}
