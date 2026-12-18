using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class Level4Builder
{
    private const string LaserPath = "Assets/Baloglan/Enemy/Ranged/CrystalLaser.prefab";
    private const string RangedSoundPath = "Assets/Baloglan/Enemy/Ranged/CrystalShoot.mp3";
    private const string DesktopCase = "Assets/OFFICE/computers/horizontal_desktop.fbx";
    private const string OpenCabinet = "Assets/OFFICE/file_cabinets/file_cabinet_largest_open.fbx";

    // =========================================================================
    // ZONE 4: THE MAINFRAME CATHEDRAL — Final Boss Showdown (Z = 148..230, Y = 8.4m)
    // =========================================================================

    private static void BuildZone4_MainframeCathedral(Transform arena, Transform gameplayRoot)
    {
        float zStart = 148f, floorEndZ = 202f, zEnd = 230f;
        float width = 42f, floorY = 8.4f, pitY = -4.0f, ceilY = 29.0f;
        float totalLen = zEnd - zStart;
        float totalMidZ = (zStart + zEnd) * 0.5f;
        float floorLen = floorEndZ - zStart;
        float floorMidZ = (zStart + floorEndZ) * 0.5f;

        // 1. Main Obsidian Arena Floor (Z = 148..202) + Crimson-Gold Center Runway + Reactor Pit (Z = 202..230)
        CreateBox(arena, "Z4_ArenaFloor", new Vector3(0f, floorY - 0.30f, floorMidZ), new Vector3(width + 1.2f, 0.6f, floorLen), matObsidianFloor, GroundLayer, true);
        CreateBox(arena, "Z4_CenterCarpet", new Vector3(0f, floorY + 0.01f, floorMidZ), new Vector3(7.6f, 0.02f, floorLen - 3f), matCrimsonCarpet, 0, false);
        CreateBox(arena, "Z4_CenterGoldL", new Vector3(-3.88f, floorY + 0.02f, floorMidZ), new Vector3(0.16f, 0.03f, floorLen - 3f), matGoldTrim, 0, false);
        CreateBox(arena, "Z4_CenterGoldR", new Vector3(3.88f, floorY + 0.02f, floorMidZ), new Vector3(0.16f, 0.03f, floorLen - 3f), matGoldTrim, 0, false);
        CreateBox(arena, "Z4_PitRimGold", new Vector3(0f, floorY + 0.04f, floorEndZ - 0.15f), new Vector3(width, 0.12f, 0.36f), matGoldTrim, 0, false);

        // Recessed Reactor Well behind floorEndZ where the 15m Mech Boss rises from the abyss
        CreateBox(arena, "Z4_ReactorPitFloor", new Vector3(0f, pitY - 0.30f, (floorEndZ + zEnd) * 0.5f), new Vector3(width + 1.2f, 0.6f, zEnd - floorEndZ + 1f), matCeiling, 0, true);
        CreateBox(arena, "Z4_ReactorPitFrontWall", new Vector3(0f, (floorY + pitY) * 0.5f, floorEndZ - 0.2f), new Vector3(width + 1.2f, floorY - pitY, 0.5f), matObsidianWall, 0, true);
        CreatePitKillZone(arena, "Z4_ReactorPitKillZone", new Vector3(0f, pitY + 2.0f, (floorEndZ + zEnd) * 0.5f), new Vector3(width, 3.0f, zEnd - floorEndZ));

        // 2. Soaring Cathedral Ceiling (Y = 29m) with Colossal Crimson Storm Skylight
        CreateBox(arena, "Z4_CeilingL", new Vector3(-14.0f, ceilY + 0.30f, totalMidZ), new Vector3(15.2f, 0.6f, totalLen + 1f), matCeiling, 0, true);
        CreateBox(arena, "Z4_CeilingR", new Vector3(14.0f, ceilY + 0.30f, totalMidZ), new Vector3(15.2f, 0.6f, totalLen + 1f), matCeiling, 0, true);
        CreateBox(arena, "Z4_CeilingFront", new Vector3(0f, ceilY + 0.30f, zStart + 4.5f), new Vector3(13.6f, 0.6f, 9.0f), matCeiling, 0, true);
        CreateBox(arena, "Z4_CeilingRear", new Vector3(0f, ceilY + 0.30f, zEnd - 4.5f), new Vector3(13.6f, 0.6f, 9.0f), matCeiling, 0, true);

        GameObject skyCathedral = CreateBox(arena, "Z4_CathedralSkylight", new Vector3(0f, ceilY + 1.6f, totalMidZ), new Vector3(13.2f, 0.1f, totalLen - 18f), matCrimsonSky, 0, false);
        skyCathedral.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        for (float bz = zStart + 12f; bz <= zEnd - 12f; bz += 9.5f)
            CreateBox(arena, $"Z4_SkyTruss_{bz:0}", new Vector3(0f, ceilY, bz), new Vector3(13.6f, 0.65f, 0.55f), matWindowFrame, 0, false);

        // 3. Sealing Front Wings (Zone 3 width 22m -> Cathedral width 42m) & Monumental Rear Crimson Wall
        float wallH = ceilY - floorY;
        CreateBox(arena, "Z4_FrontWingL", new Vector3(-16.0f, floorY + wallH * 0.5f, zStart), new Vector3(11.0f, wallH, 0.85f), matObsidianWall, 0, true);
        CreateBox(arena, "Z4_FrontWingR", new Vector3(16.0f, floorY + wallH * 0.5f, zStart), new Vector3(11.0f, wallH, 0.85f), matObsidianWall, 0, true);
        CreateBox(arena, "Z4_FrontUpperFill", new Vector3(0f, 23.5f, zStart), new Vector3(23.0f, 11.2f, 0.85f), matWarmCharcoal, 0, true);

        // Giant Crimson Storm Rear Window Wall directly behind the 15m Mech Boss (epic silhouette!)
        CreateBox(arena, "Z4_RearWallBase", new Vector3(0f, (floorY + pitY) * 0.5f, zEnd + 0.4f), new Vector3(width + 1.2f, floorY - pitY + 2f, 0.8f), matObsidianWall, 0, true);
        CreateBox(arena, "Z4_RearWallSideL", new Vector3(-16.5f, floorY + wallH * 0.5f, zEnd + 0.4f), new Vector3(10.0f, wallH, 0.8f), matObsidianWall, 0, true);
        CreateBox(arena, "Z4_RearWallSideR", new Vector3(16.5f, floorY + wallH * 0.5f, zEnd + 0.4f), new Vector3(10.0f, wallH, 0.8f), matObsidianWall, 0, true);
        CreateBox(arena, "Z4_RearHeader", new Vector3(0f, ceilY - 1.5f, zEnd + 0.4f), new Vector3(24.0f, 3.0f, 0.8f), matObsidianWall, 0, true);
        GameObject rearSky = CreateBox(arena, "Z4_RearStormBackdrop", new Vector3(0f, floorY + wallH * 0.48f, zEnd + 2.2f), new Vector3(24.0f, wallH, 0.1f), matCrimsonSky, 0, false);
        rearSky.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        for (float mx = -8f; mx <= 8f; mx += 4f)
            CreateBox(arena, $"Z4_RearMullion_{mx:0}", new Vector3(mx, floorY + wallH * 0.48f, zEnd + 0.2f), new Vector3(0.28f, wallH, 0.28f), matWindowFrame, 0, false);

        // Tall Floor-to-Ceiling Crimson Storm Side Windows (Left & Right walls at X = ±21)
        BuildWindowedSideWall(arena, "Z4_LeftWindows", zStart, zEnd, -width * 0.5f, floorY, ceilY, 6, isLeft: true, sillOffset: 2.2f);
        BuildWindowedSideWall(arena, "Z4_RightWindows", zStart, zEnd, width * 0.5f, floorY, ceilY, 6, isLeft: false, sillOffset: 2.2f);

        // 4. Outer Cathedral Gold-Trimmed Structural Columns (clear of balconies & blast pads!)
        for (float cz = 158f; cz <= 198f; cz += 13.0f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                CreateBox(arena, $"Z4_Col_{s}_{cz:0}", new Vector3(s * 20.1f, floorY + wallH * 0.5f, cz), new Vector3(1.1f, wallH, 1.1f), matSteelDark, 0, true);
                CreateBox(arena, $"Z4_ColGold_{s}_{cz:0}", new Vector3(s * 19.5f, floorY + wallH * 0.5f, cz), new Vector3(0.14f, wallH - 2f, 0.22f), matGoldTrim, 0, false);
            }
        }

        // 5. Blast-Jump Side Balconies (Y = 12.6m) + Lower-Fascia Wall-Run Flanks (Layer 6: Wall)!
        float balcY = floorY + 4.2f; // 12.6m
        BuildCathedralBalcony(arena, "Z4_Balcony_Left", -18.5f, balcY, floorY, 158f, 194f, 4.2f, isLeft: true);
        BuildCathedralBalcony(arena, "Z4_Balcony_Right", 18.5f, balcY, floorY, 158f, 194f, 4.2f, isLeft: false);

        // Wall-Run Flank Panels right along the balcony fascia (X = ±16.1, Z = 161..191, Y = 9.0..12.4)
        // Players can wall-run around the giant mech OR blast-jump up onto the Y = 12.6m balconies!
        BuildWallRunPanel(arena, "Z4_ArenaWallRun_Left", -16.1f, isLeftWall: true, outerAnchorX: -16.5f, zStart: 161f, zEnd: 191f, yBottom: floorY + 0.55f, yTop: balcY - 0.20f);
        BuildWallRunPanel(arena, "Z4_ArenaWallRun_Right", 16.1f, isLeftWall: false, outerAnchorX: 16.5f, zStart: 161f, zEnd: 191f, yBottom: floorY + 0.55f, yTop: balcY - 0.20f);

        // Glowing Amber Blast-Jump Pads completely clear of columns & cover
        float[] padZs = { 163.0f, 185.0f };
        for (int i = 0; i < padZs.Length; i++)
        {
            CreateBox(arena, $"Z4_BlastPad_L{i}", new Vector3(-13.4f, floorY + 0.04f, padZs[i]), new Vector3(2.8f, 0.08f, 2.8f), matBlastPad, GroundLayer, true);
            CreateBox(arena, $"Z4_BlastPad_R{i}", new Vector3(13.4f, floorY + 0.04f, padZs[i]), new Vector3(2.8f, 0.08f, 2.8f), matBlastPad, GroundLayer, true);
        }

        // Tactical Obsidian-Gold Cover Islands flanking the center slam zone + balcony Time Orbs
        Vector3[] coverPos =
        {
            new Vector3(-7.6f, floorY, 166.0f),
            new Vector3(7.6f, floorY, 166.0f),
            new Vector3(-8.2f, floorY, 182.0f),
            new Vector3(8.2f, floorY, 182.0f)
        };
        for (int i = 0; i < coverPos.Length; i++)
        {
            CreateBox(arena, $"Z4_CoverIsland_{i}", coverPos[i] + Vector3.up * 0.72f, new Vector3(3.4f, 1.44f, 1.0f), matObsidianWall, 0, true);
            CreateBox(arena, $"Z4_CoverTrim_{i}", coverPos[i] + Vector3.up * 1.46f, new Vector3(3.46f, 0.08f, 1.06f), matGoldTrim, 0, false);
        }
        PlaceTimeOrb(arena, "Z4_Orb_BalcL", new Vector3(-18.2f, balcY + 1.15f, 176.0f), 3.0f);
        PlaceTimeOrb(arena, "Z4_Orb_BalcR", new Vector3(18.2f, balcY + 1.15f, 176.0f), 3.0f);

        // Checkpoint 3 right inside the Cathedral entrance
        CreateCheckpoint(arena, "Checkpoint_3_MainframeCathedral", new Vector3(0f, floorY, 152.0f), 8f);

        // Cathedral grand warm-amber & crimson architectural illumination
        AddPointLight(arena, "Z4_Light_Entry", new Vector3(0f, ceilY - 4.0f, 160.0f), new Color(1.0f, 0.78f, 0.56f), 38f, 48f);
        AddPointLight(arena, "Z4_Light_Center", new Vector3(0f, ceilY - 3.0f, 182.0f), new Color(1.0f, 0.70f, 0.50f), 44f, 54f);
        AddPointLight(arena, "Z4_Light_MechKey", new Vector3(0f, floorY + 13.5f, 196.0f), new Color(1.0f, 0.58f, 0.42f), 46f, 44f);
        AddPointLight(arena, "Z4_PitReactorGlow", new Vector3(0f, pitY + 4.0f, 210.0f), new Color(1.0f, 0.22f, 0.10f), 40f, 38f);

        // 6. Grand Victory Extraction Portal (hidden until THE MAINFRAME sinks in defeat!)
        GameObject exit = BuildMainframeExit(arena, new Vector3(0f, floorY, 198.0f));

        // 7. THE MAINFRAME — 15m Articulated Office Furniture Mech Boss!
        BuildTheMainframeBoss(arena, floorY, zStart, floorEndZ, exit);
    }

    private static void BuildCathedralBalcony(
        Transform parent, string name, float centerX, float balcY, float floorY,
        float zStart, float zEnd, float width, bool isLeft)
    {
        Transform balc = new GameObject(name).transform;
        balc.SetParent(parent, false);

        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;
        float innerEdgeX = isLeft ? (centerX + width * 0.5f) : (centerX - width * 0.5f);

        CreateBox(balc, "Deck", new Vector3(centerX, balcY - 0.18f, midZ), new Vector3(width, 0.36f, length), matObsidianFloor, GroundLayer, true);
        CreateBox(balc, "GoldEdge", new Vector3(innerEdgeX, balcY + 0.03f, midZ), new Vector3(0.18f, 0.08f, length), matGoldTrim, 0, false);

        float colH = balcY - floorY - 0.18f;
        float colY = floorY + colH * 0.5f;
        for (float cz = zStart + 2.0f; cz <= zEnd - 2.0f; cz += 10.5f)
            CreateBox(balc, $"BalcSupport_{cz:0}", new Vector3(innerEdgeX + (isLeft ? -0.45f : 0.45f), colY, cz), new Vector3(0.55f, colH, 0.55f), matSteelDark, 0, true);
    }

    private static void BuildTheMainframeBoss(Transform arena, float floorY, float entryZ, float floorEndZ, GameObject exit)
    {
        var boss = new GameObject("Mainframe • Office Giant");
        boss.transform.SetParent(arena, false);
        boss.transform.SetPositionAndRotation(new Vector3(0f, floorY, floorEndZ + 5.8f), Quaternion.Euler(0f, 180f, 0f));
        boss.tag = "Enemy";

        Health health = boss.AddComponent<Health>();
        var healthConfig = new SerializedObject(health);
        healthConfig.FindProperty("maxHealth").floatValue = 1600f;
        healthConfig.ApplyModifiedPropertiesWithoutUndo();
        boss.AddComponent<HealthTimeReward>().secondsReward = 25f;

        var crystal = AssetDatabase.LoadAssetAtPath<GameObject>(RangedEnemyPath);
        if (crystal != null && crystal.TryGetComponent(out EnemyHitImpact crystalImpact))
        {
            var impact = new SerializedObject(boss.AddComponent<EnemyHitImpact>());
            SetMainframeRef(impact, "hitImpactVfx", new SerializedObject(crystalImpact).FindProperty("hitImpactVfx").objectReferenceValue);
            impact.ApplyModifiedPropertiesWithoutUndo();
        }

        // Boss Arena Entry Trigger spanning the cathedral entry
        var trigger = boss.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = boss.transform.InverseTransformPoint(new Vector3(0f, floorY + 3.0f, entryZ + 6.5f));
        trigger.size = new Vector3(38f, 7f, 8f);

        // Mech Visuals (handcrafted 15m Office Furniture Giant!)
        Transform torso = MainframeChild(boss.transform, "Upper body", Vector3.zero);
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Universal Render Pipeline/Lit");
        Material red = MakeMat("L4_MainframeSignal", unlit, new Color(1f, 0.19f, 0.08f), 0f, 0f, new Color(2.8f, 0.36f, 0.13f));
        Material cyan = MakeMat("L4_MainframeCapacitor", unlit, new Color(0.15f, 0.85f, 1f), 0f, 0f, new Color(0.36f, 2.4f, 3.6f));
        Material glass = MakeMat("L4_MainframeScreen", unlit, new Color(0.03f, 0.05f, 0.08f), 0f, 0f);

        MainframePart(torso, "Waist • executive desk", ConfDeskSq, new Vector3(0f, 0.1f, -0.2f),
            new Vector3(8.8f, 3.2f, 4.8f), Quaternion.Euler(-8f, 0f, 0f));
        MainframePart(torso, "Spine • shelving", BookcaseBack, new Vector3(0f, 5.2f, -0.8f),
            new Vector3(5.2f, 8.6f, 3.1f), Quaternion.identity);
        MainframePart(torso, "Chest • boardroom table", ConfDeskAlt, new Vector3(0f, 6.55f, 1.05f),
            new Vector3(8.2f, 3.8f, 3.6f), Quaternion.Euler(-68f, 0f, 0f));
        MainframePart(torso, "Open core cabinet", OpenCabinet, new Vector3(0f, 4.8f, 2.38f),
            new Vector3(2.5f, 3.3f, 1.7f), Quaternion.Euler(0f, 180f, 0f));
        MainframePanel(torso, "Chest capacitor", new Vector3(0f, 4.95f, 3.28f), new Vector3(0.75f, 1.35f, 0.22f), cyan);
        for (int side = -1; side <= 1; side += 2)
        {
            MainframePart(torso, "Filing cabinet ribs", FileCabLargest, new Vector3(side * 2.75f, 4.1f, 1.8f),
                new Vector3(2.2f, 5.2f, 2.8f), Quaternion.Euler(0f, 176f, side * 15f));
            MainframePart(torso, "Shoulder • computer tower", TowerFbx, new Vector3(side * 4.55f, 8.2f, -0.25f),
                new Vector3(2.65f, 3.7f, 3.0f), Quaternion.Euler(0f, side * 16f, side * 23f));
        }
        MainframePart(torso, "Neck • desktop case", DesktopCase, new Vector3(0f, 9.0f, 0f),
            new Vector3(2.95f, 2.1f, 2.8f), Quaternion.identity);

        // Giant Tracking CRT Monitor Head with glowing red raster eyes!
        Transform head = MainframeChild(torso, "CRT tracking pivot", new Vector3(0f, 11.9f, 0.55f));
        MainframePart(head, "Monitor head", MonitorFbx, Vector3.zero, new Vector3(6.4f, 5.0f, 4.3f), Quaternion.Euler(0f, 180f, 0f));
        MainframePanel(head, "CRT face inset", new Vector3(0f, 0.12f, 2.18f), new Vector3(4.82f, 3.0f, 0.18f), glass);
        MainframePanel(head, "Left raster eye", new Vector3(-1.18f, 0.50f, 2.30f), new Vector3(1.22f, 0.28f, 0.12f), red);
        MainframePanel(head, "Right raster eye", new Vector3(1.18f, 0.50f, 2.30f), new Vector3(1.22f, 0.28f, 0.12f), red);
        MainframePanel(head, "CRT status line", new Vector3(0f, -0.66f, 2.30f), new Vector3(1.55f, 0.16f, 0.12f), red);

        int enemyLayer = LayerMask.NameToLayer("Enemy");
        var bodyHit = MainframeChild(torso, "Cabinet Body Hitbox", new Vector3(0f, 4.8f, 1.15f)).gameObject.AddComponent<BoxCollider>();
        if (enemyLayer >= 0) bodyHit.gameObject.layer = enemyLayer;
        bodyHit.size = new Vector3(8.0f, 8.4f, 4.2f);

        // Named "Monitor Head Hitbox" so WeaponController awards crisp 1.5x boss headshots!
        var headHit = MainframeChild(head, "Monitor Head Hitbox", Vector3.zero).gameObject.AddComponent<BoxCollider>();
        if (enemyLayer >= 0) headHit.gameObject.layer = enemyLayer;
        headHit.size = new Vector3(6.4f, 5.0f, 4.6f);

        MinionSpawner spawner = BuildMainframeMinions(arena, floorY, entryZ);

        // Fist Slam Warning Ring + Light + Phase 2+ Expanding Shockwave!
        var slamLight = MainframeChild(arena, "Slam warning light", Vector3.zero).gameObject.AddComponent<Light>();
        slamLight.type = LightType.Point;
        slamLight.range = 12f;
        slamLight.shadows = LightShadows.None;

        LineRenderer ring = MainframeChild(arena, "Slam warning ring", Vector3.zero).gameObject.AddComponent<LineRenderer>();
        ring.loop = true;
        ring.useWorldSpace = true;
        ring.sharedMaterial = orbParticleMat;
        ring.enabled = false;

        GameObject swGo = new GameObject("Mainframe_SlamShockwave");
        swGo.transform.SetParent(arena, false);
        swGo.transform.position = new Vector3(0f, floorY + 0.05f, 180.0f);
        Light swLight = new GameObject("ShockwaveLight").AddComponent<Light>();
        swLight.transform.SetParent(swGo.transform, false);
        swLight.type = LightType.Point;
        swLight.range = 20f;
        swLight.shadows = LightShadows.None;
        BossShockwave slamShockwave = swGo.AddComponent<BossShockwave>();
        SerializedObject soSw = new SerializedObject(slamShockwave);
        soSw.FindProperty("pulseLight").objectReferenceValue = swLight;
        soSw.FindProperty("telegraphSeconds").floatValue = 0.12f; // Fist already telegraphed 1s — erupt on impact!
        soSw.FindProperty("shockwaveDamage").floatValue = 20f;
        soSw.FindProperty("shockwaveKnockback").floatValue = 14f;
        soSw.FindProperty("maxRadius").floatValue = 26f;
        soSw.ApplyModifiedPropertiesWithoutUndo();

        Transform slamCenter = MainframeChild(arena, "Slam floor center", new Vector3(0f, floorY, 179.0f));

        var audio = boss.AddComponent<AudioSource>();
        audio.spatialBlend = 0.85f;
        audio.volume = 0.78f;
        audio.playOnAwake = false;
        audio.minDistance = 8f;
        audio.maxDistance = 75f;

        var bossConfig = new SerializedObject(boss.AddComponent<OfficeGiantBoss>());
        SetMainframeRef(bossConfig, "player", scenePlayerHealth != null ? scenePlayerHealth.GetComponent<RigidbodyFpsController>() : null);
        SetMainframeRef(bossConfig, "torso", torso);
        SetMainframeRef(bossConfig, "head", head);
        SetMainframeArray(bossConfig, "hitboxes", bodyHit, headHit);
        SetMainframeRef(bossConfig, "minions", spawner);
        SetMainframeRef(bossConfig, "exit", exit);
        SetMainframeRef(bossConfig, "slamCenter", slamCenter);
        SetMainframeRef(bossConfig, "slamRing", ring);
        SetMainframeRef(bossConfig, "slamLight", slamLight);
        SetMainframeRef(bossConfig, "slamShockwave", slamShockwave);
        bossConfig.FindProperty("shockwaveMinPhase").intValue = 2;
        bossConfig.FindProperty("slamReach").vector2Value = new Vector2(12.5f, 13.0f);
        SetMainframeRef(bossConfig, "audioSource", audio);
        var laserGo = AssetDatabase.LoadAssetAtPath<GameObject>(LaserPath);
        if (laserGo != null) SetMainframeRef(bossConfig, "laserPrefab", laserGo.GetComponent<EnemyLaserProjectile>());
        SetMainframeRef(bossConfig, "laserSound", AssetDatabase.LoadAssetAtPath<AudioClip>(RangedSoundPath));
        BuildMainframeArm(torso, -1, bossConfig.FindProperty("left"), red, cyan);
        BuildMainframeArm(torso, 1, bossConfig.FindProperty("right"), red, cyan);
        bossConfig.ApplyModifiedPropertiesWithoutUndo();

        bodyHit.enabled = headHit.enabled = slamLight.enabled = false;
        exit.SetActive(false);
    }

    private static GameObject BuildMainframeExit(Transform arena, Vector3 floor)
    {
        Transform exit = MainframeChild(arena, "Level4_ExitPortal", floor);
        GameObject exitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExitPortalPath);
        if (exitPrefab != null)
        {
            GameObject pVis = (GameObject)PrefabUtility.InstantiatePrefab(exitPrefab);
            pVis.name = "MainframeExtraction_Visual";
            pVis.transform.SetParent(exit, false);
            pVis.transform.localPosition = Vector3.zero;
            pVis.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            pVis.transform.localScale = Vector3.one * 1.3f;
            foreach (Collider col in pVis.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);
        }

        AddPointLight(exit, "VictoryPortalGlow", new Vector3(0f, 2.8f, -1.2f), new Color(1.0f, 0.80f, 0.28f), 28f, 20f);

        var box = exit.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 2.0f, 0f);
        box.size = new Vector3(4.0f, 4.2f, 2.8f);
        box.isTrigger = true;

        var config = new SerializedObject(exit.gameObject.AddComponent<PortalTrigger>());
        config.FindProperty("targetScene").stringValue = "MainMenu";
        config.FindProperty("loadingSceneName").stringValue = "Loading";
        config.FindProperty("playerTag").stringValue = "Player";
        config.ApplyModifiedPropertiesWithoutUndo();
        return exit.gameObject;
    }

    private static MinionSpawner BuildMainframeMinions(Transform arena, float floorY, float entryZ)
    {
        Transform staging = MainframeChild(arena, "Mainframe_ReinforcementBays", Vector3.zero);
        var points = new Transform[6];
        var warnings = new GameObject[6];
        for (int i = 0; i < points.Length; i++)
        {
            int side = i % 2 == 0 ? -1 : 1;
            float z = entryZ + 17.0f + (i / 2) * 12.0f;
            points[i] = MainframeChild(staging, $"ReinforcementSpawn_{i + 1}", new Vector3(side * 10.6f, floorY + 0.05f, z));
            warnings[i] = MainframeChild(points[i], "SpawnWarning", Vector3.zero).gameObject;
            var outline = warnings[i].AddComponent<LineRenderer>();
            outline.useWorldSpace = false;
            outline.sharedMaterial = orbParticleMat;
            outline.loop = true;
            outline.startColor = outline.endColor = new Color(1.0f, 0.56f, 0.16f);
            outline.widthMultiplier = 0.12f;
            outline.positionCount = 24;
            for (int j = 0; j < outline.positionCount; j++)
            {
                float angle = j * 2f * Mathf.PI / outline.positionCount;
                outline.SetPosition(j, new Vector3(Mathf.Cos(angle) * 1.1f, 0.14f, Mathf.Sin(angle) * 1.1f));
            }
            warnings[i].SetActive(false);
        }

        var spawner = staging.gameObject.AddComponent<MinionSpawner>();
        var config = new SerializedObject(spawner);
        SetMainframeRef(config, "minionPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(RangedEnemyPath));
        SetMainframeArray(config, "spawnPoints", points);
        SetMainframeArray(config, "telegraphMarkers", warnings);
        config.FindProperty("aliveCap").intValue = 6;
        config.FindProperty("poolSize").intValue = 6;
        config.FindProperty("minionHealth").floatValue = 55f;
        config.FindProperty("minionSecondsReward").floatValue = 2.5f;
        config.FindProperty("minPlayerDistance").floatValue = 9f;
        config.FindProperty("minSpawnInterval").floatValue = 4.4f;
        config.FindProperty("maxSpawnInterval").floatValue = 5.6f;
        config.FindProperty("telegraphSeconds").floatValue = 0.75f;
        config.ApplyModifiedPropertiesWithoutUndo();
        return spawner;
    }

    private static void BuildMainframeArm(Transform torso, int side, SerializedProperty slot, Material red, Material cyan)
    {
        string prefix = side < 0 ? "Left " : "Right ";
        Transform shoulder = MainframeChild(torso, prefix + "shoulder", new Vector3(side * 4.85f, 8.0f, 0.25f));
        Transform rest = MainframeChild(torso, prefix + "rest pose", new Vector3(side * 7.5f, 3.6f, 5.8f));
        Transform upper = MainframeChild(torso, prefix + "upper arm", Vector3.zero);
        Transform lower = MainframeChild(torso, prefix + "forearm", Vector3.zero);
        Transform fist = MainframeChild(torso, prefix + "fist", new Vector3(side * 7.5f, 3.6f, 5.8f));

        MainframePart(upper, "Upper arm • file cabinet", FileCabLargest, Vector3.zero,
            new Vector3(2.25f, 2.3f, 1.0f), Quaternion.Euler(0f, 180f, 0f));
        MainframePart(lower, "Forearm • shelving", BookcaseSmall, Vector3.zero,
            new Vector3(2.6f, 2.3f, 1.08f), Quaternion.Euler(0f, 180f, 0f));
        MainframePart(fist, "Fist • desktop case", DesktopCase, Vector3.zero, new Vector3(3.2f, 1.75f, 2.8f), Quaternion.identity);
        MainframePart(fist, "Knuckles • keyboard", KeyboardFbx, new Vector3(0f, 0.60f, 1.05f), new Vector3(2.7f, 0.26f, 0.78f), Quaternion.Euler(14f, 0f, 0f));
        MainframePanel(fist, "Gauntlet light", new Vector3(0f, -0.04f, 1.44f), new Vector3(0.96f, 0.32f, 0.14f), side < 0 ? red : cyan);

        Transform muzzle = MainframeChild(fist, "Laser muzzle", new Vector3(0f, 0f, 1.52f));
        Transform lamp = MainframeChild(fist, "Gauntlet charge light", new Vector3(0f, 0.65f, 1.68f));
        var charge = lamp.gameObject.AddComponent<Light>();
        charge.type = LightType.Point;
        charge.range = 10f;
        charge.shadows = LightShadows.None;
        charge.enabled = false;

        Vector3 elbow = Vector3.Lerp(shoulder.position, rest.position, 0.52f) + torso.right * side * 1.25f + Vector3.up * 0.65f;
        PositionMainframeLink(upper, shoulder.position, elbow);
        PositionMainframeLink(lower, elbow, rest.position);

        slot.FindPropertyRelative("shoulder").objectReferenceValue = shoulder;
        slot.FindPropertyRelative("upper").objectReferenceValue = upper;
        slot.FindPropertyRelative("lower").objectReferenceValue = lower;
        slot.FindPropertyRelative("fist").objectReferenceValue = fist;
        slot.FindPropertyRelative("rest").objectReferenceValue = rest;
        slot.FindPropertyRelative("muzzle").objectReferenceValue = muzzle;
        slot.FindPropertyRelative("chargeLight").objectReferenceValue = charge;
    }

    private static void PositionMainframeLink(Transform link, Vector3 from, Vector3 to)
    {
        Vector3 span = to - from;
        link.SetPositionAndRotation((from + to) * 0.5f, Quaternion.LookRotation(span));
        link.localScale = new Vector3(1f, 1f, span.magnitude);
    }

    private static void MainframePart(Transform parent, string name, string assetPath, Vector3 center, Vector3 size, Quaternion rotation)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (asset == null) return;

        GameObject holder = new GameObject(name);
        holder.transform.SetParent(parent, false);
        holder.transform.SetPositionAndRotation(parent.TransformPoint(center), parent.rotation);

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.transform.SetParent(holder.transform, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = asset.transform.localRotation;
        go.transform.localScale = asset.transform.localScale;

        Vector3 dims = MainframeBounds(holder).size;
        holder.transform.localScale = new Vector3(
            size.x / Mathf.Max(dims.x, 0.001f),
            size.y / Mathf.Max(dims.y, 0.001f),
            size.z / Mathf.Max(dims.z, 0.001f));
        holder.transform.position += parent.TransformPoint(center) - MainframeBounds(holder).center;

        Vector3 pivotOffset = holder.transform.localPosition - center;
        holder.transform.localRotation = rotation;
        holder.transform.localPosition = center + rotation * pivotOffset;
    }

    private static Bounds MainframeBounds(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(model.transform.position, Vector3.one);
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void MainframePanel(Transform parent, string name, Vector3 center, Vector3 size, Material material)
    {
        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = name;
        panel.transform.SetParent(parent, false);
        panel.transform.localPosition = center;
        panel.transform.localScale = size;
        panel.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(panel.GetComponent<Collider>());
    }

    private static Transform MainframeChild(Transform parent, string name, Vector3 position)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.localPosition = position;
        return child;
    }

    private static void SetMainframeRef(SerializedObject settings, string name, Object reference) =>
        settings.FindProperty(name).objectReferenceValue = reference;

    private static void SetMainframeArray(SerializedObject settings, string name, params Object[] values)
    {
        SerializedProperty array = settings.FindProperty(name);
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
