using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>Builder part 4: the three scenes and all UI (Canvas Scaler 1920x1080, Match 0.5, corner anchors).</summary>
public static partial class ZombieInfectionBuilder
{
    static readonly Color PanelColor = new Color(0.035f, 0.045f, 0.085f, 0.94f);
    static readonly Color Cyan = new Color(0.1f, 0.92f, 1f);
    static readonly Color Yellow = new Color(1f, 0.84f, 0.29f);
    static readonly Color Muted = new Color(0.56f, 0.64f, 0.78f);
    static readonly Color Danger = new Color(1f, 0.28f, 0.38f);

    static Font fontBold, fontSemi;

    static void LoadFonts()
    {
        fontBold = AssetDatabase.LoadAssetAtPath<Font>("Assets/ThirdParty/Fonts/Rajdhani-Bold.ttf");
        fontSemi = AssetDatabase.LoadAssetAtPath<Font>("Assets/ThirdParty/Fonts/Rajdhani-SemiBold.ttf") ?? fontBold;
    }

    // =====================================================================
    // Common scene pieces
    // =====================================================================

    static Scene NewScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

    static Camera MakeCamera(Color bg)
    {
        GameObject go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        Camera cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.625f;          // 1080 / 2 / 96
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bg;
        go.transform.position = new Vector3(0, 0, -10);
        go.AddComponent<AudioListener>();
        return cam;
    }

    static void MakeEventSystem()
    {
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        InputSystemUIInputModule module = es.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
    }

    static void MakeAudioManager(SoundLibrary sounds)
    {
        GameObject go = new GameObject("AudioManager");
        AudioManager am = go.AddComponent<AudioManager>();
        am.library = sounds;
        am.musicSource = go.AddComponent<AudioSource>();
        am.musicSource.loop = true;
        am.musicSource.playOnAwake = false;
        am.sfxSource = go.AddComponent<AudioSource>();
        am.sfxSource.playOnAwake = false;
        AudioMixer mixer = FindMixer();
        if (mixer != null)
        {
            am.mixer = mixer;
            AudioMixerGroup[] music = mixer.FindMatchingGroups("Music");
            AudioMixerGroup[] sfx = mixer.FindMatchingGroups("SFX");
            if (music.Length > 0) am.musicSource.outputAudioMixerGroup = music[0];
            if (sfx.Length > 0) am.sfxSource.outputAudioMixerGroup = sfx[0];
        }
    }

