using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// COURSE CONCEPT: Tilemaps. Turns a Level (text) into the playable floor:
///  - '#' cells go into the ground Tilemap (with a Tilemap Collider 2D merged by a Composite Collider 2D),
///  - '-' cells go into the one-way platform Tilemap (Platform Effector 2D),
///  - every other letter spawns a prefab (staff, crates, vials, hazards...).
/// Objects get an id "x_y" from their cell; ids in 'removed' (from the last checkpoint) are skipped or
/// spawned as already used, so nothing can be collected twice.
/// </summary>
public class LevelBuilder : MonoBehaviour
{
    public LevelArt art;
    public Tilemap groundMap;
    public Tilemap platformMap;
    public Transform entityRoot;
    public Transform decorRoot;

    public Level Level { get; private set; }
    public Vector2 HeroSpawn { get; private set; }
    public ZombieController Hero { get; private set; }
    public int LivingBosses { get; set; }

    public void Build(FloorData floor, HashSet<string> removed, CheckpointData checkpoint)
    {
        Level = new Level(floor.Rows);
        groundMap.ClearAllTiles();
        platformMap.ClearAllTiles();
        LivingBosses = 0;

        BuildTiles();
        BuildDecor();

        // ----- Entities -----
        HeroSpawn = new Vector2(2.5f, 2f);
        var gates = new List<BossGate>();
        var bosses = new List<Survivor>();

        for (int y = 0; y < Level.height; y++)
        {
            for (int x = 0; x < Level.width; x++)
            {
                char c = Level.tiles[x, y];
                string id = Level.Id(x, y);
                Vector3 feet = Level.CellBottom(x, y);
                Vector3 center = Level.CellCenter(x, y);

                switch (c)
                {
                    case '@': HeroSpawn = feet; break;
                    case 'S': SpawnStaff(art.scientist, feet, id, removed); break;
                    case 'R': SpawnStaff(art.labRunner, feet, id, removed); break;
                    case 'G': SpawnStaff(art.guard, feet, id, removed); break;
                    case 'Y':
                        Survivor keyGuard = SpawnStaff(art.guard, feet, id, removed);
                        if (keyGuard != null) keyGuard.carriesKeycard = true;
                        break;
                    case 'H': SpawnStaff(art.heavy, feet, id, removed); break;
                    case 'T': SpawnStaff(art.laserTrooper, feet, id, removed); break;
                    case 'A':
                    case 'D':
                        Survivor boss = SpawnStaff(c == 'A' ? art.smasher : art.director, feet, id, removed);
                        if (boss != null) { bosses.Add(boss); LivingBosses++; }
                        break;

                    case '?':
                    case 'M':
                        SupplyCrate crate = Spawn(art.crate, center).GetComponent<SupplyCrate>();
                        crate.levelId = id;
                        crate.containsMedkit = c == 'M';
                        if (removed.Contains(id)) crate.SetUsed();
                        break;
                    case 'o':
                        if (!removed.Contains(id)) Spawn(art.vial, center).GetComponent<Vial>().levelId = id;
                        break;
                    case 'K':
                        Checkpoint cp = Spawn(art.checkpoint, feet).GetComponent<Checkpoint>();
                        cp.levelId = id;
                        if (checkpoint != null && checkpoint.checkpointId == id) cp.SetActive(false);
                        break;
                    case 'L': Spawn(art.lift, feet); break;
                    case 'g': Spawn(art.sedativeGas, center + new Vector3(0, 0.8f, 0)); break;
                    case 'x': SpawnLaserGrid(x, y); break;
                    case 'U':
                        if (!removed.Contains(id)) Spawn(art.turret, feet).GetComponent<AutoTurret>().levelId = id;
                        break;
                    case 'C':
                        if (Level.Get(x, y - 1) != 'C') SpawnDoor(x, y, id, removed);   // bottom cell of a door column
                        break;
                    case '|':
                        if (Level.Get(x, y - 1) != '|') gates.Add(SpawnGate(x, y));
                        break;
                    case '=':
                        if (Level.Get(x - 1, y) != '=') SpawnMovingPlatform(x, y);       // first cell of a run
                        break;
                }
            }
        }

        // ----- Boss arenas: the gates nearest to each boss close behind the hero -----
        foreach (Survivor boss in bosses)
        {
            BossGate leftGate = null, rightGate = null;
            foreach (BossGate g in gates)
            {
                float gx = g.transform.position.x;
                if (gx < boss.transform.position.x && (leftGate == null || gx > leftGate.transform.position.x)) leftGate = g;
                if (gx > boss.transform.position.x && (rightGate == null || gx < rightGate.transform.position.x)) rightGate = g;
            }
            BossArena arena = new GameObject("BossArena_" + boss.displayName).AddComponent<BossArena>();
            arena.transform.SetParent(entityRoot, false);
            arena.Setup(boss, leftGate, rightGate, boss is AdamSmasher ? art : null);
        }

        // ----- The hero -----
        Vector2 spawn = checkpoint != null ? new Vector2(checkpoint.x, checkpoint.y) : HeroSpawn;
        Hero = Instantiate(art.hero, spawn, Quaternion.identity).GetComponent<ZombieController>();
    }

