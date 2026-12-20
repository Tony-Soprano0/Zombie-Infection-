using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Tilemaps;

/// <summary>
/// Editor build script. Menu: Zombie Infection > Build Everything.
/// Creates (from the art in Assets/Art and Assets/Audio):
///   layers + collision matrix, sprite / audio import settings, generated textures and music,
///   tiles, the hero Animator Controller, all prefabs, the 7 FloorData assets (levels as text),
///   the 3 scenes with their UI, Build Settings, and (BatchBuildAll) the Windows build.
/// Safe to run again: everything in Assets/Generated is rebuilt.
/// </summary>
public static partial class ZombieInfectionBuilder
{
    const string Gen = "Assets/Generated";
    const string TexDir = Gen + "/Textures";
    const string TileDir = Gen + "/Tiles";
    const string PrefabDir = Gen + "/Prefabs";
    const string DataDir = Gen + "/Data";
    const string AnimDir = Gen + "/Animation";
    const string MusicDir = "Assets/Audio/Music";
    const string SceneDir = "Assets/Scenes";
    const string CharDir = "Assets/Art/Characters";
    const string PlatDir = "Assets/Art/Tiles/Platformer";
    const string IndDir = "Assets/Art/Tiles/Industrial";

    public const float CharacterPPU = 180f;

