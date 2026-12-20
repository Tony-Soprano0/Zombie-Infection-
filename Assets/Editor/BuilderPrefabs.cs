using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Builder part 2: hero Animator Controller, tiles, LevelArt and every prefab.</summary>
public static partial class ZombieInfectionBuilder
{
    // =====================================================================
    // Hero Animator: Idle / Run / Jump / Fall / Scratch / Bite / Hurt
    // =====================================================================

    static AnimationClip Clip(string name, Sprite[] frames, float fps, bool loop)
    {
        var clip = new AnimationClip { frameRate = 60 };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new List<ObjectReferenceKeyframe>();
        for (int i = 0; i < frames.Length; i++) keys.Add(new ObjectReferenceKeyframe { time = i / fps, value = frames[i] });
        keys.Add(new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] });   // gives single frames a length
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
        AnimationClipSettings s = AnimationUtility.GetAnimationClipSettings(clip);
        s.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, s);
        return CreateOrReplace(clip, AnimDir + "/Hero_" + name + ".anim");
    }

    static RuntimeAnimatorController CreateHeroAnimator()
    {
        const string Z = "Zombie";
        AnimationClip idle = Clip("Idle", Poses(Z, "idle", "idle", "idle", "wide"), 3f, true);
        AnimationClip run = Clip("Run", Poses(Z, "walk0", "walk1", "walk2", "walk3", "walk4", "walk5", "walk6", "walk7"), 16f, true);
        AnimationClip jump = Clip("Jump", Poses(Z, "jump"), 10f, true);
        AnimationClip fall = Clip("Fall", Poses(Z, "fall"), 10f, true);
        AnimationClip scratch = Clip("Scratch", Poses(Z, "attack0", "attack1", "attack2"), 18f, false);
        AnimationClip bite = Clip("Bite", Poses(Z, "shove", "attackKick", "attackKick"), 10f, false);
        AnimationClip hurt = Clip("Hurt", Poses(Z, "hurt", "hurt"), 8f, false);

        string path = AnimDir + "/Hero.controller";
        if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
        AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter("VelocityY", AnimatorControllerParameterType.Float);
        ac.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Scratch", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Bite", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = ac.layers[0].stateMachine;
        AnimatorState sIdle = sm.AddState("Idle", new Vector3(300, 0));
        AnimatorState sRun = sm.AddState("Run", new Vector3(300, 100));
        AnimatorState sJump = sm.AddState("Jump", new Vector3(550, 0));
        AnimatorState sFall = sm.AddState("Fall", new Vector3(550, 100));
        AnimatorState sScratch = sm.AddState("Scratch", new Vector3(50, 200));
        AnimatorState sBite = sm.AddState("Bite", new Vector3(300, 200));
        AnimatorState sHurt = sm.AddState("Hurt", new Vector3(550, 200));
        sIdle.motion = idle; sRun.motion = run; sJump.motion = jump; sFall.motion = fall;
        sScratch.motion = scratch; sBite.motion = bite; sHurt.motion = hurt;
        sm.defaultState = sIdle;

        // Movement transitions: Has Exit Time OFF, duration 0 (instant response).
        Move(sIdle, sRun, AnimatorConditionMode.Greater, "Speed", 0.5f);
        Move(sRun, sIdle, AnimatorConditionMode.Less, "Speed", 0.5f);
        foreach (AnimatorState air in new[] { sJump, sFall })
        {
            AnimatorStateTransition t = air.AddTransition(sIdle);
            t.hasExitTime = false; t.duration = 0f;
            t.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
        }

        // Any State: actions first (Can Transition To Self OFF so they don't restart every frame).
        AnyTrigger(sm, sHurt, "Hurt");
        AnyTrigger(sm, sBite, "Bite");
        AnyTrigger(sm, sScratch, "Scratch");
        AnimatorStateTransition toJump = sm.AddAnyStateTransition(sJump);
        toJump.hasExitTime = false; toJump.duration = 0f; toJump.canTransitionToSelf = false;
        toJump.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
        toJump.AddCondition(AnimatorConditionMode.Greater, 0.1f, "VelocityY");
        AnimatorStateTransition toFall = sm.AddAnyStateTransition(sFall);
        toFall.hasExitTime = false; toFall.duration = 0f; toFall.canTransitionToSelf = false;
        toFall.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
        toFall.AddCondition(AnimatorConditionMode.Less, -0.5f, "VelocityY");

        // Actions return to Idle when finished (these use exit time on purpose).
        foreach (AnimatorState a in new[] { sScratch, sBite, sHurt })
        {
            AnimatorStateTransition back = a.AddTransition(sIdle);
            back.hasExitTime = true; back.exitTime = 1f; back.duration = 0f;
        }
        AssetDatabase.SaveAssets();
        return ac;
    }

    static void Move(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, string param, float value)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = false;
        t.duration = 0f;
        t.AddCondition(mode, value, param);
    }

    static void AnyTrigger(AnimatorStateMachine sm, AnimatorState to, string trigger)
    {
        AnimatorStateTransition t = sm.AddAnyStateTransition(to);
        t.hasExitTime = false; t.duration = 0f; t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0, trigger);
    }

    // =====================================================================
    // Tiles + LevelArt
    // =====================================================================

    static Tile MakeTile(string spriteName, Sprite sprite = null)
    {
        Tile t = ScriptableObject.CreateInstance<Tile>();
        t.sprite = sprite != null ? sprite : Plat(spriteName);
        t.colliderType = Tile.ColliderType.Grid;      // clean 1x1 boxes, merged by the CompositeCollider2D
        if (t.sprite == null) Debug.LogWarning("[Builder] Missing tile sprite " + spriteName);
        return CreateOrReplace(t, TileDir + "/" + spriteName + ".asset");
    }

    static LevelArt CreateTilesAndArt()
    {
        LevelArt art = ScriptableObject.CreateInstance<LevelArt>();
        const string S = "terrain_stone_block";
        art.single = MakeTile(S);
        art.top = MakeTile(S + "_top");
        art.topLeft = MakeTile(S + "_top_left");
        art.topRight = MakeTile(S + "_top_right");
        art.center = MakeTile(S + "_center");
        art.left = MakeTile(S + "_left");
        art.right = MakeTile(S + "_right");
        art.bottom = MakeTile(S + "_bottom");
        art.bottomLeft = MakeTile(S + "_bottom_left");
        art.bottomRight = MakeTile(S + "_bottom_right");
        art.columnTop = MakeTile("terrain_stone_vertical_top");
        art.columnMiddle = MakeTile("terrain_stone_vertical_middle");
        art.columnBottom = MakeTile("terrain_stone_vertical_bottom");
        art.platformLeft = MakeTile("terrain_stone_cloud_left");
        art.platformMiddle = MakeTile("terrain_stone_cloud_middle");
        art.platformRight = MakeTile("terrain_stone_cloud_right");

        art.floorProps = new[] { 31, 32, 45, 46, 73, 74, 75, 81, 82, 83, 85, 99 }.Select(Ind).Where(s => s != null).ToArray();
        art.ceilingProps = new[] { 39, 40, 41, 42 }.Select(Ind).Where(s => s != null).ToArray();
        art.wallProps = new[] { 70, 84, 98, 112, 59, 60, 31, 45 }.Select(Ind).Where(s => s != null).ToArray();
        art.bossDoorClosed = Tex("bossdoor_closed");
        art.bossDoorOpen = Tex("bossdoor_open");
        return CreateOrReplace(art, DataDir + "/LevelArt.asset");
    }

    // =====================================================================
    // Prefabs
    // =====================================================================

    static GameObject NewGO(string name, Transform parent = null, Vector3 localPos = default)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go;
    }

    static SpriteRenderer AddSprite(GameObject go, Sprite sprite, int order, Color? color = null)
    {
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        sr.color = color ?? Color.white;
        return sr;
    }

    static SpriteRenderer ChildSprite(Transform parent, string name, Sprite sprite, Vector3 pos, float scale, int order, Color? color = null)
    {
        GameObject go = NewGO(name, parent, pos);
        go.transform.localScale = Vector3.one * scale;
        return AddSprite(go, sprite, order, color);
    }

    static GameObject Save(GameObject go, string name)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/" + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static PhysicsMaterial2D NoFriction()
    {
        string path = DataDir + "/NoFriction.physicsMaterial2D";
        var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (m == null) { m = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f }; AssetDatabase.CreateAsset(m, path); }
        return m;
    }

    static LineRenderer AddAimLine(Transform parent)
    {
        GameObject go = NewGO("AimLine", parent);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = 2;
        lr.startWidth = lr.endWidth = 0.03f;
        var mat = new Material(Shader.Find("Sprites/Default"));
        AssetDatabase.CreateAsset(mat, DataDir + "/AimLine_" + parent.name + ".mat");
        lr.sharedMaterial = mat;
        lr.sortingOrder = 30;
        lr.numCapVertices = 2;
        lr.enabled = false;
        return lr;
    }

    static void CreatePrefabs(LevelArt art, PlayerTuning tuning, RuntimeAnimatorController heroAnim)
    {
        foreach (string f in AssetDatabase.FindAssets("AimLine_", new[] { DataDir }).Select(AssetDatabase.GUIDToAssetPath)) AssetDatabase.DeleteAsset(f);
        PhysicsMaterial2D slip = NoFriction();
        Sprite glow = Tex("glow"), white = Tex("white"), spark = Tex("spark");

        // ---------- Projectile ----------
        GameObject proj = NewGO("Projectile");
        proj.layer = 10;
        SpriteRenderer pr = AddSprite(proj, spark, 25, new Color(1f, 0.85f, 0.4f));
        proj.transform.localScale = new Vector3(0.5f, 0.22f, 1f);
        ChildSprite(proj.transform, "Glow", glow, Vector3.zero, 0.8f, 24, new Color(1f, 0.5f, 0.2f, 0.6f));
        proj.AddComponent<Projectile>();
        Projectile projectile = Save(proj, "Projectile").GetComponent<Projectile>();

        // ---------- Shockwave ----------
        GameObject sw = NewGO("Shockwave");
        SpriteRenderer swr = ChildSprite(sw.transform, "Wave", glow, new Vector3(0, 0.35f, 0), 1f, 26, new Color(1f, 0.55f, 0.2f, 0.95f));
        swr.transform.localScale = new Vector3(1.2f, 0.75f, 1f);
        ChildSprite(sw.transform, "Core", spark, new Vector3(0, 0.25f, 0), 1f, 27, new Color(1f, 0.95f, 0.7f)).transform.localScale = new Vector3(0.7f, 0.5f, 1f);
        Shockwave shock = sw.AddComponent<Shockwave>();
        shock.sprite = swr;
        Shockwave shockPrefab = Save(sw, "Shockwave").GetComponent<Shockwave>();

        // ---------- Keycard ----------
        GameObject key = NewGO("Keycard");
        AddSprite(key, Plat("key_yellow"), 30);
        ChildSprite(key.transform, "Glow", glow, Vector3.zero, 1.2f, 29, new Color(1f, 0.9f, 0.3f, 0.5f));
        key.AddComponent<Keycard>();
        GameObject keyPrefab = Save(key, "Keycard");

        // ---------- Med-kit ----------
        GameObject med = NewGO("Medkit");
        AddSprite(med, Plat("heart"), 20);
        med.transform.localScale = Vector3.one * 0.55f;
        ChildSprite(med.transform, "Glow", glow, Vector3.zero, 2f, 19, new Color(1f, 0.3f, 0.35f, 0.45f));
        CircleCollider2D mc = med.AddComponent<CircleCollider2D>(); mc.isTrigger = true; mc.radius = 0.6f;
        med.AddComponent<Medkit>();
        art.medkit = Save(med, "Medkit");

        // ---------- Vial ----------
        GameObject vial = NewGO("Vial");
        ChildSprite(vial.transform, "Glow", glow, Vector3.zero, 0.9f, 14, new Color(0.3f, 1f, 0.45f, 0.45f));
        ChildSprite(vial.transform, "Gem", Plat("gem_green"), Vector3.zero, 0.55f, 15);
        CircleCollider2D vc = vial.AddComponent<CircleCollider2D>(); vc.isTrigger = true; vc.radius = 0.32f;
        vial.AddComponent<Vial>();
        art.vial = Save(vial, "Vial");

        // ---------- Supply crate ----------
        GameObject crate = NewGO("SupplyCrate");
        BoxCollider2D cc = crate.AddComponent<BoxCollider2D>(); cc.size = Vector2.one;
        SpriteRenderer cbody = ChildSprite(crate.transform, "Body", Plat("block_exclamation"), Vector3.zero, 1f, 3);
        SupplyCrate sc = crate.AddComponent<SupplyCrate>();
        sc.body = cbody;
        sc.fullSprite = Plat("block_exclamation");
        sc.usedSprite = Plat("block_empty");
        sc.medkitPrefab = art.medkit;
        art.crate = Save(crate, "SupplyCrate");

        // ---------- Checkpoint flag ----------
        GameObject cp = NewGO("Checkpoint");
        BoxCollider2D cpc = cp.AddComponent<BoxCollider2D>(); cpc.isTrigger = true; cpc.size = new Vector2(1f, 2.5f); cpc.offset = new Vector2(0, 1.25f);
        SpriteRenderer cpGlow = ChildSprite(cp.transform, "Glow", glow, new Vector3(0, 1f, 0), 3f, -1, new Color(0.3f, 1f, 0.45f, 0.35f));
        cpGlow.enabled = false;
        ChildSprite(cp.transform, "Pole", Plat("flag_off"), new Vector3(0, 0.5f, 0), 1f, 2);
        SpriteRenderer flag = cp.transform.Find("Pole").GetComponent<SpriteRenderer>();
        Checkpoint checkpoint = cp.AddComponent<Checkpoint>();
        checkpoint.flag = flag;
        checkpoint.offSprite = Plat("flag_off");
        checkpoint.onSpriteA = Plat("flag_green_a");
        checkpoint.onSpriteB = Plat("flag_green_b");
        checkpoint.glow = cpGlow;
        art.checkpoint = Save(cp, "Checkpoint");

        // ---------- Lift (goal) ----------
        GameObject lift = NewGO("Lift");
        BoxCollider2D lc = lift.AddComponent<BoxCollider2D>(); lc.isTrigger = true; lc.size = new Vector2(1.2f, 2f); lc.offset = new Vector2(0, 1f);
        SpriteRenderer lightR = ChildSprite(lift.transform, "Light", glow, new Vector3(0, 2.4f, 0), 1.6f, -2, new Color(1f, 0.3f, 0.3f, 0.4f));
        SpriteRenderer doorB = ChildSprite(lift.transform, "Door", Plat("door_closed"), new Vector3(0, 0.5f, 0), 1f, -1);
        SpriteRenderer doorT = ChildSprite(lift.transform, "DoorTop", Plat("door_closed_top"), new Vector3(0, 1.5f, 0), 1f, -1);
        ChildSprite(lift.transform, "Sign", Plat("sign_exit"), new Vector3(-1.2f, 0.5f, 0), 0.9f, -1);
        Lift liftC = lift.AddComponent<Lift>();
        liftC.door = doorB; liftC.doorTop = doorT; liftC.light = lightR;
        liftC.closedSprite = Plat("door_closed"); liftC.closedTopSprite = Plat("door_closed_top");
        liftC.openSprite = Plat("door_open"); liftC.openTopSprite = Plat("door_open_top");
        art.lift = Save(lift, "Lift");

        // ---------- Moving platform ----------
        GameObject mp = NewGO("MovingPlatform");
        Rigidbody2D mrb = mp.AddComponent<Rigidbody2D>(); mrb.bodyType = RigidbodyType2D.Kinematic; mrb.interpolation = RigidbodyInterpolation2D.Interpolate;
        mp.AddComponent<BoxCollider2D>();
        SpriteRenderer mpb = ChildSprite(mp.transform, "Body", Tex("platform_strip"), new Vector3(0, 0.25f, 0), 1f, 3);
        mpb.drawMode = SpriteDrawMode.Sliced;
        mpb.size = new Vector2(3f, 0.5f);
        ChildSprite(mp.transform, "Glow", glow, new Vector3(0, -0.1f, 0), 1f, 2, new Color(1f, 0.8f, 0.2f, 0.25f)).transform.localScale = new Vector3(3f, 0.6f, 1f);
        MovingPlatform mpc = mp.AddComponent<MovingPlatform>();
        mpc.body = mpb;
        art.movingPlatform = Save(mp, "MovingPlatform");

        // ---------- Sedative gas ----------
        GameObject gas = NewGO("SedativeGas");
        BoxCollider2D gc = gas.AddComponent<BoxCollider2D>(); gc.isTrigger = true; gc.size = new Vector2(2.4f, 2.2f);
        ChildSprite(gas.transform, "Vent", Ind(25) ?? white, new Vector3(0, -0.8f, 0), 0.7f, 1);
        var puffs = new List<SpriteRenderer>();
        for (int i = 0; i < 3; i++)
            puffs.Add(ChildSprite(gas.transform, "Puff" + i, glow, Vector3.zero, 2.4f, 20, new Color(0.45f, 1f, 0.4f, 0.3f)));
        SedativeGas sg = gas.AddComponent<SedativeGas>();
        sg.puffs = puffs.ToArray();
        art.sedativeGas = Save(gas, "SedativeGas");

        // ---------- Laser grid ----------
        GameObject lg = NewGO("LaserGrid");
        SpriteRenderer beam = ChildSprite(lg.transform, "Beam", white, new Vector3(0, 1.5f, 0), 1f, 18, new Color(1f, 0.15f, 0.25f));
        beam.drawMode = SpriteDrawMode.Sliced; beam.size = new Vector2(0.12f, 3f);
        SpriteRenderer lglow = ChildSprite(lg.transform, "Glow", glow, new Vector3(0, 1.5f, 0), 1f, 17, new Color(1f, 0.1f, 0.2f, 0.3f));
        SpriteRenderer emBottom = ChildSprite(lg.transform, "EmitterBottom", white, new Vector3(0, 0.06f, 0), 1f, 19, new Color(0.15f, 0.15f, 0.2f));
        emBottom.drawMode = SpriteDrawMode.Sliced; emBottom.size = new Vector2(0.5f, 0.15f);
        SpriteRenderer emTop = ChildSprite(lg.transform, "EmitterTop", white, new Vector3(0, 3f, 0), 1f, 19, new Color(0.15f, 0.15f, 0.2f));
        emTop.drawMode = SpriteDrawMode.Sliced; emTop.size = new Vector2(0.5f, 0.15f);
        BoxCollider2D lgc = lg.AddComponent<BoxCollider2D>(); lgc.isTrigger = true;
        LaserGrid lgr = lg.AddComponent<LaserGrid>();
        lgr.beam = beam; lgr.glow = lglow; lgr.topEmitter = emTop; lgr.zone = lgc;
        art.laserGrid = Save(lg, "LaserGrid");

        // ---------- Auto turret ----------
        GameObject tur = NewGO("AutoTurret");
        BoxCollider2D tc = tur.AddComponent<BoxCollider2D>(); tc.size = new Vector2(0.8f, 0.8f); tc.offset = new Vector2(0, 0.4f);
        SpriteRenderer tb = ChildSprite(tur.transform, "Base", Plat("block_strong_danger"), new Vector3(0, 0.4f, 0), 0.8f, 4);
        GameObject barrel = NewGO("Barrel", tur.transform, new Vector3(0, 0.85f, 0));
        SpriteRenderer barrelSprite = ChildSprite(barrel.transform, "Gun", white, new Vector3(0.3f, 0, 0), 1f, 5, new Color(0.2f, 0.22f, 0.28f));
        barrelSprite.drawMode = SpriteDrawMode.Sliced; barrelSprite.size = new Vector2(0.65f, 0.16f);
        SpriteRenderer tEye = ChildSprite(tur.transform, "Eye", glow, new Vector3(0, 0.85f, 0), 0.6f, 6, new Color(1f, 0.3f, 0.3f, 0.4f));
        AutoTurret at = tur.AddComponent<AutoTurret>();
        at.projectilePrefab = projectile; at.barrel = barrel.transform; at.body = tb; at.eye = tEye;
        art.turret = Save(tur, "AutoTurret");

        // ---------- Security door ----------
        GameObject sd = NewGO("SecurityDoor");
        BoxCollider2D sdc = sd.AddComponent<BoxCollider2D>();
        SpriteRenderer panel = ChildSprite(sd.transform, "Panel", Tex("door_panel"), new Vector3(0, 1.5f, 0), 1f, 2);
        panel.drawMode = SpriteDrawMode.Tiled; panel.size = new Vector2(1f, 3f);
        SpriteRenderer lockIcon = ChildSprite(sd.transform, "Lock", Plat("lock_yellow"), new Vector3(0, 1.2f, 0), 0.6f, 3);
        SecurityDoor door = sd.AddComponent<SecurityDoor>();
        door.panel = panel; door.lockIcon = lockIcon; door.col = sdc;
        art.securityDoor = Save(sd, "SecurityDoor");

        // ---------- Boss gate ----------
        GameObject bg = NewGO("BossGate");
        BoxCollider2D bgc = bg.AddComponent<BoxCollider2D>();
        SpriteRenderer bars = ChildSprite(bg.transform, "Bars", Tex("gate_bars"), new Vector3(0, 1f, 0), 1f, 12);
        bars.drawMode = SpriteDrawMode.Tiled; bars.size = new Vector2(1f, 2f);
        BossGate gate = bg.AddComponent<BossGate>();
        gate.bars = bars; gate.col = bgc;
        art.bossGate = Save(bg, "BossGate");

        // ---------- Hero (the Subject) ----------
        GameObject hero = NewGO("Subject");
        hero.layer = 8;
        hero.tag = "Player";
        Rigidbody2D hrb = hero.AddComponent<Rigidbody2D>();
        hrb.freezeRotation = true;
        hrb.sharedMaterial = slip;
        CapsuleCollider2D hc = hero.AddComponent<CapsuleCollider2D>();
        hc.size = new Vector2(0.6f, 1.1f); hc.offset = new Vector2(0, 0.55f); hc.direction = CapsuleDirection2D.Vertical;
        hc.sharedMaterial = slip;
        ChildSprite(hero.transform, "Shadow", glow, new Vector3(0, 0.02f, 0), 1f, 9, new Color(0, 0, 0, 0.45f)).transform.localScale = new Vector3(1f, 0.25f, 1f);
        ChildSprite(hero.transform, "Aura", glow, new Vector3(0, 0.65f, 0), 2.2f, 8, new Color(0.35f, 1f, 0.3f, 0.12f));
        SpriteRenderer hs = ChildSprite(hero.transform, "Sprite", Pose("Zombie", "idle"), Vector3.zero, 1f, 10);
        Animator ha = hs.gameObject.AddComponent<Animator>();
        ha.runtimeAnimatorController = heroAnim;
        ZombieController zc = hero.AddComponent<ZombieController>();
        zc.tuning = tuning; zc.spriteRenderer = hs; zc.animator = ha;
        ZombieAttack za = hero.AddComponent<ZombieAttack>();
        za.tuning = tuning; za.animator = ha;
        ZombieHealth zh = hero.AddComponent<ZombieHealth>();
        zh.tuning = tuning; zh.spriteRenderer = hs; zh.animator = ha;
        art.hero = Save(hero, "Subject");

        // ---------- Staff ----------
        // Each type: own colour + silhouette, all smaller than the Subject (except the bosses).
        art.scientist = Staff<Survivor>("Scientist", "FemalePerson", new Color(0.85f, 0.95f, 1f), 0.8f, 0.8f, new Vector2(0.5f, 0.95f), keyPrefab, slip, s =>
        {
            s.walkSpeed = 1.1f; s.fleeSpeed = 3.4f; s.scoreValue = 100; s.maxHealth = 25f;
        });
        art.labRunner = Staff<Survivor>("Lab Runner", "MalePerson", new Color(1f, 0.78f, 0.35f), 0.74f, 0.76f, new Vector2(0.45f, 0.9f), keyPrefab, slip, s =>
        {
            s.walkSpeed = 1.6f; s.fleeSpeed = 5.2f; s.scoreValue = 150; s.maxHealth = 20f;
        });
        art.guard = Staff<ArmedSurvivor>("Guard", "MaleAdventurer", new Color(0.55f, 0.75f, 1f), 0.86f, 0.86f, new Vector2(0.5f, 1f), keyPrefab, slip, s =>
        {
            s.walkSpeed = 1.3f; s.scoreValue = 200; s.maxHealth = 35f;
            s.weapon = ArmedSurvivor.Weapon.Pistol; s.fireCooldown = 1.7f; s.windup = 0.5f; s.damage = 12f;
            s.projectileSpeed = 8f; s.attackRange = 9f; s.preferredDistance = 6f; s.shotHeight = 0.42f;
            s.projectilePrefab = projectile;
        });
        art.heavy = Staff<ArmedSurvivor>("Heavy", "MaleAdventurer", new Color(0.55f, 0.6f, 0.4f), 1.05f, 0.92f, new Vector2(0.75f, 1.05f), keyPrefab, slip, s =>
        {
            s.walkSpeed = 0.9f; s.scoreValue = 300; s.maxHealth = 80f; s.contactDamage = 20f;
            s.weapon = ArmedSurvivor.Weapon.Shotgun; s.fireCooldown = 2.2f; s.windup = 0.7f; s.damage = 22f;
            s.projectileSpeed = 10f; s.attackRange = 4.5f; s.preferredDistance = 3f; s.shotHeight = 0.55f;
            s.projectilePrefab = projectile;
        });
        art.laserTrooper = Staff<ArmedSurvivor>("Laser Trooper", "Robot", new Color(0.8f, 0.5f, 1f), 0.86f, 0.86f, new Vector2(0.55f, 1.05f), keyPrefab, slip, s =>
        {
            s.walkSpeed = 1.1f; s.scoreValue = 300; s.maxHealth = 45f;
            s.weapon = ArmedSurvivor.Weapon.Laser; s.fireCooldown = 2.4f; s.windup = 1.1f; s.damage = 22f;
            s.attackRange = 11f; s.preferredDistance = 7f; s.shotHeight = 0.6f;
            s.projectilePrefab = projectile;
            s.aimLine = AddAimLine(s.transform);
        });
        art.smasher = Staff<AdamSmasher>("Adam Smasher", "Robot", new Color(0.95f, 0.45f, 0.4f), 2.75f, 2.75f, new Vector2(1.5f, 3.3f), keyPrefab, slip, s =>
        {
            s.walkSpeed = 1.6f; s.scoreValue = 3000; s.maxHealth = 450f;
            s.projectilePrefab = projectile; s.shockwavePrefab = shockPrefab;
            s.aimLine = AddAimLine(s.transform);
            s.stunStars = ChildSprite(s.transform, "StunStars", spark, new Vector3(0, 3.6f, 0), 0.6f, 30, new Color(1f, 0.95f, 0.3f));
            s.stunStars.transform.localScale = new Vector3(1.6f, 0.4f, 1f);
            s.GetComponent<SurvivorDetection>().viewRange = 40f;
            s.GetComponent<SurvivorDetection>().rearRange = 40f;
            s.GetComponent<SurvivorDetection>().verticalRange = 10f;
        });
        art.director = Staff<Director>("The Director", "MalePerson", new Color(1f, 0.82f, 0.45f), 0.95f, 0.95f, new Vector2(0.55f, 1.1f), keyPrefab, slip, s =>
        {
            s.walkSpeed = 1.5f; s.scoreValue = 5000; s.maxHealth = 260f;
            s.weapon = ArmedSurvivor.Weapon.Laser; s.damage = 12f; s.attackRange = 14f; s.shotHeight = 0.6f; s.projectileSpeed = 9f;
            s.projectilePrefab = projectile;
            s.aimLine = AddAimLine(s.transform);
            s.GetComponent<SurvivorDetection>().viewRange = 40f;
            s.GetComponent<SurvivorDetection>().rearRange = 40f;
            s.GetComponent<SurvivorDetection>().verticalRange = 10f;
        });
        // The Director calls normal guards.
        string dirPath = PrefabDir + "/The Director.prefab";
        GameObject dirRoot = PrefabUtility.LoadPrefabContents(dirPath);
        dirRoot.GetComponent<Director>().guardPrefab = art.guard;
        PrefabUtility.SaveAsPrefabAsset(dirRoot, dirPath);
        PrefabUtility.UnloadPrefabContents(dirRoot);

        EditorUtility.SetDirty(art);
    }

    static GameObject Staff<T>(string name, string character, Color tint, float scaleX, float scaleY, Vector2 collider,
        GameObject keyPrefab, PhysicsMaterial2D slip, System.Action<T> setup) where T : Survivor
    {
        GameObject go = NewGO(name);
        go.layer = 9;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.gravityScale = 3f;
        rb.sharedMaterial = slip;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.size = collider; bc.offset = new Vector2(0, collider.y / 2f);
        bc.sharedMaterial = slip;

        ChildSprite(go.transform, "Shadow", Tex("glow"), new Vector3(0, 0.02f, 0), 1f, 4, new Color(0, 0, 0, 0.4f)).transform.localScale = new Vector3(collider.x * 1.8f, 0.25f, 1f);
        SpriteRenderer body = ChildSprite(go.transform, "Sprite", Pose(character, "idle"), Vector3.zero, 1f, 6, tint);
        body.transform.localScale = new Vector3(scaleX, scaleY, 1f);

        SpriteAnimator anim = go.AddComponent<SpriteAnimator>();
        anim.target = body;
        anim.idle = Pose(character, "idle");
        anim.jump = Pose(character, "jump");
        anim.hurt = Pose(character, "hurt");
        anim.down = Pose(character, "fallDown") ?? Pose(character, "hurt");
        anim.duck = Pose(character, "duck");
        anim.aim = Pose(character, "hold") ?? Pose(character, "attack0");
        anim.walk = Poses(character, "walk0", "walk1", "walk2", "walk3", "walk4", "walk5", "walk6", "walk7");
        anim.run = Poses(character, "run0", "run1", "run2");
        anim.attack = Poses(character, "attack0", "attack1", "attack2");
        anim.cheer = Poses(character, "cheer0", "cheer1");

        go.AddComponent<SurvivorDetection>();
        T s = go.AddComponent<T>();
        s.displayName = name;
        s.body = body;
        s.anim = anim;
        s.keycardPrefab = keyPrefab;
        if (s is ArmedSurvivor armed)
        {
            GameObject muzzle = NewGO("Muzzle", go.transform, new Vector3(collider.x * 0.5f + 0.15f, 0.5f, 0));
            armed.muzzle = muzzle.transform;
        }
        setup(s);
        return Save(go, name);
    }
}
