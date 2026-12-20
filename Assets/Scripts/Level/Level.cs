using UnityEngine;

/// <summary>
/// COURSE CONCEPT: Tilemaps and levels as text.
/// Reads the rows of a FloorData into tiles[x, y].
/// The TOP text row is the TOP of the level, so text row r goes to y = height - 1 - r.
///
/// Legend
///   #  solid ground / wall          -  one-way platform          =  moving platform (a run of = is one platform)
///   ?  supply crate (serum vials)  M  supply crate (med-kit)     o  serum vial
///   @  start                       L  lift (goal)                K  checkpoint flag
///   S  Scientist   R  Lab Runner   G  Guard   Y  Guard carrying the keycard   H  Heavy   T  Laser Trooper
///   A  Adam Smasher   D  Director
///   g  sedative gas   x  laser grid   U  auto turret   C  security door   |  boss arena gate
///   .  empty (a column with no ground at the bottom is a pit)
/// </summary>
public class Level
{
    public readonly int width;
    public readonly int height;
    public readonly char[,] tiles;

    public Level(string[] rows)
    {
        // Ignore blank lines at the start or end of the text.
        int first = 0, last = rows.Length - 1;
        while (first <= last && rows[first].Trim().Length == 0) first++;
        while (last >= first && rows[last].Trim().Length == 0) last--;

        height = Mathf.Max(1, last - first + 1);
        width = 1;
        for (int r = first; r <= last; r++) width = Mathf.Max(width, rows[r].Length);

        tiles = new char[width, height];
        for (int r = 0; r < height; r++)
        {
            string row = rows[first + r];
            int y = height - 1 - r;                      // top text row = top of the level
            for (int x = 0; x < width; x++)
                tiles[x, y] = x < row.Length ? row[x] : '.';
        }
    }

    /// <summary>Always check the map edges before reading the array.</summary>
    public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < width && y < height;

    /// <summary>Outside left/right/top counts as solid wall; below the level is empty (a pit).</summary>
    public char Get(int x, int y)
    {
        if (InBounds(x, y)) return tiles[x, y];
        return y < 0 ? '.' : '#';
    }

    public bool IsSolid(int x, int y) => Get(x, y) == '#';

    /// <summary>
    /// World position to cell. Uses Mathf.FloorToInt, NOT (int): (int)-0.5f is 0 but the cell is -1.
    /// </summary>
    public static Vector2Int WorldToCell(Vector2 world) => new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

    /// <summary>Bottom-centre of a cell (where characters stand).</summary>
    public static Vector3 CellBottom(int x, int y) => new Vector3(x + 0.5f, y, 0f);

    /// <summary>Centre of a cell.</summary>
    public static Vector3 CellCenter(int x, int y) => new Vector3(x + 0.5f, y + 0.5f, 0f);

    /// <summary>Id used by checkpoints to remember removed or used objects.</summary>
    public static string Id(int x, int y) => x + "_" + y;

    public int Count(char c)
    {
        int n = 0;
        for (int x = 0; x < width; x++) for (int y = 0; y < height; y++) if (tiles[x, y] == c) n++;
        return n;
    }
}