    [MenuItem("Zombie Infection/Build Everything")]
    public static void BuildEverything()
    {
        foreach (string d in new[] { Gen, TexDir, TileDir, PrefabDir, DataDir, AnimDir, MusicDir, SceneDir })
            Directory.CreateDirectory(d);

        SetupLayers();
        GenerateTextures();
        MusicGenerator.GenerateAll(MusicDir);
        AssetDatabase.Refresh();
        ImportSprites();
        ImportAudio();
        AssetDatabase.Refresh();

        PlayerTuning tuning = CreateTuning();
        SoundLibrary sounds = CreateSoundLibrary();
        RuntimeAnimatorController heroAnim = CreateHeroAnimator();
        LevelArt art = CreateTilesAndArt();
        CreatePrefabs(art, tuning, heroAnim);
        FloorData[] floors = CreateFloors();
        AssetDatabase.SaveAssets();

        BuildMainMenuScene(sounds);
        BuildGameplayScene(sounds, art, floors, tuning);
        BuildGameOverScene(sounds);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(SceneDir + "/MainMenu.unity", true),
            new EditorBuildSettingsScene(SceneDir + "/Gameplay.unity", true),
            new EditorBuildSettingsScene(SceneDir + "/GameOver.unity", true),
        };
        PlayerSettings.productName = "Zombie Infection";
        PlayerSettings.companyName = "DefaultCompany";
        PlayerSettings.runInBackground = true;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        AssetDatabase.SaveAssets();
        Debug.Log("[Builder] Everything built.");
    }

    public static void BatchBuildAll()
    {
        BuildEverything();
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Select(s => s.path).ToArray(),
            locationPathName = "Build/ZombieInfection.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("[Builder] Build result: " + report.summary.result + " size " + report.summary.totalSize);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    // =====================================================================
    // Layers
    // =====================================================================

    static void SetupLayers()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        string[] wanted = { "Player", "Enemy", "Projectile" };
        for (int i = 0; i < wanted.Length; i++)
            layers.GetArrayElementAtIndex(8 + i).stringValue = wanted[i];
        tagManager.ApplyModifiedProperties();

        // Collision matrix: the Subject and staff pass through each other (stomp / contact is an overlap check).
        Physics2D.IgnoreLayerCollision(8, 9, true);
        Physics2D.IgnoreLayerCollision(9, 9, true);
        Physics2D.IgnoreLayerCollision(10, 10, true);
        Physics2D.IgnoreLayerCollision(10, 8, true);
        Physics2D.IgnoreLayerCollision(10, 9, true);
    }

    // =====================================================================
    // Generated textures (UI shapes, glows, backgrounds)
    // =====================================================================

    static void SavePng(string name, Texture2D tex)
    {
        File.WriteAllBytes(TexDir + "/" + name + ".png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    static Texture2D NewTex(int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var clear = new Color[w * h];
        t.SetPixels(clear);
        return t;
    }

    static void GenerateTextures()
    {
        var rng = new System.Random(1234);

        // White pixel block
        Texture2D white = NewTex(8, 8);
        for (int x = 0; x < 8; x++) for (int y = 0; y < 8; y++) white.SetPixel(x, y, Color.white);
        SavePng("white", white);

        // Soft radial glow
        Texture2D glow = NewTex(128, 128);
        for (int x = 0; x < 128; x++) for (int y = 0; y < 128; y++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f)) / 64f;
            float a = Mathf.Clamp01(1f - d);
            glow.SetPixel(x, y, new Color(1, 1, 1, a * a));
        }
        SavePng("glow", glow);

        // Spark (small hard circle with soft edge)
        Texture2D spark = NewTex(32, 32);
        for (int x = 0; x < 32; x++) for (int y = 0; y < 32; y++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 16f;
            spark.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1f - d) * 3f)));
        }
        SavePng("spark", spark);

        // Rounded rectangle for UI (9-sliced)
        SavePng("ui_round", RoundedRect(64, 64, 14, Color.white, 0, Color.clear));
        SavePng("ui_frame", RoundedRect(64, 64, 14, new Color(1, 1, 1, 0f), 3, Color.white));

        // Vignette
        Texture2D vig = NewTex(256, 256);
        for (int x = 0; x < 256; x++) for (int y = 0; y < 256; y++)
        {
            float dx = (x - 127.5f) / 128f, dy = (y - 127.5f) / 128f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            vig.SetPixel(x, y, new Color(0, 0, 0, Mathf.Clamp01((d - 0.55f) * 1.6f)));
        }
        SavePng("vignette", vig);

        // Moving platform strip: metal with a hazard-stripe top
        Texture2D plat = NewTex(64, 32);
        for (int x = 0; x < 64; x++) for (int y = 0; y < 32; y++)
        {
            Color c = new Color(0.28f, 0.31f, 0.38f);
            if (y > 26) c = new Color(0.55f, 0.6f, 0.7f);
            else if (y > 20) c = ((x + y) / 6) % 2 == 0 ? new Color(0.98f, 0.78f, 0.15f) : new Color(0.12f, 0.12f, 0.14f);
            if (y < 2 || x < 2 || x > 61) c *= 0.6f;
            c.a = 1f;
            plat.SetPixel(x, y, c);
        }
        SavePng("platform_strip", plat);

        // Security door panel (tiles vertically)
        Texture2D door = NewTex(64, 64);
        for (int x = 0; x < 64; x++) for (int y = 0; y < 64; y++)
        {
            Color c = new Color(0.2f, 0.24f, 0.3f);
            if (x < 6 || x > 57) c = ((x + y) / 5) % 2 == 0 ? new Color(0.95f, 0.75f, 0.1f) : new Color(0.1f, 0.1f, 0.12f);
            else if (x == 31 || x == 32) c = new Color(0.08f, 0.1f, 0.14f);
            else if (y % 16 == 0) c = new Color(0.32f, 0.36f, 0.44f);
            c.a = 1f;
            door.SetPixel(x, y, c);
        }
        SavePng("door_panel", door);

        // Boss gate bars
        Texture2D bars = NewTex(64, 64);
        for (int x = 0; x < 64; x++) for (int y = 0; y < 64; y++)
        {
            bool bar = (x % 16) >= 5 && (x % 16) <= 10;
            bool rail = y % 32 < 4;
            if (bar || rail) bars.SetPixel(x, y, new Color(0.85f, 0.85f, 0.9f, 1f));
        }
        SavePng("gate_bars", bars);

        // Boss doors
        SavePng("bossdoor_closed", BossDoor(false));
        SavePng("bossdoor_open", BossDoor(true));

        // Backgrounds
        SavePng("bg_sky", Sky(512, 512, rng));
        SavePng("bg_city_far", City(1024, 512, rng, new Color(0.10f, 0.07f, 0.20f), 0.35f, 0.75f, 0.35f));
        SavePng("bg_city_near", City(1024, 512, rng, new Color(0.05f, 0.04f, 0.10f), 0.2f, 0.6f, 0.6f));
        SavePng("bg_wall", LabWall(512, 512, rng));
    }

    static Texture2D RoundedRect(int w, int h, int r, Color fill, int border, Color borderColor)
    {
        Texture2D t = NewTex(w, h);
        for (int x = 0; x < w; x++) for (int y = 0; y < h; y++)
        {
            float cx = Mathf.Clamp(x + 0.5f, r, w - r), cy = Mathf.Clamp(y + 0.5f, r, h - r);
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
            float inside = Mathf.Clamp01(r - d + 0.5f);
            if (inside <= 0f) continue;
            Color c = fill;
            if (border > 0 && d > r - border - 0.5f) c = borderColor;
            else if (border > 0)
            {
                // inner edge distance for straight parts
                float edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                if (edge < border) c = borderColor;
            }
            c.a *= inside;
            t.SetPixel(x, y, c);
        }
        return t;
    }

    static Texture2D BossDoor(bool open)
    {
        Texture2D t = NewTex(128, 192);
        for (int x = 0; x < 128; x++) for (int y = 0; y < 192; y++)
        {
            Color c = new Color(0.16f, 0.17f, 0.22f);
            bool frame = x < 10 || x > 117 || y > 181;
            if (frame) c = ((x + y) / 8) % 2 == 0 ? new Color(0.85f, 0.15f, 0.15f) : new Color(0.1f, 0.1f, 0.12f);
            else if (open) c = new Color(0.02f, 0.02f, 0.04f) + new Color(0.3f, 0.05f, 0.05f) * (1f - y / 192f);
            else
            {
                if (x == 63 || x == 64) c = new Color(0.05f, 0.05f, 0.07f);
                if (y % 24 == 0) c = new Color(0.25f, 0.27f, 0.33f);
                if (Mathf.Abs(x - 64) < 20 && Mathf.Abs(y - 120) < 6) c = new Color(1f, 0.2f, 0.2f);
            }
            c.a = 1f;
            t.SetPixel(x, y, c);
        }
        return t;
    }

    static Texture2D Sky(int w, int h, System.Random rng)
    {
        Texture2D t = NewTex(w, h);
        Color top = new Color(0.03f, 0.02f, 0.08f), mid = new Color(0.16f, 0.05f, 0.25f), low = new Color(0.55f, 0.12f, 0.35f);
        for (int y = 0; y < h; y++)
        {
            float k = y / (float)h;
            Color c = k > 0.5f ? Color.Lerp(mid, top, (k - 0.5f) * 2f) : Color.Lerp(low, mid, k * 2f);
            for (int x = 0; x < w; x++) t.SetPixel(x, y, c);
        }
        for (int i = 0; i < 160; i++)
        {
            int x = rng.Next(w), y = rng.Next(h / 2, h);
            float b = (float)rng.NextDouble() * 0.6f + 0.2f;
            t.SetPixel(x, y, new Color(b, b, b + 0.1f, 1f));
        }
        return t;
    }

    static Texture2D City(int w, int h, System.Random rng, Color body, float minH, float maxH, float windowChance)
    {
        Texture2D t = NewTex(w, h);
        Color[] neon = { new Color(0f, 0.9f, 1f), new Color(1f, 0.2f, 0.7f), new Color(1f, 0.85f, 0.3f), new Color(0.6f, 0.3f, 1f) };
        int x = 0;
        while (x < w)
        {
            int bw = rng.Next(40, 110);
            int bh = (int)(h * (minH + (float)rng.NextDouble() * (maxH - minH)));
            Color win = neon[rng.Next(neon.Length)];
            for (int i = x; i < Mathf.Min(w, x + bw); i++)
            {
                for (int j = 0; j < bh; j++)
                {
                    Color c = body;
                    bool isWindow = (i - x) % 8 >= 3 && (i - x) % 8 <= 5 && j % 12 >= 4 && j % 12 <= 8 && i - x > 4 && i - x < bw - 4 && j < bh - 8;
                    if (isWindow && ((i - x) / 8 * 31 + j / 12 * 17 + x) % 100 < windowChance * 100f)
                        c = Color.Lerp(body, win, 0.65f);
                    if (j >= bh - 2) c = Color.Lerp(body, win, 0.8f);     // neon roof edge
                    t.SetPixel(i, j, c);
                }
                // antenna
                if (i == x + bw / 2 && rng.Next(3) == 0)
                    for (int j = bh; j < Mathf.Min(h, bh + 30); j++) t.SetPixel(i, j, body);
            }
            x += bw + rng.Next(0, 12);
        }
        return t;
    }

    /// <summary>Lab wall with big windows (transparent) so the city shows through.</summary>
    static Texture2D LabWall(int w, int h, System.Random rng)
    {
        Texture2D t = NewTex(w, h);
        for (int x = 0; x < w; x++) for (int y = 0; y < h; y++)
        {
            Color c = new Color(0.62f, 0.66f, 0.75f);
            if (y % 128 < 3 || x % 128 < 3) c = new Color(0.45f, 0.48f, 0.56f);     // panel seams
            if (y % 128 == 3 || x % 128 == 3) c = new Color(0.75f, 0.78f, 0.85f);
            // Window: upper middle of each 256-wide section
            int wx = x % 256, wy = y;
            bool window = wx > 40 && wx < 216 && wy > 230 && wy < 440;
            bool frame = wx > 32 && wx < 224 && wy > 222 && wy < 448 && !window;
            if (window) c = new Color(0, 0, 0, 0);
            else if (frame) c = new Color(0.3f, 0.32f, 0.38f);
            else if (wx > 40 && wx < 216 && wy > 100 && wy < 104) c = new Color(0.2f, 0.9f, 1f);   // light strip
            else c.a = 1f;
            if (!window) { c.a = 1f; c *= 0.9f + (float)rng.NextDouble() * 0.04f; c.a = 1f; }
            t.SetPixel(x, y, c);
        }
        return t;
    }

    // =====================================================================
    // Import settings
    // =====================================================================

    static void ImportSprites()
    {
        // Characters: Bottom Center pivot (feet), high resolution so Bilinear filtering (see README for the PPU 16 deviation).
        foreach (string path in FindAssets("t:Texture2D", CharDir))
            SetSprite(path, CharacterPPU, SpriteAlignment.BottomCenter, FilterMode.Bilinear);
        foreach (string path in FindAssets("t:Texture2D", PlatDir))
            SetSprite(path, 64f, SpriteAlignment.Center, FilterMode.Bilinear);
        foreach (string path in FindAssets("t:Texture2D", IndDir))
            SetSprite(path, 70f, SpriteAlignment.Center, FilterMode.Bilinear);

        foreach (string path in FindAssets("t:Texture2D", TexDir))
        {
            string n = Path.GetFileNameWithoutExtension(path);
            switch (n)
            {
                case "ui_round": case "ui_frame": SetSprite(path, 100f, SpriteAlignment.Center, FilterMode.Bilinear, new Vector4(20, 20, 20, 20)); break;
                case "white": SetSprite(path, 8f, SpriteAlignment.Center, FilterMode.Point, new Vector4(2, 2, 2, 2)); break;
                case "platform_strip": SetSprite(path, 64f, SpriteAlignment.Center, FilterMode.Bilinear, new Vector4(4, 0, 4, 0)); break;
                case "door_panel": case "gate_bars": SetSprite(path, 64f, SpriteAlignment.Center, FilterMode.Bilinear, Vector4.zero, true); break;
                case "bossdoor_closed": case "bossdoor_open": SetSprite(path, 40f, SpriteAlignment.Center, FilterMode.Bilinear); break;
                case "bg_sky": SetSprite(path, 512f / 12f, SpriteAlignment.Center, FilterMode.Bilinear, Vector4.zero, true, TextureWrapMode.Repeat); break;
                case "bg_city_far": case "bg_city_near": SetSprite(path, 512f / 9f, SpriteAlignment.BottomCenter, FilterMode.Bilinear, Vector4.zero, true, TextureWrapMode.Repeat); break;
                case "bg_wall": SetSprite(path, 512f / 14f, SpriteAlignment.BottomCenter, FilterMode.Bilinear, Vector4.zero, true, TextureWrapMode.Repeat); break;
                default: SetSprite(path, 100f, SpriteAlignment.Center, FilterMode.Bilinear); break;
            }
        }
    }

    static IEnumerable<string> FindAssets(string filter, string folder) =>
        AssetDatabase.FindAssets(filter, new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Distinct();

    static void SetSprite(string path, float ppu, SpriteAlignment align, FilterMode filter, Vector4 border = default, bool fullRect = false, TextureWrapMode wrap = TextureWrapMode.Clamp)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.filterMode = filter;
        ti.wrapMode = wrap;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = 2048;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spritePixelsPerUnit = ppu;
        s.spriteAlignment = (int)align;
        s.spriteMeshType = fullRect || border != Vector4.zero ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
        s.spriteBorder = border;
        s.spriteExtrude = 1;
        ti.SetTextureSettings(s);
        ti.SaveAndReimport();
    }

    static void ImportAudio()
    {
        foreach (string path in FindAssets("t:AudioClip", "Assets/Audio"))
        {
            var ai = AssetImporter.GetAtPath(path) as AudioImporter;
            if (ai == null) continue;
            bool music = path.StartsWith(MusicDir);
            AudioImporterSampleSettings s = ai.defaultSampleSettings;
            // Short effects: Decompress On Load (no delay when played). Music: Streaming (low memory).
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.6f : 0.8f;
            ai.defaultSampleSettings = s;
            ai.forceToMono = !music;
            ai.SaveAndReimport();
        }
    }

    // =====================================================================
    // Asset helpers
    // =====================================================================

    static Sprite Tex(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(TexDir + "/" + name + ".png");
    static Sprite Plat(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(PlatDir + "/" + name + ".png");
    static Sprite Ind(int n) => AssetDatabase.LoadAssetAtPath<Sprite>(IndDir + "/platformIndustrial_" + n.ToString("000") + ".png");
    static Sprite Pose(string character, string pose) =>
        AssetDatabase.LoadAssetAtPath<Sprite>(CharDir + "/" + character + "/character_" + CharFilePrefix(character) + "_" + pose + ".png");

    static string CharFilePrefix(string folder)
    {
        // Folder "MalePerson" -> file prefix "malePerson" etc.
        string[] files = Directory.GetFiles(CharDir + "/" + folder, "character_*_idle.png");
        if (files.Length == 0) return folder.ToLower();
        string f = Path.GetFileNameWithoutExtension(files[0]);
        return f.Substring("character_".Length, f.Length - "character_".Length - "_idle".Length);
    }

    static Sprite[] Poses(string character, params string[] poses) => poses.Select(p => Pose(character, p)).Where(s => s != null).ToArray();

    static T CreateOrReplace<T>(T asset, string path) where T : Object
    {
        if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static PlayerTuning CreateTuning()
    {
        string path = DataDir + "/PlayerTuning.asset";
        PlayerTuning t = AssetDatabase.LoadAssetAtPath<PlayerTuning>(path);
        if (t == null) t = CreateOrReplace(ScriptableObject.CreateInstance<PlayerTuning>(), path);
        return t;
    }

    static SoundLibrary CreateSoundLibrary()
    {
        SoundLibrary lib = ScriptableObject.CreateInstance<SoundLibrary>();
        var entries = new List<SoundLibrary.Entry>();
        foreach (Sfx id in System.Enum.GetValues(typeof(Sfx)))
        {
            string name = Snake(id.ToString());
            var clips = new List<AudioClip>();
            foreach (string folder in new[] { "Assets/Audio/SFX", "Assets/Audio/Jingles" })
            {
                AudioClip exact = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + "/" + name + ".ogg");
                if (exact != null) clips.Add(exact);
                for (int i = 1; i <= 4; i++)
                {
                    AudioClip numbered = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + "/" + name + i + ".ogg");
                    if (numbered != null) clips.Add(numbered);
                }
            }
            if (clips.Count == 0) Debug.LogWarning("[Builder] No sound for " + id);
            float vol = id switch
            {
                Sfx.Step => 0.5f, Sfx.UiClick => 0.7f, Sfx.Gas => 0.6f, Sfx.LevelComplete => 0.9f, Sfx.Victory => 0.9f,
                _ => 1f
            };
            entries.Add(new SoundLibrary.Entry { id = id, clips = clips.ToArray(), volume = vol });
        }
        lib.effects = entries.ToArray();
        lib.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicDir + "/music_menu.wav");
        lib.levelMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicDir + "/music_level.wav");
        lib.bossMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicDir + "/music_boss.wav");
        lib.storyMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicDir + "/music_story.wav");
        return CreateOrReplace(lib, DataDir + "/SoundLibrary.asset");
    }

    static string Snake(string s)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            if (i > 0 && char.IsUpper(s[i])) sb.Append('_');
            sb.Append(char.ToLowerInvariant(s[i]));
        }
        return sb.ToString();
    }

    static AudioMixer FindMixer() => AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/MainMixer.mixer");
}