    // ================= Tiles =================

    void BuildTiles()
    {
        for (int y = 0; y < Level.height; y++)
        {
            for (int x = 0; x < Level.width; x++)
            {
                char c = Level.tiles[x, y];
                if (c == '#') groundMap.SetTile(new Vector3Int(x, y, 0), PickGroundTile(x, y));
                else if (c == '-')
                {
                    bool l = Level.Get(x - 1, y) == '-', r = Level.Get(x + 1, y) == '-';
                    TileBase t = !l ? art.platformLeft : !r ? art.platformRight : art.platformMiddle;
                    platformMap.SetTile(new Vector3Int(x, y, 0), t);
                }
            }
        }
        groundMap.CompressBounds();
    }

    /// <summary>Auto-tiling: choose the ground sprite from which neighbours are also ground.</summary>
    TileBase PickGroundTile(int x, int y)
    {
        bool up = Level.IsSolid(x, y + 1);          // above the top row counts as solid (ceiling)
        bool down = Level.IsSolid(x, y - 1) || y == 0;
        bool l = Level.IsSolid(x - 1, y);
        bool r = Level.IsSolid(x + 1, y);

        if (!up)
        {
            if (!l && !r) return down ? art.columnTop : art.single;
            if (!l) return art.topLeft;
            if (!r) return art.topRight;
            return art.top;
        }
        if (!down)
        {
            if (!l && !r) return art.columnBottom;
            if (!l) return art.bottomLeft;
            if (!r) return art.bottomRight;
            return art.bottom;
        }
        if (!l && !r) return art.columnMiddle;
        if (!l) return art.left;
        if (!r) return art.right;
        return art.center;
    }

    // ================= Decoration (no colliders) =================