    static Canvas MakeCanvas(string name, int order)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        CanvasScaler cs = go.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return c;
    }

    static void AddFader(Transform canvas)
    {
        Image img = MakeImage(canvas, "Fader", Tex("white"), Color.black, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        img.raycastTarget = false;
        ScreenFader f = img.gameObject.AddComponent<ScreenFader>();
        f.image = img;
    }

    // =====================================================================
    // UI helpers
    // =====================================================================

    static RectTransform UI(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot ?? (anchorMin + anchorMax) / 2f;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static Image MakeImage(Transform parent, string name, Sprite sprite, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        RectTransform rt = UI(parent, name, anchorMin, anchorMax, pos, size, pivot);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        return img;
    }

    static Text MakeText(Transform parent, string name, string text, int size, Color color, TextAnchor align,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 boxSize, bool bold = true, Vector2? pivot = null)
    {
        RectTransform rt = UI(parent, name, anchorMin, anchorMax, pos, boxSize, pivot);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = bold ? fontBold : fontSemi;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static Shadow AddShadow(Component c, float alpha = 0.7f, float dist = 3f)
    {
        Shadow s = c.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0, 0, 0, alpha);
        s.effectDistance = new Vector2(dist, -dist);
        return s;
    }

    static Image Panel(Transform parent, string name, Vector2 pos, Vector2 size, Color? accent = null)
    {
        Image img = MakeImage(parent, name, Tex("ui_round"), PanelColor, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        img.raycastTarget = true;
        Image frame = MakeImage(img.transform, "Frame", Tex("ui_frame"), new Color(1, 1, 1, 0.08f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image bar = MakeImage(img.transform, "Accent", Tex("white"), accent ?? Cyan, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -2), new Vector2(-40, 4), new Vector2(0.5f, 1f));
        return img;
    }

    static Button MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize = 34)
    {
        Image bg = MakeImage(parent, name, Tex("ui_round"), Color.white, anchor, anchor, pos, size);
        bg.raycastTarget = true;
        Button b = bg.gameObject.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.normalColor = new Color(0.09f, 0.12f, 0.2f, 0.95f);
        cb.highlightedColor = new Color(0.05f, 0.55f, 0.65f, 1f);
        cb.selectedColor = new Color(0.05f, 0.62f, 0.72f, 1f);
        cb.pressedColor = Yellow;
        cb.disabledColor = new Color(0.08f, 0.09f, 0.12f, 0.7f);
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        b.targetGraphic = bg;
        // Left accent stripe
        MakeImage(bg.transform, "Stripe", Tex("white"), new Color(Cyan.r, Cyan.g, Cyan.b, 0.9f), new Vector2(0, 0), new Vector2(0, 1), new Vector2(8, 0), new Vector2(5, -18), new Vector2(0, 0.5f));
        Text t = MakeText(bg.transform, "Label", label, fontSize, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        AddShadow(t, 0.5f, 2f);
        Navigation nav = b.navigation;
        nav.mode = Navigation.Mode.Automatic;
        b.navigation = nav;
        return b;
    }

    static Slider MakeSlider(Transform parent, string name, string label, Vector2 pos)
    {
        RectTransform root = UI(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(620, 70));
        MakeText(root, "Label", label, 30, Muted, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(200, 60), true, new Vector2(0, 0.5f));
        RectTransform sRt = UI(root, "Slider", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(220, 0), new Vector2(400, 36), new Vector2(0, 0.5f));
        Slider s = sRt.gameObject.AddComponent<Slider>();
        Image back = MakeImage(sRt, "Background", Tex("ui_round"), new Color(0.12f, 0.15f, 0.24f), new Vector2(0, 0.25f), new Vector2(1, 0.75f), Vector2.zero, Vector2.zero);
        RectTransform fillArea = UI(sRt, "Fill Area", new Vector2(0, 0.25f), new Vector2(1, 0.75f), Vector2.zero, new Vector2(-20, 0));
        Image fill = MakeImage(fillArea, "Fill", Tex("ui_round"), Cyan, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(10, 0));
        RectTransform handleArea = UI(sRt, "Handle Slide Area", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-20, 0));
        Image handle = MakeImage(handleArea, "Handle", Tex("ui_round"), Color.white, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(26, 6));
        handle.raycastTarget = true;
        s.fillRect = fill.rectTransform;
        s.handleRect = handle.rectTransform;
        s.targetGraphic = handle;
        s.minValue = 0f; s.maxValue = 1f; s.value = 0.8f;
        ColorBlock cb = s.colors;
        cb.highlightedColor = Yellow; cb.selectedColor = Yellow;
        s.colors = cb;
        return s;
    }

    static void SettingsPanel(Transform canvas, ScreenManager sm)
    {
        Image p = Panel(canvas, "SettingsPanel", Vector2.zero, new Vector2(760, 470));
        MakeText(p.transform, "Title", "SETTINGS", 54, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(600, 70));
        sm.musicSlider = MakeSlider(p.transform, "Music", "MUSIC", new Vector2(0, 60));
        sm.sfxSlider = MakeSlider(p.transform, "SFX", "EFFECTS", new Vector2(0, -30));
        sm.settingsBackButton = MakeButton(p.transform, "Back", "BACK", new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(320, 70));
        sm.settingsPanel = p.gameObject;
    }

    static GameObject Dimmer(Transform canvas)
    {
        Image d = MakeImage(canvas, "Dimmer", Tex("white"), new Color(0, 0, 0, 0.62f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        d.raycastTarget = true;
        return d.gameObject;
    }

    // =====================================================================
    // World backgrounds
    // =====================================================================

    static SpriteRenderer BgLayer(string name, Sprite sprite, Vector3 pos, Vector2 size, int order, Color color, float parallax, float yFollow, float baseY)
    {
        GameObject go = new GameObject(name);
        go.transform.position = pos;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = size;
        sr.sortingOrder = order;
        sr.color = color;
        if (parallax >= 0f)
        {
            Parallax p = go.AddComponent<Parallax>();
            p.factor = parallax;
            p.yFollow = yFollow;
            p.baseY = baseY;
        }
        return sr;
    }

    static void MenuBackdrop(bool showHero)
    {
        BgLayer("Sky", Tex("bg_sky"), new Vector3(0, 0, 10), new Vector2(26, 12), -100, Color.white, -1, 0, 0);
        BgLayer("CityFar", Tex("bg_city_far"), new Vector3(0, -4.2f, 9), new Vector2(40, 9), -95, new Color(0.8f, 0.8f, 1f), -1, 0, 0);
        BgLayer("CityNear", Tex("bg_city_near"), new Vector3(3, -5.6f, 8), new Vector2(40, 9), -90, Color.white, -1, 0, 0);

        // Floor strip
        for (int i = -11; i <= 11; i++)
        {
            GameObject t = new GameObject("Floor");
            t.transform.position = new Vector3(i + 0.5f, -5.1f, 0);
            SpriteRenderer sr = t.AddComponent<SpriteRenderer>();
            sr.sprite = Plat("terrain_stone_block_top");
            sr.sortingOrder = -10;
            sr.color = new Color(0.65f, 0.7f, 0.85f);
        }
        if (!showHero) return;

        // Adam Smasher looming in the back, the Subject in front.
        GameObject smasher = new GameObject("SmasherSilhouette");
        smasher.transform.position = new Vector3(6.6f, -4.6f, 0);
        smasher.transform.localScale = new Vector3(-3.6f, 3.6f, 1f);
        SpriteRenderer ss = smasher.AddComponent<SpriteRenderer>();
        ss.sprite = Pose("Robot", "idle");
        ss.color = new Color(0.45f, 0.1f, 0.12f, 1f);
        ss.sortingOrder = -8;
        GameObject redGlow = new GameObject("RedGlow");
        redGlow.transform.position = new Vector3(6.6f, -0.5f, 0);
        redGlow.transform.localScale = Vector3.one * 11f;
        SpriteRenderer rg = redGlow.AddComponent<SpriteRenderer>();
        rg.sprite = Tex("glow"); rg.color = new Color(1f, 0.15f, 0.3f, 0.28f); rg.sortingOrder = -9;

        GameObject hero = new GameObject("Subject");
        hero.transform.position = new Vector3(3.6f, -4.6f, 0);
        hero.transform.localScale = Vector3.one * 2.6f;
        SpriteRenderer hs = hero.AddComponent<SpriteRenderer>();
        hs.sprite = Pose("Zombie", "attack1") ?? Pose("Zombie", "idle");
        hs.sortingOrder = -5;
        GameObject aura = new GameObject("Aura");
        aura.transform.position = new Vector3(3.6f, -2.2f, 0);
        aura.transform.localScale = Vector3.one * 6f;
        SpriteRenderer ar = aura.AddComponent<SpriteRenderer>();
        ar.sprite = Tex("glow"); ar.color = new Color(0.3f, 1f, 0.35f, 0.22f); ar.sortingOrder = -6;
    }

    // =====================================================================
    // MAIN MENU
    // =====================================================================

    static void BuildMainMenuScene(SoundLibrary sounds)
    {
        LoadFonts();
        Scene scene = NewScene();
        MakeCamera(new Color(0.02f, 0.02f, 0.05f));
        MenuBackdrop(true);
        MakeEventSystem();
        MakeAudioManager(sounds);

        Canvas canvas = MakeCanvas("Canvas", 0);
        Transform c = canvas.transform;
        MakeImage(c, "Vignette", Tex("vignette"), Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        // Left gradient panel so the menu reads well over the city.
        MakeImage(c, "LeftShade", Tex("white"), new Color(0.01f, 0.01f, 0.03f, 0.72f), new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(820, 0), new Vector2(0, 0.5f));

        ScreenManager sm = new GameObject("ScreenManager").AddComponent<ScreenManager>();

        // ---------- Main panel ----------
        RectTransform main = UI(c, "MainPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        sm.mainPanel = main.gameObject;
        Text tag = MakeText(main, "Tag", "PROJECT LAZARUS  //  SUBJECT S-17", 26, Cyan, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -150), new Vector2(700, 40), true, new Vector2(0, 0.5f));
        Text title = MakeText(main, "Title", "ZOMBIE\nINFECTION", 138, Color.white, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(104, -175), new Vector2(760, 280), true, new Vector2(0, 1));
        title.lineSpacing = 0.78f;
        AddShadow(title, 0.8f, 5f);
        Outline glowLine = title.gameObject.AddComponent<Outline>();
        glowLine.effectColor = new Color(0.3f, 1f, 0.35f, 0.35f);
        glowLine.effectDistance = new Vector2(2, -2);
        MakeText(main, "Subtitle", "ESCAPE THE TOWER. INFECT EVERYONE.", 30, Yellow, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -470), new Vector2(700, 40), true, new Vector2(0, 0.5f));

        float y = -520f;
        Vector2 bs = new Vector2(440, 74);
        Vector2 a = new Vector2(0, 1);
        sm.continueButton = MakeButton(main, "Continue", "CONTINUE", a, new Vector2(110, y), bs); y -= 90;
        sm.newGameButton = MakeButton(main, "NewGame", "NEW GAME", a, new Vector2(110, y), bs); y -= 90;
        sm.levelSelectButton = MakeButton(main, "LevelSelect", "LEVEL SELECT", a, new Vector2(110, y), bs); y -= 90;
        sm.settingsButton = MakeButton(main, "Settings", "SETTINGS", a, new Vector2(110, y), bs); y -= 90;
        sm.quitButton = MakeButton(main, "Quit", "QUIT", a, new Vector2(110, y), bs);
        sm.continueInfo = MakeText(sm.continueButton.transform, "Info", "", 22, Yellow, TextAnchor.MiddleLeft, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(20, 0), new Vector2(360, 40), true, new Vector2(0, 0.5f));
        sm.bestScoreText = MakeText(main, "Best", "", 28, Muted, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-60, -60), new Vector2(500, 40), true, new Vector2(1, 0.5f));

        MakeText(main, "Controls", "A / D  MOVE     SPACE  JUMP     J  SCRATCH     K  BITE     ESC  PAUSE",
            24, Muted, TextAnchor.MiddleRight, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-60, 110), new Vector2(1100, 36), true, new Vector2(1, 0.5f));
        MakeText(main, "Disclaimer",
            "Non-commercial Cyberpunk fan project. Not affiliated with CD PROJEKT RED or R. Talsorian Games. No official art, music or logos are used.\n" +
            "Art and sound effects: Kenney.nl (CC0)  -  Font: Rajdhani (SIL OFL)  -  Music: generated for this game.",
            20, new Color(0.5f, 0.55f, 0.65f), TextAnchor.LowerCenter, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(1800, 60), false);

        // ---------- Confirm new game ----------
        Image confirm = Panel(c, "ConfirmPanel", Vector2.zero, new Vector2(820, 360), Danger);
        MakeText(confirm.transform, "Q", "START A NEW GAME?", 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(760, 60));
        MakeText(confirm.transform, "Info", "Your saved progress and checkpoint will be erased.", 28, Muted, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(760, 40), false);
        sm.confirmYes = MakeButton(confirm.transform, "Yes", "ERASE & START", new Vector2(0.5f, 0), new Vector2(-180, 80), new Vector2(320, 70));
        sm.confirmNo = MakeButton(confirm.transform, "No", "CANCEL", new Vector2(0.5f, 0), new Vector2(180, 80), new Vector2(320, 70));
        sm.confirmPanel = confirm.gameObject;

        // ---------- Level select ----------
        Image ls = Panel(c, "LevelSelectPanel", Vector2.zero, new Vector2(1240, 640));
        MakeText(ls.transform, "Title", "LEVEL SELECT", 56, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -65), new Vector2(800, 70));
        string[] names = { "HOLDING CELLS", "TEST LABS", "DRUG STORAGE", "SECURITY WING", "ARMOURY", "WEAPONS DIVISION", "DIRECTOR'S OFFICE" };
        sm.levelButtons = new Button[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            int col = i % 2, row = i / 2;
            Vector2 pos = new Vector2(col == 0 ? -290 : 290, 150 - row * 95);
            if (i == names.Length - 1) pos = new Vector2(0, 150 - row * 95);
            Button b = MakeButton(ls.transform, "Floor" + (i + 1), (i + 1) + "  " + names[i], new Vector2(0.5f, 0.5f), pos, new Vector2(540, 78), 32);
            sm.levelButtons[i] = b;
        }
        sm.levelBackButton = MakeButton(ls.transform, "Back", "BACK", new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(300, 66));
        sm.levelSelectPanel = ls.gameObject;

        SettingsPanel(c, sm);
        AddFader(c);

        EditorSceneManager.SaveScene(scene, SceneDir + "/MainMenu.unity");
    }

    // =====================================================================
    // GAMEPLAY
    // =====================================================================

    static void BuildGameplayScene(SoundLibrary sounds, LevelArt art, FloorData[] floors, PlayerTuning tuning)
    {
        LoadFonts();
        Scene scene = NewScene();
        Camera cam = MakeCamera(new Color(0.03f, 0.02f, 0.07f));
        cam.transform.position = new Vector3(10, 5.625f, -10);
        CameraFollow follow = cam.gameObject.AddComponent<CameraFollow>();

        // Parallax background: sky (glued to camera), far city, near city, lab wall with windows.
        BgLayer("Sky", Tex("bg_sky"), new Vector3(0, 6, 10), new Vector2(60, 12), -100, Color.white, 0f, 1f, 6.5f);
        BgLayer("CityFar", Tex("bg_city_far"), new Vector3(0, 2, 9), new Vector2(60, 9), -95, new Color(0.75f, 0.75f, 1f), 0.06f, 0.95f, 2.5f);
        BgLayer("CityNear", Tex("bg_city_near"), new Vector3(0, 1, 8), new Vector2(60, 9), -90, Color.white, 0.16f, 0.85f, 1.2f);
        SpriteRenderer wall = BgLayer("LabWall", Tex("bg_wall"), new Vector3(0, 0, 7), new Vector2(60, 14), -80, new Color(0.3f, 0.33f, 0.42f), 0.92f, 0f, 0f);

        // Tilemaps
        GameObject grid = new GameObject("Grid");
        grid.AddComponent<Grid>();
        Tilemap ground = MakeTilemap(grid.transform, "Ground", 0, false);
        Tilemap platforms = MakeTilemap(grid.transform, "OneWayPlatforms", 1, true);

        Transform entities = new GameObject("Entities").transform;
        Transform decor = new GameObject("Decor").transform;

        // Managers
        GameObject managers = new GameObject("Managers");
        LevelBuilder lb = managers.AddComponent<LevelBuilder>();
        lb.art = art; lb.groundMap = ground; lb.platformMap = platforms; lb.entityRoot = entities; lb.decorRoot = decor;
        PlaytestLog log = managers.AddComponent<PlaytestLog>();
        Fx fx = managers.AddComponent<Fx>();
        fx.glowSprite = Tex("glow"); fx.sparkSprite = Tex("spark"); fx.popupFont = fontBold;
        GameManager gm = managers.AddComponent<GameManager>();
        gm.floors = floors; gm.builder = lb; gm.cameraFollow = follow; gm.playtestLog = log; gm.backgroundTint = wall;

        MakeEventSystem();
        MakeAudioManager(sounds);

        // ---------- HUD ----------
        Canvas canvas = MakeCanvas("HUD", 0);
        Transform c = canvas.transform;
        MakeImage(c, "Vignette", Tex("vignette"), new Color(1, 1, 1, 0.8f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        HUDController hud = canvas.gameObject.AddComponent<HUDController>();

        // Top-left: health
        Image hp = MakeImage(c, "HealthPanel", Tex("ui_round"), new Color(0.03f, 0.04f, 0.08f, 0.8f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(560, 120), new Vector2(0, 1));
        Image portraitBg = MakeImage(hp.transform, "PortraitBg", Tex("ui_round"), new Color(0.15f, 0.35f, 0.15f, 0.9f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(92, 92), new Vector2(0, 0.5f));
        Image portrait = MakeImage(portraitBg.transform, "Portrait", Pose("Zombie", "idle"), Color.white, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(84, 112), new Vector2(0.5f, 0));
        portrait.preserveAspect = true;
        portraitBg.gameObject.AddComponent<RectMask2D>();
        MakeText(hp.transform, "Name", "SUBJECT S-17", 26, Cyan, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(122, -26), new Vector2(300, 34), true, new Vector2(0, 0.5f));
        hud.healthText = MakeText(hp.transform, "HPText", "100 / 100", 24, Color.white, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-22, -26), new Vector2(200, 34), true, new Vector2(1, 0.5f));
        MakeImage(hp.transform, "BarBack", Tex("ui_round"), new Color(0.12f, 0.05f, 0.07f, 1f), new Vector2(0, 0), new Vector2(1, 0), new Vector2(122, 24), new Vector2(-144, 34), new Vector2(0, 0));
        hud.healthFillDelayed = Filled(hp.transform, "BarDelayed", new Color(1f, 0.95f, 0.9f, 0.85f), new Vector2(124, 26), new Vector2(-148, 30));
        hud.healthFill = Filled(hp.transform, "BarFill", new Color(0.45f, 1f, 0.35f), new Vector2(124, 26), new Vector2(-148, 30));

        // Top-centre: floor + timer
        Image tc = MakeImage(c, "TopCenter", Tex("ui_round"), new Color(0.03f, 0.04f, 0.08f, 0.8f), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(560, 136), new Vector2(0.5f, 1));
        hud.floorText = MakeText(tc.transform, "Floor", "FLOOR 1", 24, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(540, 30));
        hud.timerText = MakeText(tc.transform, "Timer", "4:00", 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 32), new Vector2(300, 56));
        AddShadow(hud.timerText);

        // Top-right: score, takedowns, vials, keycard
        Image tr = MakeImage(c, "TopRight", Tex("ui_round"), new Color(0.03f, 0.04f, 0.08f, 0.8f), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30), new Vector2(560, 120), new Vector2(1, 1));
        MakeText(tr.transform, "ScoreLabel", "SCORE", 24, Muted, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -28), new Vector2(150, 34), true, new Vector2(0, 0.5f));
        hud.scoreText = MakeText(tr.transform, "Score", "00000", 52, Yellow, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -34), new Vector2(300, 56), true, new Vector2(1, 0.5f));
        AddShadow(hud.scoreText);
        MakeText(tr.transform, "TDLabel", "TAKEDOWNS", 22, Muted, TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 28), new Vector2(150, 34), true, new Vector2(0, 0.5f));
        hud.takedownText = MakeText(tr.transform, "Takedowns", "0/6", 30, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(0, 0), new Vector2(150, 28), new Vector2(110, 34), true, new Vector2(0, 0.5f));
        Image gem = MakeImage(tr.transform, "VialIcon", Plat("gem_green"), Color.white, new Vector2(0, 0), new Vector2(0, 0), new Vector2(270, 28), new Vector2(36, 36), new Vector2(0, 0.5f));
        gem.preserveAspect = true;
        hud.vialText = MakeText(tr.transform, "Vials", "x00", 30, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(0, 0), new Vector2(310, 28), new Vector2(90, 34), true, new Vector2(0, 0.5f));
        hud.keycardIcon = MakeImage(tr.transform, "Keycard", Plat("hud_key_yellow"), Color.white, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 28), new Vector2(46, 46), new Vector2(1, 0.5f));
        hud.keycardIcon.preserveAspect = true;

        // Message line
        Image msgBg = MakeImage(c, "Message", Tex("ui_round"), new Color(0.02f, 0.03f, 0.06f, 0.75f), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -190), new Vector2(1300, 64));
        hud.messageGroup = msgBg.gameObject.AddComponent<CanvasGroup>();
        hud.messageText = MakeText(msgBg.transform, "Text", "", 32, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-30, 0));

        // Boss bar
        Image boss = MakeImage(c, "BossPanel", Tex("ui_round"), new Color(0.03f, 0.03f, 0.06f, 0.85f), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1100, 96), new Vector2(0.5f, 0));
        hud.bossPanel = boss.gameObject;
        hud.bossName = MakeText(boss.transform, "Name", "ADAM SMASHER", 30, Danger, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -24), new Vector2(700, 36), true, new Vector2(0, 0.5f));
        MakeImage(boss.transform, "BarBack", Tex("ui_round"), new Color(0.15f, 0.04f, 0.06f), new Vector2(0, 0), new Vector2(1, 0), new Vector2(24, 18), new Vector2(-48, 30), new Vector2(0, 0));
        hud.bossFill = Filled(boss.transform, "BarFill", Danger, new Vector2(26, 20), new Vector2(-52, 26));

        MakeText(c, "Controls", "A/D move   SPACE jump   J scratch   K bite   ESC pause", 20, new Color(1, 1, 1, 0.35f), TextAnchor.LowerLeft,
            new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 20), new Vector2(900, 30), false, new Vector2(0, 0));

        // ---------- Menus (separate canvas on top) ----------
        Canvas menus = MakeCanvas("Menus", 10);
        Transform m = menus.transform;
        ScreenManager sm = menus.gameObject.AddComponent<ScreenManager>();
        gm.screens = sm;
        sm.dimmer = Dimmer(m);

        // Story / memory fragment
        Image story = Panel(m, "StoryPanel", Vector2.zero, new Vector2(1200, 680), new Color(0.3f, 1f, 0.35f));
        sm.storyLabel = MakeText(story.transform, "Label", "MEMORY FRAGMENT", 26, new Color(0.4f, 1f, 0.45f), TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -60), new Vector2(800, 36), true, new Vector2(0, 0.5f));
        sm.storyTitle = MakeText(story.transform, "Title", "FLOOR 1", 56, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(68, -112), new Vector2(1060, 70), true, new Vector2(0, 0.5f));
        sm.storyBody = MakeText(story.transform, "Body", "", 34, new Color(0.85f, 0.9f, 1f), TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -170), new Vector2(1060, 360), false, new Vector2(0, 1));
        sm.storyBody.lineSpacing = 1.1f;
        sm.storyContinue = MakeButton(story.transform, "Continue", "CONTINUE", new Vector2(1, 0), new Vector2(-230, 70), new Vector2(360, 74));
        sm.storyPanel = story.gameObject;

        // Pause
        Image pause = Panel(m, "PausePanel", Vector2.zero, new Vector2(620, 600));
        MakeText(pause.transform, "Title", "PAUSED", 64, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -75), new Vector2(500, 80));
        sm.resumeButton = MakeButton(pause.transform, "Resume", "RESUME", new Vector2(0.5f, 1), new Vector2(0, -190), new Vector2(420, 72));
        sm.pauseRestartButton = MakeButton(pause.transform, "Restart", "RESTART FLOOR", new Vector2(0.5f, 1), new Vector2(0, -280), new Vector2(420, 72));
        sm.pauseSettingsButton = MakeButton(pause.transform, "Settings", "SETTINGS", new Vector2(0.5f, 1), new Vector2(0, -370), new Vector2(420, 72));
        sm.pauseMenuButton = MakeButton(pause.transform, "Menu", "MAIN MENU", new Vector2(0.5f, 1), new Vector2(0, -460), new Vector2(420, 72));
        sm.pausePanel = pause.gameObject;

        // Boss intro band
        Image band = MakeImage(m, "BossIntro", Tex("white"), new Color(0.05f, 0f, 0.02f, 0.85f), new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 40), new Vector2(0, 260));
        MakeImage(band.transform, "LineTop", Tex("white"), Danger, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, new Vector2(0, 4), new Vector2(0.5f, 1));
        MakeImage(band.transform, "LineBottom", Tex("white"), Danger, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 4), new Vector2(0.5f, 0));
        MakeText(band.transform, "Warning", "WARNING", 30, Danger, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -38), new Vector2(600, 40));
        sm.bossIntroName = MakeText(band.transform, "Name", "ADAM SMASHER", 110, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -5), new Vector2(1800, 120));
        AddShadow(sm.bossIntroName, 0.9f, 5f);
        sm.bossIntroSubtitle = MakeText(band.transform, "Sub", "", 30, Muted, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 38), new Vector2(1200, 40));
        sm.bossIntroPanel = band.gameObject;

        // Level complete
        Image done = Panel(m, "LevelCompletePanel", Vector2.zero, new Vector2(900, 640), new Color(0.3f, 1f, 0.35f));
        sm.completeTitle = MakeText(done.transform, "Title", "FLOOR CLEARED", 62, new Color(0.45f, 1f, 0.45f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -75), new Vector2(820, 80));
        sm.completeStats = MakeText(done.transform, "Stats", "", 32, Muted, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(800, 330));
        sm.nextFloorButton = MakeButton(done.transform, "Next", "NEXT FLOOR", new Vector2(0.5f, 0), new Vector2(-200, 70), new Vector2(360, 74));
        sm.completeMenuButton = MakeButton(done.transform, "Menu", "MAIN MENU", new Vector2(0.5f, 0), new Vector2(200, 70), new Vector2(360, 74));
        sm.levelCompletePanel = done.gameObject;

        SettingsPanel(m, sm);
        AddFader(m);

        EditorSceneManager.SaveScene(scene, SceneDir + "/Gameplay.unity");
    }

    static Image Filled(Transform parent, string name, Color color, Vector2 pos, Vector2 sizeDelta)
    {
        Image img = MakeImage(parent, name, Tex("white"), color, new Vector2(0, 0), new Vector2(1, 0), pos, sizeDelta, new Vector2(0, 0));
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.fillOrigin = (int)Image.OriginHorizontal.Left;
        img.fillAmount = 1f;
        return img;
    }

    static Tilemap MakeTilemap(Transform grid, string name, int order, bool oneWay)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(grid, false);
        Tilemap tm = go.AddComponent<Tilemap>();
        tm.color = new Color(0.62f, 0.67f, 0.82f);
        TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
        tr.sortingOrder = order;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;
        TilemapCollider2D tc = go.AddComponent<TilemapCollider2D>();
        tc.compositeOperation = Collider2D.CompositeOperation.Merge;
        CompositeCollider2D cc = go.AddComponent<CompositeCollider2D>();
        cc.geometryType = CompositeCollider2D.GeometryType.Polygons;
        if (oneWay)
        {
            cc.usedByEffector = true;
            PlatformEffector2D pe = go.AddComponent<PlatformEffector2D>();
            pe.useOneWay = true;
            pe.surfaceArc = 170f;
        }
        return tm;
    }

    // =====================================================================
    // GAME OVER / VICTORY
    // =====================================================================

    static void BuildGameOverScene(SoundLibrary sounds)
    {
        LoadFonts();
        Scene scene = NewScene();
        MakeCamera(new Color(0.02f, 0.02f, 0.05f));
        MenuBackdrop(false);
        MakeEventSystem();
        MakeAudioManager(sounds);

        Canvas canvas = MakeCanvas("Canvas", 0);
        Transform c = canvas.transform;
        MakeImage(c, "Vignette", Tex("vignette"), Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        MakeImage(c, "Shade", Tex("white"), new Color(0, 0, 0, 0.45f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        ScreenManager sm = canvas.gameObject.AddComponent<ScreenManager>();

        Image p = Panel(c, "ResultPanel", new Vector2(0, 20), new Vector2(1100, 700), Danger);
        sm.resultTitle = MakeText(p.transform, "Title", "GAME OVER", 92, Danger, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -95), new Vector2(1040, 110));
        AddShadow(sm.resultTitle, 0.9f, 5f);
        sm.resultBody = MakeText(p.transform, "Body", "", 34, new Color(0.85f, 0.9f, 1f), TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -175), new Vector2(980, 150), false);
        sm.resultScore = MakeText(p.transform, "Score", "", 36, Yellow, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -330), new Vector2(980, 50));
        sm.retryCheckpointButton = MakeButton(p.transform, "RetryCheckpoint", "RETRY FROM CHECKPOINT", new Vector2(0.5f, 0), new Vector2(0, 250), new Vector2(560, 74));
        sm.restartFloorButton = MakeButton(p.transform, "RestartFloor", "RESTART FLOOR", new Vector2(0.5f, 0), new Vector2(-150, 150), new Vector2(280, 70), 30);
        sm.playAgainButton = MakeButton(p.transform, "PlayAgain", "NEW GAME", new Vector2(0.5f, 0), new Vector2(-150, 150), new Vector2(280, 70), 30);
        sm.resultMenuButton = MakeButton(p.transform, "Menu", "MAIN MENU", new Vector2(0.5f, 0), new Vector2(150, 150), new Vector2(280, 70), 30);
        sm.resultPanel = p.gameObject;

        MakeText(c, "Disclaimer", "Non-commercial Cyberpunk fan project. No official art, music or logos.", 20, new Color(0.5f, 0.55f, 0.65f),
            TextAnchor.LowerCenter, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(1600, 30), false);
        AddFader(c);

        EditorSceneManager.SaveScene(scene, SceneDir + "/GameOver.unity");
    }
}