    void BuildDecor()
    {
        for (int x = 1; x < Level.width - 1; x++)
        {
            int hash = (x * 73856093) ^ (Level.width * 19349663);
            hash = Mathf.Abs(hash);

            for (int y = 1; y < Level.height - 1; y++)
            {
                if (Level.tiles[x, y] != '.') continue;

                // Props standing on the floor, every few tiles.
                if (Level.IsSolid(x, y - 1) && hash % 5 == 0 && art.floorProps.Length > 0 && Level.tiles[x, y] == '.')
                {
                    Sprite s = art.floorProps[(hash / 5) % art.floorProps.Length];
                    Decor(s, new Vector3(x + 0.5f, y, 0), 0.9f, -4, new Color(0.75f, 0.75f, 0.85f), true);
                }
                // Lamps hanging from the ceiling.
                if (Level.IsSolid(x, y + 1) && y + 1 == Level.height - 1 && hash % 7 == 3 && art.ceilingProps.Length > 0)
                {
                    Sprite s = art.ceilingProps[(hash / 7) % art.ceilingProps.Length];
                    SpriteRenderer lamp = Decor(s, new Vector3(x + 0.5f, y + 1f, 0), 0.8f, -4, Color.white, false);
                    lamp.transform.localScale = new Vector3(0.8f, -0.8f, 1f);        // upside down = hanging
                    Fx.Glow(decorRoot, new Vector3(x + 0.5f, y + 0.2f, 0), new Color(1f, 0.9f, 0.6f, 0.18f), 3.5f);
                }
            }

            // Screens and signs on the back wall.
            if (hash % 11 == 4 && art.wallProps.Length > 0)
            {
                int wy = 6 + hash % 3;
                if (Level.InBounds(x, wy) && Level.tiles[x, wy] == '.' && Level.tiles[x, wy - 1] == '.')
                    Decor(art.wallProps[(hash / 11) % art.wallProps.Length], new Vector3(x + 0.5f, wy, 0), 1.1f, -6, new Color(0.55f, 0.6f, 0.75f), false);
            }
        }
    }

    SpriteRenderer Decor(Sprite sprite, Vector3 pos, float size, int order, Color tint, bool bottomAligned)
    {
        GameObject go = new GameObject("Decor");
        go.transform.SetParent(decorRoot, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        sr.color = tint;
        float h = sprite.bounds.size.y;
        float scale = size / Mathf.Max(sprite.bounds.size.x, h);
        go.transform.localScale = Vector3.one * scale;
        // Sprites are centre-pivoted: lift them so their bottom sits on the floor.
        go.transform.position = bottomAligned ? pos + new Vector3(0, h * scale / 2f, 0) : pos;
        return sr;
    }

    // ================= Entity helpers =================

    GameObject Spawn(GameObject prefab, Vector3 position)
    {
        return Instantiate(prefab, position, Quaternion.identity, entityRoot);
    }

    Survivor SpawnStaff(GameObject prefab, Vector3 feet, string id, HashSet<string> removed)
    {
        if (removed.Contains(id)) return null;          // already taken down before the checkpoint
        Survivor s = Spawn(prefab, feet).GetComponent<Survivor>();
        s.levelId = id;
        return s;
    }

    void SpawnLaserGrid(int x, int y)
    {
        // The beam goes up from this cell until it hits something solid (max 4 tiles).
        int h = 1;
        while (h < 4 && !Level.IsSolid(x, y + h)) h++;
        LaserGrid grid = Spawn(art.laserGrid, Level.CellBottom(x, y)).GetComponent<LaserGrid>();
        grid.SetHeight(h);
        grid.startOffset = (x % 3) * 0.7f;
    }

    void SpawnDoor(int x, int y, string id, HashSet<string> removed)
    {
        if (removed.Contains(id)) return;               // opened before the checkpoint
        int h = 1;
        while (Level.Get(x, y + h) == 'C') h++;
        SecurityDoor door = Spawn(art.securityDoor, Level.CellBottom(x, y)).GetComponent<SecurityDoor>();
        door.levelId = id;
        door.SetHeight(h);
    }

    BossGate SpawnGate(int x, int y)
    {
        int h = 1;
        while (Level.Get(x, y + h) == '|') h++;
        BossGate gate = Spawn(art.bossGate, Level.CellBottom(x, y)).GetComponent<BossGate>();
        gate.SetHeight(h);
        return gate;
    }

    void SpawnMovingPlatform(int x, int y)
    {
        int w = 1;
        while (Level.Get(x + w, y) == '=') w++;
        MovingPlatform p = Spawn(art.movingPlatform, new Vector3(x + w / 2f, y + 0.5f, 0)).GetComponent<MovingPlatform>();
        p.SetWidth(w);
    }
}
