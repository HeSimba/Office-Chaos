using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the redesigned closed-space Level 2 ("The Executive Wing"):
/// - Fully enclosed sunlit abandoned executive office (golden late-afternoon lighting, zero signs, zero void islands)
/// - Starts with M1911 + prominent Auto Shotgun pickup in Zone 1
/// - Zone 1: Executive Foyer (Z = -6..28)
/// - Zone 2: Two-Story Split-Level Mezzanine Hall (Z = 28..74) with ramp, Shotgun Blast-Jump pad, and Wall-Run bypass
/// - Zone 3: Shattered Glass Skybridge (Z = 74..122, Y = 4.2) with panoramic dual windows and Right->Left 2-Wall-Run gap
/// - Zone 4: Double-Height Executive Boardroom Boss Arena (Z = 122..168, Y = 4.2) with blast-jump catwalks,
///   3-phase OfficeBoss (pausing 10s kill timer via BossArenaController), and Level 3 Exit Portal.
/// Run via: Tools -> Level 2 -> Build Level 2 (Closed Executive Wing)
/// </summary>
public static class Level2Builder
{
    private const string ScenePath = "Assets/Scenes/Level2.unity";
    private const string Level1Path = "Assets/Scenes/Level1.unity";
    private const string MaterialFolder = "Assets/Materials/Level2";

    private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    private const string GameUIPrefabPath = "Assets/Prefabs/GameUI.prefab";
    private const string PistolDefPath = "Assets/Baloglan/Weapons/Pistol.asset";
    private const string ShotgunPickupPath = "Assets/Baloglan/Weapons/Pickups/TripleShotgunPickup.prefab";
    private const string RangedEnemyPath = "Assets/Baloglan/Enemy/Ranged/RangedCrystal.prefab";
    private const string TurretEnemyPath = "Assets/Baloglan/Enemy/Turret/CrystalTurret.prefab";
    private const string EnemyLaserPath = "Assets/Baloglan/Enemy/Ranged/CrystalLaser.prefab";
    private const string ExplodingDronePath = "Assets/Prefabs/ExplodingDrone.prefab";
    private const string BossPrefabPath = "Assets/Prefabs/OfficeBoss.prefab";
    private const string StartPortalPath = "Assets/Reversed Interactive/The Portal Collection/Prefabs/PortalOne.prefab";
    private const string ExitPortalPath = "Assets/Reversed Interactive/The Portal Collection/Prefabs/PortalTwo.prefab";
    private const string VolumeProfilePath = "Assets/Settings/DefaultVolumeProfile.asset";
    private const string TrashFbxPath = "Assets/Trash and Debris/Trash and Debris/TrashAndDebris.fbx";

    // Office FBX paths
    private const string Desk1W = "Assets/OFFICE/desks/desk1_weathered.fbx";
    private const string Desk2W = "Assets/OFFICE/desks/desk2_weathered.fbx";
    private const string ConfDesk = "Assets/OFFICE/desks/conference_desk.fbx";
    private const string ConfDeskSq = "Assets/OFFICE/desks/conference_desk_squared.fbx";
    private const string CabLarge = "Assets/OFFICE/file_cabinets/file_cabinet_large.fbx";
    private const string CabLargeOpen = "Assets/OFFICE/file_cabinets/file_cabinet_large_open.fbx";
    private const string CabLargest = "Assets/OFFICE/file_cabinets/file_cabinet_largest.fbx";
    private const string Bookcase = "Assets/OFFICE/book_things/book_case.fbx";
    private const string BookcaseBack = "Assets/OFFICE/book_things/book_case_with_back.fbx";
    private const string ChairBlack = "Assets/OFFICE/chairs/office_chair_black.fbx";
    private const string ChairFancy = "Assets/OFFICE/chairs/office_chair_fancy.fbx";
    private const string CouchRed = "Assets/OFFICE/couches/couch_red.fbx";
    private const string ArmchairGreen = "Assets/OFFICE/couches/armchair_green.fbx";
    private const string Monitor = "Assets/OFFICE/computers/computer_monitor.fbx";
    private const string Tower = "Assets/OFFICE/computers/computer_tower.fbx";
    private const string DividerWood = "Assets/OFFICE/dividers/divider_wood.fbx";
    private const string DividerWoodLow = "Assets/OFFICE/dividers/divider_wood_low.fbx";
    private const string CoffeeMachine = "Assets/OFFICE/extras/coffee_machine.fbx";
    private const string WaterCooler = "Assets/OFFICE/extras/water_cooler_bottle_attached.fbx";
    private const string PaperStackLarge = "Assets/OFFICE/stationary/paper_stack_large.fbx";

    private const int GroundLayer = 3;
    private const int WallLayer = 6;

    private static Material matExecFloor;
    private static Material matCarpetRunner;
    private static Material matMahogany;
    private static Material matSagePlaster;
    private static Material matCeiling;
    private static Material matCeilingLight;
    private static Material matWindowFrame;
    private static Material matGoldenSky;
    private static Material matRadiator;
    private static Material matSteelDark;
    private static Material matWallRunPanel;
    private static Material matWallRunStripe;
    private static Material matBlastPad;
    private static Material matTimeOrb;

    private static readonly Dictionary<string, Mesh> trashMeshes = new Dictionary<string, Mesh>();
    private static Material trashSharedMat;

    [MenuItem("Tools/Level 2/Build Level 2 (Closed Executive Wing)")]
    [MenuItem("Tools/Build Level 2")]
    public static void BuildLevel2()
    {
        EnsureFolder("Assets/Materials");
        EnsureFolder(MaterialFolder);
        EnsureFolder("Assets/Scenes");

        GameObject dronePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExplodingDronePath);
        if (dronePrefab == null)
            dronePrefab = Level1Builder.BuildExplodingDronePrefab();

        InitMaterials();
        CacheTrashMeshes();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 1. Golden late-afternoon sunlit interior lighting
        SetupLighting();

        // 2. Scene roots
        Transform gameplayRoot = new GameObject("Gameplay").transform;
        Transform z1Root = new GameObject("01_ExecutiveFoyer").transform;
        Transform z2Root = new GameObject("02_SplitLevelMezzanine").transform;
        Transform z3Root = new GameObject("03_GlassSkybridge").transform;
        Transform z4Root = new GameObject("04_BoardroomBossArena").transform;
        Transform enemiesRoot = new GameObject("Enemies").transform;

        // 3. Gameplay systems
        SetupGameplay(gameplayRoot);

        // 4. Build all 4 interconnected indoor zones (Z = -6..168)
        BuildZone1_ExecutiveFoyer(z1Root);
        BuildZone2_SplitLevelMezzanine(z2Root);
        BuildZone3_GlassSkybridge(z3Root);
        BuildZone4_BoardroomBossArena(z4Root);

        // 5. Place 12 regular enemies across Zones 1-3 (paced for 10s kill timer)
        PlaceRegularEnemies(enemiesRoot, dronePrefab);

        // 6. Bake NavMeshSurface across all walkable floors & ramps
        NavMeshSurface navSurface = new GameObject("Level2 NavMesh").AddComponent<NavMeshSurface>();
        navSurface.transform.SetParent(gameplayRoot, false);
        navSurface.collectObjects = CollectObjects.All;
        navSurface.layerMask = (1 << 0) | (1 << GroundLayer);
        navSurface.BuildNavMesh();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddLevel2ToBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("[Level2Builder] Redesigned closed-space Level 2 (Executive Wing) built, NavMesh baked, and saved!");
    }

    // =========================================================================
    // Materials & Golden Late-Afternoon Lighting
    // =========================================================================

    private static void InitMaterials()
    {
        matExecFloor = CreateOrUpdateLitMat($"{MaterialFolder}/L2_ExecFloor.mat", new Color(0.35f, 0.25f, 0.18f), 0.05f, 0.38f);
        matCarpetRunner = CreateOrUpdateLitMat($"{MaterialFolder}/L2_CarpetRunner.mat", new Color(0.42f, 0.19f, 0.18f), 0.0f, 0.14f);
        matMahogany = CreateOrUpdateLitMat($"{MaterialFolder}/L2_MahoganyPanel.mat", new Color(0.38f, 0.22f, 0.14f), 0.06f, 0.34f);
        matSagePlaster = CreateOrUpdateLitMat($"{MaterialFolder}/L2_SagePlaster.mat", new Color(0.68f, 0.70f, 0.63f), 0.0f, 0.12f);
        matCeiling = CreateOrUpdateLitMat($"{MaterialFolder}/L2_Ceiling.mat", new Color(0.75f, 0.73f, 0.69f), 0.0f, 0.08f);
        matCeilingLight = CreateOrUpdateLitMat($"{MaterialFolder}/L2_CeilingLight.mat", new Color(1.0f, 0.94f, 0.82f), 0.0f, 0.2f, new Color(1.75f, 1.48f, 1.12f));
        matWindowFrame = CreateOrUpdateLitMat($"{MaterialFolder}/L2_WindowFrame.mat", new Color(0.24f, 0.22f, 0.20f), 0.35f, 0.42f);
        matGoldenSky = CreateOrUpdateUnlitMat($"{MaterialFolder}/L2_GoldenSky.mat", new Color(1.0f, 0.94f, 0.84f));
        matRadiator = CreateOrUpdateLitMat($"{MaterialFolder}/L2_Radiator.mat", new Color(0.22f, 0.34f, 0.33f), 0.55f, 0.42f);
        matSteelDark = CreateOrUpdateLitMat($"{MaterialFolder}/L2_SteelDark.mat", new Color(0.18f, 0.17f, 0.18f), 0.45f, 0.38f);
        matWallRunPanel = CreateOrUpdateLitMat($"{MaterialFolder}/L2_WallRunPanel.mat", new Color(0.14f, 0.34f, 0.46f), 0.22f, 0.38f);
        matWallRunStripe = CreateOrUpdateLitMat($"{MaterialFolder}/L2_WallRunStripe.mat", new Color(0.35f, 0.92f, 1.0f), 0.1f, 0.6f, new Color(0.45f, 1.6f, 2.05f));
        matBlastPad = CreateOrUpdateLitMat($"{MaterialFolder}/L2_BlastPad.mat", new Color(0.95f, 0.65f, 0.12f), 0.15f, 0.45f, new Color(1.25f, 0.72f, 0.10f));
        matTimeOrb = CreateOrUpdateLitMat($"{MaterialFolder}/L2_TimeOrb.mat", new Color(1f, 0.84f, 0.22f), 0.2f, 0.85f, new Color(1.5f, 1.05f, 0.2f));
    }

    private static Material CreateOrUpdateLitMat(string path, Color baseColor, float metallic, float smoothness, Color? emission = null)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        else if (mat.shader != shader) mat.shader = shader;

        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        if (emission.HasValue) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", emission.Value); }
        else { mat.DisableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", Color.black); }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateUnlitMat(string path, Color baseColor)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        else if (mat.shader != shader) mat.shader = shader;

        mat.SetColor("_BaseColor", baseColor);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void SetupLighting()
    {
        Transform lightRoot = new GameObject("Lighting").transform;

        // Golden late-afternoon sun streaming steeply through the left (-X) windows
        GameObject sunGo = new GameObject("Golden Sun Key Light");
        sunGo.transform.SetParent(lightRoot, false);
        sunGo.transform.rotation = Quaternion.Euler(29f, 70f, 0f);
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.86f, 0.68f);
        sun.intensity = 2.5f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.78f;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.56f, 0.50f, 0.44f);
        RenderSettings.ambientEquatorColor = new Color(0.42f, 0.35f, 0.28f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.17f, 0.14f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.46f, 0.39f, 0.33f);
        RenderSettings.fogStartDistance = 48f;
        RenderSettings.fogEndDistance = 135f;

        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
        if (profile != null)
        {
            GameObject volGo = new GameObject("Global Volume");
            volGo.transform.SetParent(lightRoot, false);
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }
    }

    // =========================================================================
    // Gameplay Systems (Player + M1911 + UI + Checkpoints + Skybridge KillZone)
    // =========================================================================

    private static void SetupGameplay(Transform gameplayRoot)
    {
        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
        player.name = "Player";
        player.tag = "Player";
        player.transform.SetParent(gameplayRoot, false);
        player.transform.SetPositionAndRotation(new Vector3(0f, 1.05f, 0f), Quaternion.identity);

        WeaponController wc = player.GetComponent<WeaponController>();
        WeaponDefinition pistolDef = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(PistolDefPath);
        if (wc != null && pistolDef != null)
        {
            SerializedObject soWc = new SerializedObject(wc);
            SerializedProperty loadoutProp = soWc.FindProperty("loadout");
            loadoutProp.arraySize = 1;
            loadoutProp.GetArrayElementAtIndex(0).objectReferenceValue = pistolDef;
            soWc.ApplyModifiedPropertiesWithoutUndo();
        }

        Camera cam = player.GetComponentInChildren<Camera>(true);
        if (cam != null && cam.GetComponent<PlayerActivityMonitor>() == null)
            cam.gameObject.AddComponent<PlayerActivityMonitor>();

        GameObject uiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameUIPrefabPath);
        GameObject ui = (GameObject)PrefabUtility.InstantiatePrefab(uiPrefab);
        ui.name = "GameUI";
        ui.transform.SetParent(gameplayRoot, false);
        TimeManager tm = ui.GetComponent<TimeManager>();
        if (tm != null)
        {
            tm.stillTimeLimit = 4f;
            tm.killTimeLimit = 10f;
            tm.isRunning = true;
        }

        GameObject cpMgrGo = new GameObject("Checkpoints");
        cpMgrGo.transform.SetParent(gameplayRoot, false);
        CheckpointManager cpMgr = cpMgrGo.AddComponent<CheckpointManager>();
        GameObject startSpawn = new GameObject("SpawnPoint_Start");
        startSpawn.transform.SetParent(cpMgrGo.transform, false);
        startSpawn.transform.SetPositionAndRotation(new Vector3(0f, 1.05f, 0f), Quaternion.identity);
        SerializedObject soCp = new SerializedObject(cpMgr);
        SerializedProperty initProp = soCp.FindProperty("initialCheckpoint");
        if (initProp != null) initProp.objectReferenceValue = startSpawn.transform;
        soCp.ApplyModifiedPropertiesWithoutUndo();

        // Skybridge Pit KillZone (respawns cleanly at Skybridge Checkpoint)
        GameObject killZone = new GameObject("Skybridge_KillZone");
        killZone.transform.SetParent(gameplayRoot, false);
        killZone.transform.position = new Vector3(0f, -3.5f, 100f);
        BoxCollider kzCol = killZone.AddComponent<BoxCollider>();
        kzCol.isTrigger = true;
        kzCol.size = new Vector3(30f, 2f, 34f);
        killZone.AddComponent<KillZoneRespawn>();
    }

    // =========================================================================
    // Zone 1: Executive Foyer & Auto Shotgun Showcase (Z = -6..28, W = 18, H = 6.2)
    // =========================================================================

    private static void BuildZone1_ExecutiveFoyer(Transform root)
    {
        BuildEnclosedRoom(root, "ExecFoyer",
            zStart: -6f, zEnd: 28f, floorY: 0f, width: 18f, height: 6.2f,
            backOpenW: 0f, backOpenH: 0f,
            frontOpenW: 8.0f, frontOpenH: 4.5f,
            leftWindows: 3, rightWindows: 3, lightRows: 3);

        // Burgundy executive carpet runner down the center
        CreateBox(root, "Foyer_CarpetRunner", new Vector3(0f, 0.01f, 11f), new Vector3(4.6f, 0.02f, 31f), matCarpetRunner, GroundLayer, false);

        // Arrival Portal behind player (facing +Z)
        GameObject arrivalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StartPortalPath);
        if (arrivalPrefab != null)
        {
            GameObject arrival = (GameObject)PrefabUtility.InstantiatePrefab(arrivalPrefab);
            arrival.name = "ArrivalPortal";
            arrival.transform.SetParent(root, false);
            arrival.transform.SetPositionAndRotation(new Vector3(0f, 0.1f, -4.4f), Quaternion.Euler(0f, 90f, 0f));
            arrival.transform.localScale = Vector3.one * 0.9f;
        }

        // AUTO SHOTGUN SHOWCASE PEDESTAL right ahead of spawn (Z = 5.5)
        CreateBox(root, "ShotgunPedestal", new Vector3(0f, 0.42f, 5.5f), new Vector3(1.6f, 0.84f, 1.1f), matMahogany, 0, true);
        CreateBox(root, "ShotgunPedestalTrim", new Vector3(0f, 0.85f, 5.5f), new Vector3(1.66f, 0.05f, 1.16f), matBlastPad, 0, false);
        AddPointLight(root, "ShotgunSpotlight", new Vector3(0f, 2.3f, 5.5f), new Color(1f, 0.82f, 0.42f), 14f, 7f);

        GameObject shotgunPickup = AssetDatabase.LoadAssetAtPath<GameObject>(ShotgunPickupPath);
        if (shotgunPickup != null)
        {
            GameObject sp = (GameObject)PrefabUtility.InstantiatePrefab(shotgunPickup);
            sp.name = "AutoShotgun_Pickup";
            sp.transform.SetParent(root, false);
            sp.transform.SetPositionAndRotation(new Vector3(0f, 1.15f, 5.5f), Quaternion.Euler(0f, 90f, 0f));
        }

        // Executive lobby furniture + chaotic abandoned clutter
        PlaceProp(root, CouchRed, "Foyer_Couch_L", new Vector3(-6.4f, 0f, 3.0f), 90f, true);
        PlaceProp(root, ArmchairGreen, "Foyer_Chair_L", new Vector3(-6.4f, 0f, 7.5f), 65f, true);
        PlaceProp(root, Desk1W, "Foyer_Desk_L", new Vector3(-5.2f, 0f, 14.0f), 12f, true);
        PlaceProp(root, Monitor, "Foyer_Mon_L", new Vector3(-5.1f, 0.89f, 14.0f), 25f, false);
        PlaceProp(root, ChairFancy, "Foyer_ExecChair_L", new Vector3(-3.6f, 0f, 15.6f), 140f, false);

        PlaceProp(root, BookcaseBack, "Foyer_Book_R1", new Vector3(7.6f, 0f, 3.5f), -90f, true);
        PlaceProp(root, CoffeeMachine, "Foyer_Coffee_R", new Vector3(7.2f, 0f, 8.5f), -90f, true);
        PlaceProp(root, Desk2W, "Foyer_Desk_R", new Vector3(5.2f, 0f, 15.5f), -168f, true);
        PlaceProp(root, PaperStackLarge, "Foyer_Papers_R", new Vector3(4.9f, 0.89f, 15.5f), -20f, false);
        PlaceProp(root, CabLargeOpen, "Foyer_Cab_R", new Vector3(6.8f, 0f, 22.0f), -95f, true);
        PlaceProp(root, DividerWoodLow, "Foyer_LowCover_L", new Vector3(-3.8f, 0f, 21.5f), 8f, true);

        PlaceTrashCluster(root, "Foyer_Trash_L1", new Vector3(-6.5f, 0f, 11.0f), 201);
        PlaceTrashCluster(root, "Foyer_Trash_R1", new Vector3(6.2f, 0f, 11.8f), 207);
        PlaceTrashCluster(root, "Foyer_Trash_L2", new Vector3(-6.4f, 0f, 24.5f), 211);
    }

    // =========================================================================
    // Zone 2: Two-Story Split-Level Mezzanine Hall (Z = 28..74, W = 24, H = 9.2)
    // Ramp (Left) + Shotgun Blast-Jump Pad (Center) + Wall-Run Ascent (Right)!
    // =========================================================================

    private static void BuildZone2_SplitLevelMezzanine(Transform root)
    {
        float zStart = 28f, zEnd = 74f, width = 24f, height = 9.2f, upperY = 4.2f;

        // Main outer shell — front opening sits on the UPPER mezzanine level (Y = 4.2..8.4)!
        BuildEnclosedRoom(root, "Mezzanine",
            zStart: zStart, zEnd: zEnd, floorY: 0f, width: width, height: height,
            backOpenW: 8.0f, backOpenH: 4.5f,
            frontOpenW: 0f, frontOpenH: 0f,
            leftWindows: 4, rightWindows: 0, lightRows: 4);

        // Front wall (at Z = 74) with ELEVATED doorway (Y = 4.2..8.4, width = 7.4m) into the Glass Skybridge!
        BuildElevatedPartitionWall(root, "Mezz_FrontWall", zEnd, width, height, openBottomY: upperY, openW: 7.4f, openH: 4.2f, wallThick: 0.55f);

        PlaceCheckpoint(root, "Checkpoint_01_Mezzanine", new Vector3(0f, 1.0f, 30.5f));

        // UPPER MEZZANINE BALCONIES (Y = 4.2m):
        // Left Balcony (X = -12..-6.6, Z = 44..74)
        CreateBox(root, "Mezz_Balcony_Left", new Vector3(-9.3f, upperY - 0.25f, 59.0f), new Vector3(5.4f, 0.5f, 30.0f), matExecFloor, GroundLayer, true);
        CreateBox(root, "Mezz_Rail_Left", new Vector3(-6.7f, upperY + 0.55f, 52.0f), new Vector3(0.16f, 1.1f, 16.0f), matSteelDark, 0, true);
        // Right Balcony (X = +6.6..+12, Z = 44..74)
        CreateBox(root, "Mezz_Balcony_Right", new Vector3(9.3f, upperY - 0.25f, 59.0f), new Vector3(5.4f, 0.5f, 30.0f), matExecFloor, GroundLayer, true);
        CreateBox(root, "Mezz_Rail_Right", new Vector3(6.7f, upperY + 0.55f, 52.0f), new Vector3(0.16f, 1.1f, 16.0f), matSteelDark, 0, true);
        // Rear Upper Deck (full width, Z = 60..74, Y = 4.2m) connecting both balconies to the Skybridge doorway!
        CreateBox(root, "Mezz_UpperDeck_Rear", new Vector3(0f, upperY - 0.25f, 67.0f), new Vector3(13.6f, 0.5f, 14.0f), matExecFloor, GroundLayer, true);
        CreateBox(root, "Mezz_UpperDeck_Lip", new Vector3(0f, upperY + 0.02f, 60.16f), new Vector3(13.2f, 0.08f, 0.32f), matBlastPad, GroundLayer, false);
        // Structural columns supporting the upper mezzanine
        CreateBox(root, "Mezz_Col_L1", new Vector3(-6.8f, upperY * 0.5f, 45.0f), new Vector3(0.55f, upperY, 0.55f), matSteelDark, 0, true);
        CreateBox(root, "Mezz_Col_R1", new Vector3(6.8f, upperY * 0.5f, 45.0f), new Vector3(0.55f, upperY, 0.55f), matSteelDark, 0, true);
        CreateBox(root, "Mezz_Col_L2", new Vector3(-6.8f, upperY * 0.5f, 60.5f), new Vector3(0.55f, upperY, 0.55f), matSteelDark, 0, true);
        CreateBox(root, "Mezz_Col_R2", new Vector3(6.8f, upperY * 0.5f, 60.5f), new Vector3(0.55f, upperY, 0.55f), matSteelDark, 0, true);

        // ROUTE 1 (LEFT): Smooth Collapsed Stair/Ramp from Lower Floor (Z=35, Y=0) up to Left Balcony (Z=47, Y=4.2)
        // Rise 4.2m over Run 12.0m => ~19.3 deg slope (effortless sprint!)
        GameObject ramp = CreateBox(root, "Mezz_Ramp_Left", new Vector3(-9.3f, 2.0f, 40.2f), new Vector3(4.8f, 0.4f, 13.0f), matExecFloor, GroundLayer, true);
        ramp.transform.rotation = Quaternion.Euler(-19.5f, 0f, 0f);

        // ROUTE 2 (CENTER): Shotgun Blast-Jump Shortcut Pad at (0, 0.04, 56.5) -> launch straight onto Y=4.2 Rear Upper Deck!
        CreateBox(root, "Mezz_BlastJumpPad", new Vector3(0f, 0.04f, 56.5f), new Vector3(3.4f, 0.08f, 3.4f), matBlastPad, GroundLayer, false);
        AddPointLight(root, "Mezz_BlastPadLight", new Vector3(0f, 1.2f, 56.5f), new Color(1f, 0.72f, 0.2f), 14f, 8f);
        PlaceTimeOrb(root, "Mezz_BlastJump_TimeOrb", new Vector3(0f, 3.5f, 58.2f), 5f);

        // ROUTE 3 (RIGHT): Wall-Run Ascent Panel (Layer 6: Wall) along Right Wall from Z=44..58 to leap up to the Right Mezzanine!
        BuildWallRunPanel(root, "Mezz_RightWallRunBypass",
            innerFaceX: 11.4f, isLeftWall: false, outerAnchorX: 12.0f,
            zStart: 42.0f, zEnd: 56.5f, yBottom: 0.6f, yTop: 6.2f);

        // Lower floor executive desks, cover islands, & clutter
        PlaceProp(root, ConfDeskSq, "Mezz_LowerConf", new Vector3(0f, 0f, 41.5f), 0f, true);
        PlaceProp(root, Monitor, "Mezz_LowerMon", new Vector3(0.4f, 0.89f, 41.5f), 170f, false);
        PlaceProp(root, Desk1W, "Mezz_Desk_L1", new Vector3(-4.2f, 0f, 35.5f), 15f, true);
        PlaceProp(root, Desk2W, "Mezz_Desk_R1", new Vector3(4.5f, 0f, 36.5f), -160f, true);
        PlaceProp(root, DividerWoodLow, "Mezz_Div_R2", new Vector3(3.8f, 0f, 49.0f), 90f, true);
        PlaceProp(root, CabLargeOpen, "Mezz_Cab_UnderDeck", new Vector3(-4.2f, 0f, 65.0f), 20f, true);
        PlaceTrashCluster(root, "Mezz_Trash_1", new Vector3(-4.5f, 0f, 51.0f), 223);
        PlaceTrashCluster(root, "Mezz_Trash_2", new Vector3(4.8f, 0f, 54.0f), 227);

        // Upper mezzanine office furniture (Y = 4.2m)
        PlaceProp(root, Desk1W, "Mezz_UpDesk_L", new Vector3(-9.6f, upperY, 56.0f), 90f, true);
        PlaceProp(root, Desk2W, "Mezz_UpDesk_R", new Vector3(9.6f, upperY, 56.0f), -90f, true);
        PlaceProp(root, Bookcase, "Mezz_UpBook_R", new Vector3(11.1f, upperY, 67.0f), -90f, true);
        PlaceProp(root, WaterCooler, "Mezz_UpCooler_L", new Vector3(-10.8f, upperY, 68.0f), 90f, true);
        PlaceTrashCluster(root, "Mezz_UpTrash_L", new Vector3(-9.0f, upperY, 64.0f), 233);
    }

    // =========================================================================
    // Zone 3: Shattered Glass Skybridge + Right->Left 2-Wall-Run Gap (Z = 74..122, Y = 4.2)
    // =========================================================================

    private static void BuildZone3_GlassSkybridge(Transform root)
    {
        float zStart = 74f, zEnd = 122f, width = 14f, floorY = 4.2f, ceilY = 10.6f, pitY = -6.0f;
        float zMid = (zStart + zEnd) * 0.5f;
        float halfW = width * 0.5f;

        // Entry deck (Z = 74..89, Y = 4.2) and Exit deck (Z = 111.5..122, Y = 4.2)
        CreateBox(root, "Skybridge_Floor_Entry", new Vector3(0f, floorY - 0.25f, 81.5f), new Vector3(width + 0.8f, 0.5f, 15.2f), matExecFloor, GroundLayer, true);
        CreateBox(root, "Skybridge_Floor_Exit", new Vector3(0f, floorY - 0.25f, 116.75f), new Vector3(width + 0.8f, 0.5f, 10.6f), matExecFloor, GroundLayer, true);
        CreateBox(root, "Skybridge_LaunchTrim", new Vector3(0f, floorY + 0.02f, 88.9f), new Vector3(10.5f, 0.08f, 0.32f), matBlastPad, GroundLayer, false);
        CreateBox(root, "Skybridge_LandTrim", new Vector3(0f, floorY + 0.02f, 111.65f), new Vector3(10.5f, 0.08f, 0.32f), matBlastPad, GroundLayer, false);

        // Enclosed ceiling + overhead beams + skybridge lights
        CreateBox(root, "Skybridge_Ceiling", new Vector3(0f, ceilY + 0.25f, zMid), new Vector3(width + 1.2f, 0.5f, zEnd - zStart + 0.6f), matCeiling, 0, true);
        for (float z = zStart + 4f; z < zEnd; z += 6f)
        {
            CreateBox(root, $"Skybridge_Truss_{z:0}", new Vector3(0f, ceilY - 0.2f, z), new Vector3(width, 0.4f, 0.35f), matSteelDark, 0, false);
            CreateBox(root, $"Skybridge_LightPanel_{z:0}", new Vector3(0f, ceilY - 0.04f, z + 3f), new Vector3(3.2f, 0.08f, 1.4f), matCeilingLight, 0, false);
        }
        AddPointLight(root, "Skybridge_Light1", new Vector3(0f, ceilY - 0.9f, 82f), new Color(1.0f, 0.92f, 0.80f), 22f, 22f);
        AddPointLight(root, "Skybridge_Light2", new Vector3(0f, ceilY - 0.9f, 100f), new Color(0.76f, 0.92f, 1.0f), 26f, 26f);
        AddPointLight(root, "Skybridge_Light3", new Vector3(0f, ceilY - 0.9f, 116f), new Color(1.0f, 0.92f, 0.80f), 22f, 20f);

        // Panoramic enclosed glass walls on BOTH Left (-X) and Right (+X) sides!
        BuildWindowedSideWall(root, "Skybridge_LeftWin", zStart, zEnd, -halfW, floorY, ceilY, 5, isLeft: true);
        BuildWindowedSideWall(root, "Skybridge_RightWin", zStart, zEnd, halfW, floorY, ceilY, 5, isLeft: false);

        // Enclosed pit walls beneath the collapsed skybridge gap (Z = 89..111.5) so it remains 100% enclosed indoor space
        float pitH = floorY - pitY;
        float pitMidY = (floorY + pitY) * 0.5f;
        CreateBox(root, "Skybridge_PitFloor", new Vector3(0f, pitY - 0.3f, 100.25f), new Vector3(width + 1.2f, 0.6f, 24f), matSteelDark, GroundLayer, true);
        CreateBox(root, "Skybridge_PitWallL", new Vector3(-halfW - 0.3f, pitMidY, 100.25f), new Vector3(0.6f, pitH, 24f), matSteelDark, 0, true);
        CreateBox(root, "Skybridge_PitWallR", new Vector3(halfW + 0.3f, pitMidY, 100.25f), new Vector3(0.6f, pitH, 24f), matSteelDark, 0, true);
        CreateBox(root, "Skybridge_PitWallBack", new Vector3(0f, pitMidY, 88.8f), new Vector3(width + 1f, pitH, 0.5f), matSteelDark, 0, true);
        CreateBox(root, "Skybridge_PitWallFront", new Vector3(0f, pitMidY, 111.7f), new Vector3(width + 1f, pitH, 0.5f), matSteelDark, 0, true);

        // REVERSED 2-WALL-RUN GAP (Right Wall #1 -> Left Wall #2 -> Exit Deck!)
        BuildWallRunPanel(root, "Skybridge_WallRun_01_Right",
            innerFaceX: 3.4f, isLeftWall: false, outerAnchorX: halfW,
            zStart: 90.0f, zEnd: 102.5f, yBottom: floorY - 0.4f, yTop: floorY + 5.2f);
        BuildWallRunPanel(root, "Skybridge_WallRun_02_Left",
            innerFaceX: -3.4f, isLeftWall: true, outerAnchorX: -halfW,
            zStart: 99.5f, zEnd: 111.5f, yBottom: floorY - 0.4f, yTop: floorY + 5.2f);

        // Checkpoint right at Skybridge entry
        PlaceCheckpoint(root, "Checkpoint_02_Skybridge", new Vector3(0f, floorY + 1.0f, 76.5f));

        // Skybridge clutter on entry/exit decks
        PlaceProp(root, Desk2W, "Sky_Desk_L1", new Vector3(-4.5f, floorY, 80.5f), 15f, true);
        PlaceProp(root, CabLargeOpen, "Sky_Cab_R1", new Vector3(4.8f, floorY, 83.0f), -100f, true);
        PlaceProp(root, ChairBlack, "Sky_Chair_L", new Vector3(-3.4f, floorY, 84.5f), 115f, false);
        PlaceTrashCluster(root, "Sky_Trash_Entry", new Vector3(4.6f, floorY, 78.5f), 241);
        PlaceProp(root, DividerWoodLow, "Sky_Cover_ExitL", new Vector3(-3.8f, floorY, 115.5f), 8f, true);
        PlaceProp(root, Desk1W, "Sky_Desk_ExitR", new Vector3(4.4f, floorY, 116.5f), -165f, true);

        // Front archway into the Executive Boardroom Boss Arena (Z = 122)
        BuildPartitionWallWithOpening(root, "Skybridge_ToBossWall", zEnd, width, ceilY - floorY, 8.2f, 4.8f, 0.55f, floorY);
    }

    // =========================================================================
    // Zone 4: Double-Height Executive Boardroom Boss Arena (Z = 122..168, W = 32, Y = 4.2)
    // =========================================================================

    private static void BuildZone4_BoardroomBossArena(Transform root)
    {
        float zStart = 122f, zEnd = 168f, width = 32f, floorY = 4.2f, height = 11.5f;
        float halfW = width * 0.5f;

        BuildEnclosedRoom(root, "BossBoardroom",
            zStart: zStart, zEnd: zEnd, floorY: floorY, width: width, height: height,
            backOpenW: 8.2f, backOpenH: 4.8f,
            frontOpenW: 0f, frontOpenH: 0f,
            leftWindows: 4, rightWindows: 4, lightRows: 4);

        // Executive red carpet leading down the center to the Boss & Exit Portal
        CreateBox(root, "Boss_CarpetCenter", new Vector3(0f, floorY + 0.01f, 145f), new Vector3(7.0f, 0.02f, 42f), matCarpetRunner, GroundLayer, false);

        PlaceCheckpoint(root, "Checkpoint_03_BossArena", new Vector3(0f, floorY + 1.0f, 124.5f));

        // Elevated Blast-Jump High-Ground Catwalks on Left & Right walls (Y = floorY + 3.8 = 8.0m)
        float catY = floorY + 3.8f;
        CreateBox(root, "Boss_Catwalk_L", new Vector3(-13.2f, catY - 0.25f, 145f), new Vector3(5.6f, 0.5f, 28f), matExecFloor, GroundLayer, true);
        CreateBox(root, "Boss_Catwalk_R", new Vector3(13.2f, catY - 0.25f, 145f), new Vector3(5.6f, 0.5f, 28f), matExecFloor, GroundLayer, true);
        for (float pz = 132f; pz <= 158f; pz += 13f)
        {
            CreateBox(root, $"Boss_CatCol_L_{pz:0}", new Vector3(-10.6f, floorY + 1.9f, pz), new Vector3(0.45f, 3.8f, 0.45f), matSteelDark, 0, true);
            CreateBox(root, $"Boss_CatCol_R_{pz:0}", new Vector3(10.6f, floorY + 1.9f, pz), new Vector3(0.45f, 3.8f, 0.45f), matSteelDark, 0, true);
        }
        CreateBox(root, "Boss_BlastPad_L", new Vector3(-9.2f, floorY + 0.04f, 134f), new Vector3(2.8f, 0.08f, 2.8f), matBlastPad, GroundLayer, false);
        CreateBox(root, "Boss_BlastPad_R", new Vector3(9.2f, floorY + 0.04f, 134f), new Vector3(2.8f, 0.08f, 2.8f), matBlastPad, GroundLayer, false);

        // Flanking conference tables & tactical cover islands (clear center sightline to the boss & shockwave ring!)
        PlaceProp(root, ConfDesk, "Boss_Table_L", new Vector3(-5.6f, floorY, 143.0f), 90f, true);
        PlaceProp(root, ConfDesk, "Boss_Table_R", new Vector3(5.6f, floorY, 143.0f), 90f, true);
        PlaceProp(root, DividerWoodLow, "Boss_Cover_L1", new Vector3(-6.8f, floorY, 134.5f), 18f, true);
        PlaceProp(root, DividerWoodLow, "Boss_Cover_R1", new Vector3(6.8f, floorY, 134.5f), -18f, true);
        PlaceProp(root, Desk1W, "Boss_Cover_L2", new Vector3(-7.4f, floorY, 151.5f), -12f, true);
        PlaceProp(root, Desk2W, "Boss_Cover_R2", new Vector3(7.4f, floorY, 151.5f), 192f, true);
        PlaceProp(root, BookcaseBack, "Boss_Book_BackL", new Vector3(-10.5f, floorY, 166.8f), 180f, true);
        PlaceProp(root, BookcaseBack, "Boss_Book_BackR", new Vector3(10.5f, floorY, 166.8f), 180f, true);
        PlaceTrashCluster(root, "Boss_Trash_L", new Vector3(-11.5f, floorY, 131f), 251);
        PlaceTrashCluster(root, "Boss_Trash_R", new Vector3(11.5f, floorY, 131f), 257);

        // BOSS SETUP: Remodeled Static Office-Device Boss (Water Cooler Monolith + Left/Right Head Turrets + Self-Slam Shockwave)
        GameObject bossPrefab = CreateBossPrefab();
        GameObject bossGo = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab);
        bossGo.name = "OfficeBoss_ExecutiveDevice";
        bossGo.transform.SetParent(root, false);
        bossGo.transform.SetPositionAndRotation(new Vector3(0f, floorY, 155.0f), Quaternion.Euler(0f, 180f, 0f));

        // Shockwave ring system anchored on the boardroom floor right under the boss
        GameObject shockGo = new GameObject("Boss_SlamShockwave");
        shockGo.transform.SetParent(root, false);
        shockGo.transform.position = new Vector3(0f, floorY + 0.05f, 155.0f);
        Light shockLight = new GameObject("ShockwaveLight").AddComponent<Light>();
        shockLight.transform.SetParent(shockGo.transform, false);
        shockLight.type = LightType.Point;
        shockLight.range = 18f;
        shockLight.shadows = LightShadows.None;
        BossShockwave shockwave = shockGo.AddComponent<BossShockwave>();
        SerializedObject soSw = new SerializedObject(shockwave);
        soSw.FindProperty("pulseLight").objectReferenceValue = shockLight;
        soSw.FindProperty("shockwaveDamage").floatValue = 20f;
        soSw.FindProperty("shockwaveKnockback").floatValue = 14f;
        soSw.FindProperty("maxRadius").floatValue = 25f;
        soSw.FindProperty("telegraphSeconds").floatValue = 1.0f;
        soSw.ApplyModifiedPropertiesWithoutUndo();

        ExecutiveDeviceBoss bossCtrl = bossGo.GetComponent<ExecutiveDeviceBoss>();
        if (bossCtrl != null)
        {
            SerializedObject soCtrl = new SerializedObject(bossCtrl);
            soCtrl.FindProperty("shockwave").objectReferenceValue = shockwave;
            soCtrl.FindProperty("shockwaveOrigin").objectReferenceValue = shockGo.transform;
            soCtrl.ApplyModifiedPropertiesWithoutUndo();
        }

        GameObject turretPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurretEnemyPath);
        GameObject t2 = SpawnPhaseTurret(root, turretPrefab, "Boss_Phase2_Turret_L", new Vector3(-12.5f, catY, 147.0f), 115f);
        GameObject t3 = SpawnPhaseTurret(root, turretPrefab, "Boss_Phase3_Turret_R", new Vector3(12.5f, catY, 147.0f), -115f);

        // Exit Portal to Level 3 (revealed on boss defeat, facing -Z cleanly!)
        GameObject exitGo = new GameObject("Level3 Exit");
        exitGo.transform.SetParent(root, false);
        exitGo.transform.SetPositionAndRotation(new Vector3(0f, floorY + 0.1f, 164.0f), Quaternion.identity);
        BoxCollider exitCol = exitGo.AddComponent<BoxCollider>();
        exitCol.isTrigger = true;
        exitCol.center = new Vector3(0f, 1.6f, 0f);
        exitCol.size = new Vector3(3.6f, 3.4f, 1.8f);

        PortalTrigger pt = exitGo.AddComponent<PortalTrigger>();
        SerializedObject soPt = new SerializedObject(pt);
        soPt.FindProperty("targetScene").stringValue = "Level3";
        soPt.FindProperty("loadingSceneName").stringValue = "Loading";
        soPt.FindProperty("playerTag").stringValue = "Player";
        soPt.ApplyModifiedPropertiesWithoutUndo();

        GameObject exitVisualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExitPortalPath);
        if (exitVisualPrefab != null)
        {
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(exitVisualPrefab);
            visual.name = "PortalVisual";
            visual.transform.SetParent(exitGo.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            visual.transform.localScale = Vector3.one * 1.2f;
        }
        AddPointLight(exitGo.transform, "PortalRim", new Vector3(0f, 2.8f, -1.2f), new Color(0.35f, 0.85f, 1.0f), 26f, 18f);

        // BossArenaController trigger at entrance of the Boardroom
        GameObject trigGo = new GameObject("BossArenaTrigger");
        trigGo.transform.SetParent(root, false);
        trigGo.transform.position = new Vector3(0f, floorY + 2.5f, 128.0f);
        BoxCollider trigCol = trigGo.AddComponent<BoxCollider>();
        trigCol.isTrigger = true;
        trigCol.size = new Vector3(26f, 6f, 4f);

        BossArenaController bac = trigGo.AddComponent<BossArenaController>();
        SerializedObject soBac = new SerializedObject(bac);
        soBac.FindProperty("bossRoot").objectReferenceValue = bossGo;
        soBac.FindProperty("bossHealth").objectReferenceValue = bossGo.GetComponent<Health>();
        soBac.FindProperty("bossTitle").stringValue = "HYDRO-WARDEN";
        soBac.FindProperty("bossDeathTimeReward").floatValue = 15f;
        soBac.FindProperty("phase1Turret").objectReferenceValue = null;
        soBac.FindProperty("phase2Turret").objectReferenceValue = t2;
        soBac.FindProperty("phase3Turret").objectReferenceValue = t3;
        soBac.FindProperty("exitPortalRoot").objectReferenceValue = exitGo;
        soBac.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject SpawnPhaseTurret(Transform parent, GameObject prefab, string name, Vector3 pos, float yaw)
    {
        if (prefab == null) return null;
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        HealthTimeReward r = go.GetComponent<HealthTimeReward>() ?? go.AddComponent<HealthTimeReward>();
        r.secondsReward = 5f;
        return go;
    }

    private static GameObject CreateBossPrefab()
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder(MaterialFolder);

        Material matBossArmor = CreateOrUpdateLitMat($"{MaterialFolder}/L2_BossArmor.mat", new Color(0.16f, 0.17f, 0.20f), 0.62f, 0.52f);
        Material matBossBarrel = CreateOrUpdateLitMat($"{MaterialFolder}/L2_BossBarrel.mat", new Color(0.28f, 0.30f, 0.34f), 0.75f, 0.60f);
        Material matBossCore = CreateOrUpdateLitMat($"{MaterialFolder}/L2_BossCoreGlow.mat", new Color(1.0f, 0.22f, 0.14f), 0f, 0.5f, new Color(1.0f, 0.22f, 0.14f) * 3.0f);
        Material matBossTrim = CreateOrUpdateLitMat($"{MaterialFolder}/L2_BossHazardTrim.mat", new Color(1.0f, 0.60f, 0.12f), 0f, 0.5f, new Color(1.0f, 0.60f, 0.12f) * 2.2f);

        GameObject root = new GameObject("OfficeBoss");
        root.tag = "Enemy";

        Health health = root.AddComponent<Health>();
        SerializedObject soH = new SerializedObject(health);
        SerializedProperty maxHpProp = soH.FindProperty("maxHealth");
        if (maxHpProp != null) maxHpProp.floatValue = 800f;
        soH.ApplyModifiedPropertiesWithoutUndo();

        // Animated BodyRoot lifts up and slams straight into the ground
        GameObject bodyRoot = new GameObject("BodyRoot");
        bodyRoot.transform.SetParent(root.transform, false);

        // Main Body Collider (solid hit surface)
        BoxCollider bodyCol = bodyRoot.AddComponent<BoxCollider>();
        bodyCol.center = new Vector3(0f, 2.25f, 0f);
        bodyCol.size = new Vector3(1.8f, 4.1f, 1.8f);

        // Static Office Device Core: Towering Water Cooler Monolith (scaled 3.15x -> ~5.3m tall!)
        GameObject coolerAsset = AssetDatabase.LoadAssetAtPath<GameObject>(WaterCooler);
        if (coolerAsset != null)
        {
            GameObject modelHolder = new GameObject("WaterCoolerModel");
            modelHolder.transform.SetParent(bodyRoot.transform, false);
            modelHolder.transform.localScale = Vector3.one * 3.15f;

            GameObject coolerInst = (GameObject)PrefabUtility.InstantiatePrefab(coolerAsset);
            coolerInst.transform.SetParent(modelHolder.transform, false);
            coolerInst.transform.localPosition = Vector3.zero;
            coolerInst.transform.localRotation = coolerAsset.transform.localRotation;
            coolerInst.transform.localScale = coolerAsset.transform.localScale;

            // Snap model bottom flush onto armored slam base (Y = 0.28)
            Renderer[] rs = coolerInst.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                modelHolder.transform.position += Vector3.up * (0.28f - b.min.y);
            }
        }

        // Heavy hydraulic slam base plate + glowing hazard rim
        CreateLocalBox(bodyRoot.transform, "SlamBasePlate", new Vector3(0f, 0.16f, 0f), new Vector3(2.35f, 0.32f, 2.35f), matBossArmor, false);
        CreateLocalBox(bodyRoot.transform, "SlamBaseGlow", new Vector3(0f, 0.34f, 0f), new Vector3(2.42f, 0.06f, 2.42f), matBossTrim, false);

        // Front armored threat visor & glowing core on the cooler chest (+Z faces player when boss rotated 180° Y)
        CreateLocalBox(bodyRoot.transform, "ChestArmorPlate", new Vector3(0f, 1.80f, 0.64f), new Vector3(1.38f, 0.78f, 0.22f), matBossArmor, false);
        CreateLocalBox(bodyRoot.transform, "ChestCoreVisor", new Vector3(0f, 1.80f, 0.76f), new Vector3(1.06f, 0.34f, 0.08f), matBossCore, false);

        // Dedicated Head Hitbox centered on the giant water jug crown (1.5x boss headshot multiplier!)
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        GameObject headHitbox = new GameObject("HeadHitbox");
        headHitbox.transform.SetParent(bodyRoot.transform, false);
        headHitbox.transform.localPosition = new Vector3(0f, 4.75f, 0f);
        if (enemyLayer >= 0) headHitbox.layer = enemyLayer;
        SphereCollider headCol = headHitbox.AddComponent<SphereCollider>();
        headCol.isTrigger = true;
        headCol.radius = 0.88f;

        // Heavy steel yoke mounting Left & Right Turrets up beside the water-jug head (Y = 4.25..4.82m, X = ±1.48m)
        CreateLocalBox(bodyRoot.transform, "HeadTurretYoke", new Vector3(0f, 4.25f, -0.05f), new Vector3(3.32f, 0.30f, 0.52f), matBossArmor, false);
        CreateLocalBox(bodyRoot.transform, "HeadTurretPylonL", new Vector3(-1.48f, 4.52f, -0.05f), new Vector3(0.38f, 0.40f, 0.46f), matBossArmor, false);
        CreateLocalBox(bodyRoot.transform, "HeadTurretPylonR", new Vector3(1.48f, 4.52f, -0.05f), new Vector3(0.38f, 0.40f, 0.46f), matBossArmor, false);

        // Build Left & Right aiming head turrets flanking the water-jug head
        Transform leftPivot = BuildBossHeadTurretPod(bodyRoot.transform, "LeftHeadTurret", new Vector3(-1.48f, 4.82f, 0.05f), matBossArmor, matBossBarrel, matBossCore, out Transform leftMuzzle);
        Transform rightPivot = BuildBossHeadTurretPod(bodyRoot.transform, "RightHeadTurret", new Vector3(1.48f, 4.82f, 0.05f), matBossArmor, matBossBarrel, matBossCore, out Transform rightMuzzle);

        // Core dynamic light (shifts amber -> charge gold -> crimson impact on slam)
        GameObject coreLightGo = new GameObject("CoreLight");
        coreLightGo.transform.SetParent(bodyRoot.transform, false);
        coreLightGo.transform.localPosition = new Vector3(0f, 2.3f, 1.35f);
        Light coreLight = coreLightGo.AddComponent<Light>();
        coreLight.type = LightType.Point;
        coreLight.color = new Color(1.0f, 0.36f, 0.14f);
        coreLight.intensity = 10f;
        coreLight.range = 13f;
        coreLight.shadows = LightShadows.None;

        // Wire ExecutiveDeviceBoss controller
        ExecutiveDeviceBoss boss = root.AddComponent<ExecutiveDeviceBoss>();
        EnemyLaserProjectile laserPrefab = AssetDatabase.LoadAssetAtPath<EnemyLaserProjectile>(EnemyLaserPath);
        SerializedObject soBoss = new SerializedObject(boss);
        soBoss.FindProperty("bodyRoot").objectReferenceValue = bodyRoot.transform;
        soBoss.FindProperty("leftTurretPivot").objectReferenceValue = leftPivot;
        soBoss.FindProperty("leftMuzzle").objectReferenceValue = leftMuzzle;
        soBoss.FindProperty("rightTurretPivot").objectReferenceValue = rightPivot;
        soBoss.FindProperty("rightMuzzle").objectReferenceValue = rightMuzzle;
        soBoss.FindProperty("coreLight").objectReferenceValue = coreLight;
        soBoss.FindProperty("laserPrefab").objectReferenceValue = laserPrefab;
        soBoss.FindProperty("turretLaserDamage").floatValue = 10f;
        soBoss.FindProperty("turretFireInterval").floatValue = 1.05f;
        soBoss.FindProperty("slamInterval").floatValue = 6.2f;
        soBoss.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, BossPrefabPath);
        Object.DestroyImmediate(root);
        return saved;
    }

    private static Transform BuildBossHeadTurretPod(
        Transform parent, string name, Vector3 localPos,
        Material matHousing, Material matBarrel, Material matGlow, out Transform muzzle)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = localPos;

        // Armored turret chassis + sensor lens + twin heavy barrels pointing along local +Z
        CreateLocalBox(pivot.transform, "Housing", Vector3.zero, new Vector3(0.68f, 0.56f, 0.86f), matHousing, false);
        CreateLocalBox(pivot.transform, "SideShieldL", new Vector3(-0.38f, 0f, 0.05f), new Vector3(0.08f, 0.44f, 0.72f), matBarrel, false);
        CreateLocalBox(pivot.transform, "SideShieldR", new Vector3(0.38f, 0f, 0.05f), new Vector3(0.08f, 0.44f, 0.72f), matBarrel, false);
        CreateLocalBox(pivot.transform, "SensorEye", new Vector3(0f, 0.12f, 0.44f), new Vector3(0.34f, 0.16f, 0.06f), matGlow, false);
        CreateLocalBox(pivot.transform, "BarrelL", new Vector3(-0.15f, -0.06f, 0.76f), new Vector3(0.11f, 0.11f, 0.76f), matBarrel, false);
        CreateLocalBox(pivot.transform, "BarrelR", new Vector3(0.15f, -0.06f, 0.76f), new Vector3(0.11f, 0.11f, 0.76f), matBarrel, false);
        CreateLocalBox(pivot.transform, "MuzzleGlow", new Vector3(0f, -0.06f, 1.15f), new Vector3(0.42f, 0.12f, 0.06f), matGlow, false);

        GameObject muzzleGo = new GameObject("Muzzle");
        muzzleGo.transform.SetParent(pivot.transform, false);
        muzzleGo.transform.localPosition = new Vector3(0f, -0.06f, 1.24f);
        muzzle = muzzleGo.transform;
        return pivot.transform;
    }

    private static GameObject CreateLocalBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool hasCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = scale;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!hasCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    // =========================================================================
    // Regular Enemies (12 total across Zones 1-3, spaced for 10s kill timer)
    // =========================================================================

    private static void PlaceRegularEnemies(Transform root, GameObject dronePrefab)
    {
        GameObject rangedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RangedEnemyPath);
        GameObject turretPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurretEnemyPath);

        // Zone 1 — Executive Foyer (3 enemies right after picking up Auto Shotgun!)
        SpawnHealthEnemy(root, rangedPrefab, "Z1_Ranged_1", new Vector3(-3.4f, 0f, 16.5f), 165f, 4f);
        SpawnDrone(root, dronePrefab, "Z1_Drone_1", new Vector3(3.4f, 2.2f, 20.5f), 185f);
        SpawnHealthEnemy(root, turretPrefab, "Z1_Turret_1", new Vector3(0f, 0f, 24.5f), 180f, 5f);

        // Zone 2 — Split-Level Mezzanine Hall (5 enemies across lower + upper balconies!)
        SpawnHealthEnemy(root, rangedPrefab, "Z2_Ranged_Low1", new Vector3(-3.8f, 0f, 38.0f), 160f, 4f);
        SpawnDrone(root, dronePrefab, "Z2_Drone_Low", new Vector3(4.5f, 2.4f, 43.0f), 195f);
        SpawnHealthEnemy(root, turretPrefab, "Z2_Turret_UpL", new Vector3(-8.6f, 4.2f, 52.0f), 130f, 5f);
        SpawnHealthEnemy(root, rangedPrefab, "Z2_Ranged_UpR", new Vector3(8.6f, 4.2f, 53.5f), -130f, 4f);
        SpawnDrone(root, dronePrefab, "Z2_Drone_UpExit", new Vector3(0f, 6.4f, 66.5f), 180f);

        // Zone 3 — Glass Skybridge (4 enemies)
        SpawnHealthEnemy(root, rangedPrefab, "Z3_Ranged_Entry", new Vector3(-2.6f, 4.2f, 82.5f), 170f, 4f);
        SpawnDrone(root, dronePrefab, "Z3_Drone_PreGap", new Vector3(2.5f, 6.4f, 86.5f), 185f);
        SpawnDrone(root, dronePrefab, "Z3_Drone_MidGap", new Vector3(0f, 6.8f, 105.5f), 180f, detectRange: 18f);
        SpawnHealthEnemy(root, turretPrefab, "Z3_Turret_Doors", new Vector3(0f, 4.2f, 117.5f), 180f, 5f);
    }

    private static void SpawnHealthEnemy(Transform parent, GameObject prefab, string name, Vector3 pos, float yaw, float reward)
    {
        if (prefab == null) return;
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        HealthTimeReward r = go.GetComponent<HealthTimeReward>() ?? go.AddComponent<HealthTimeReward>();
        r.secondsReward = reward;
    }

    private static void SpawnDrone(Transform parent, GameObject prefab, string name, Vector3 pos, float yaw, float detectRange = 26f)
    {
        if (prefab == null) return;
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        ExplodingDrone d = go.GetComponent<ExplodingDrone>();
        if (d != null) d.detectionRange = detectRange;
    }

    // =========================================================================
    // Architecture Helpers (Shared Enclosed Sunlit Executive Aesthetic)
    // =========================================================================

    private static void BuildEnclosedRoom(
        Transform root, string prefix,
        float zStart, float zEnd, float floorY, float width, float height,
        float backOpenW, float backOpenH,
        float frontOpenW, float frontOpenH,
        int leftWindows, int rightWindows, int lightRows)
    {
        Transform arch = new GameObject($"{prefix}_Architecture").transform;
        arch.SetParent(root, false);

        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;
        float halfW = width * 0.5f;
        float wallThick = 0.55f;
        float wainscotH = 1.45f;
        float ceilY = floorY + height;

        // Floor & Ceiling
        CreateBox(arch, "Floor", new Vector3(0f, floorY - 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.2f), matExecFloor, GroundLayer, true);
        CreateBox(arch, "Ceiling", new Vector3(0f, ceilY + 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.2f), matCeiling, 0, true);

        int beams = Mathf.Max(2, Mathf.RoundToInt(length / 7.5f));
        for (int i = 1; i < beams; i++)
        {
            float bz = Mathf.Lerp(zStart, zEnd, (float)i / beams);
            CreateBox(arch, $"Beam_{i}", new Vector3(0f, ceilY - 0.22f, bz), new Vector3(width, 0.44f, 0.4f), matSteelDark, 0, false);
        }
        for (int i = 0; i < lightRows; i++)
        {
            float lz = Mathf.Lerp(zStart + 4.5f, zEnd - 4.5f, lightRows == 1 ? 0.5f : (float)i / (lightRows - 1));
            CreateBox(arch, $"LightPanel_{i}", new Vector3(0f, ceilY - 0.04f, lz), new Vector3(Mathf.Min(4.2f, width * 0.28f), 0.08f, 1.5f), matCeilingLight, 0, false);
            AddPointLight(arch, $"RoomLight_{i}", new Vector3(0f, ceilY - 0.85f, lz), new Color(1.0f, 0.91f, 0.78f), 26f, Mathf.Max(22f, width * 1.15f));
        }

        // Left wall
        if (leftWindows > 0)
            BuildWindowedSideWall(arch, "LeftWinWall", zStart, zEnd, -halfW, floorY, ceilY, leftWindows, isLeft: true);
        else
            BuildSolidSideWall(arch, "LeftSolidWall", zStart, zEnd, -halfW, floorY, height, wainscotH, wallThick, isLeft: true);

        // Right wall
        if (rightWindows > 0)
            BuildWindowedSideWall(arch, "RightWinWall", zStart, zEnd, halfW, floorY, ceilY, rightWindows, isLeft: false);
        else
            BuildSolidSideWall(arch, "RightSolidWall", zStart, zEnd, halfW, floorY, height, wainscotH, wallThick, isLeft: false);

        // Back wall
        if (backOpenW <= 0.1f)
        {
            CreateBox(arch, "BackWall_Low", new Vector3(0f, floorY + wainscotH * 0.5f, zStart - wallThick * 0.5f), new Vector3(width + 1.2f, wainscotH, wallThick), matMahogany, 0, true);
            CreateBox(arch, "BackWall_High", new Vector3(0f, floorY + wainscotH + (height - wainscotH) * 0.5f, zStart - wallThick * 0.5f), new Vector3(width + 1.2f, height - wainscotH, wallThick), matSagePlaster, 0, true);
        }
        else
        {
            BuildPartitionWallWithOpening(arch, "BackWall", zStart, width, height, backOpenW, backOpenH, wallThick, floorY);
        }

        // Front wall
        if (frontOpenW > 0.1f)
        {
            BuildPartitionWallWithOpening(arch, "FrontWall", zEnd, width, height, frontOpenW, frontOpenH, wallThick, floorY);
        }
        else if (prefix == "BossBoardroom")
        {
            CreateBox(arch, "EndWall_Low", new Vector3(0f, floorY + wainscotH * 0.5f, zEnd + wallThick * 0.5f), new Vector3(width + 1.2f, wainscotH, wallThick), matMahogany, 0, true);
            CreateBox(arch, "EndWall_High", new Vector3(0f, floorY + wainscotH + (height - wainscotH) * 0.5f, zEnd + wallThick * 0.5f), new Vector3(width + 1.2f, height - wainscotH, wallThick), matSagePlaster, 0, true);
        }
    }

    private static void BuildSolidSideWall(Transform parent, string name, float zStart, float zEnd, float wallX, float floorY, float height, float wainscotH, float wallThick, bool isLeft)
    {
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;
        float cx = isLeft ? (wallX - wallThick * 0.5f) : (wallX + wallThick * 0.5f);
        float inward = isLeft ? 0.06f : -0.06f;

        CreateBox(parent, $"{name}_Low", new Vector3(cx, floorY + wainscotH * 0.5f, midZ), new Vector3(wallThick, wainscotH, length), matMahogany, 0, true);
        CreateBox(parent, $"{name}_High", new Vector3(cx, floorY + wainscotH + (height - wainscotH) * 0.5f, midZ), new Vector3(wallThick, height - wainscotH, length), matSagePlaster, 0, true);
        CreateBox(parent, $"{name}_Rail", new Vector3(wallX + inward, floorY + wainscotH, midZ), new Vector3(0.1f, 0.1f, length), matSteelDark, 0, false);
        for (float pz = zStart + 4f; pz < zEnd - 2f; pz += 7.5f)
            CreateBox(parent, $"{name}_Pilaster_{pz:0}", new Vector3(wallX + inward, floorY + height * 0.5f, pz), new Vector3(0.2f, height, 0.45f), matMahogany, 0, false);
    }

    private static void BuildWindowedSideWall(Transform parent, string name, float zStart, float zEnd, float wallX, float floorY, float ceilY, int windowCount, bool isLeft)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);

        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;
        float wallThick = 0.55f;
        float height = ceilY - floorY;
        float sillY = floorY + 1.35f;
        float headY = ceilY - 0.65f;
        float winH = Mathf.Max(1.8f, headY - sillY);
        float sign = isLeft ? -1f : 1f;
        float wallCenterX = wallX + sign * wallThick * 0.5f;

        CreateBox(group, "Wainscot", new Vector3(wallCenterX, floorY + (sillY - floorY) * 0.5f, midZ), new Vector3(wallThick, sillY - floorY, length), matMahogany, 0, true);
        CreateBox(group, "Sill", new Vector3(wallX - sign * 0.08f, sillY, midZ), new Vector3(0.32f, 0.10f, length), matWindowFrame, 0, true);
        CreateBox(group, "Header", new Vector3(wallCenterX, headY + (ceilY - headY) * 0.5f, midZ), new Vector3(wallThick, ceilY - headY, length), matSagePlaster, 0, true);
        CreateBox(group, "GlassCollider", new Vector3(wallCenterX, sillY + winH * 0.5f, midZ), new Vector3(0.15f, winH, length), null, 0, true, renderMesh: false);

        // Continuous glowing golden sky outside windows (exact room length so it never pokes into adjacent rooms)
        GameObject sky = CreateBox(group, "SkyBackdrop", new Vector3(wallX + sign * 2.2f, floorY + height * 0.5f, midZ), new Vector3(0.1f, height + 1.5f, length), matGoldenSky, 0, false);
        sky.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        float bayLen = length / Mathf.Max(1, windowCount);
        float pillarZ = Mathf.Clamp(bayLen * 0.22f, 1.3f, 2.6f);
        for (int i = 0; i <= windowCount; i++)
        {
            float pSize = (i == 0 || i == windowCount) ? pillarZ * 0.6f : pillarZ;
            float pCenter = (i == 0) ? (zStart + pSize * 0.5f) : (i == windowCount) ? (zEnd - pSize * 0.5f) : (zStart + i * bayLen);
            CreateBox(group, $"Pillar_{i}", new Vector3(wallCenterX, sillY + winH * 0.5f, pCenter), new Vector3(wallThick, winH, pSize), matMahogany, 0, true);
        }

        for (int i = 0; i < windowCount; i++)
        {
            float wz = zStart + (i + 0.5f) * bayLen;
            float winW = bayLen - pillarZ;
            float frameX = wallX + sign * 0.12f;

            CreateBox(group, $"Mullion_V1_{i}", new Vector3(frameX, sillY + winH * 0.5f, wz - winW * 0.18f), new Vector3(0.12f, winH, 0.10f), matWindowFrame, 0, false);
            CreateBox(group, $"Mullion_V2_{i}", new Vector3(frameX, sillY + winH * 0.5f, wz + winW * 0.18f), new Vector3(0.12f, winH, 0.10f), matWindowFrame, 0, false);
            CreateBox(group, $"Mullion_H_{i}", new Vector3(frameX, sillY + winH * 0.55f, wz), new Vector3(0.10f, 0.09f, winW), matWindowFrame, 0, false);

            // Vintage cast-iron radiator under left windows
            if (isLeft)
                BuildRadiator(group, $"Radiator_{i}", new Vector3(wallX + 0.22f, floorY + 0.58f, wz));
        }
    }

    private static void BuildPartitionWallWithOpening(
        Transform parent, string name, float zPos, float totalWidth, float height,
        float openW, float openH, float wallThick, float floorY)
    {
        float sideW = Mathf.Max(0.4f, (totalWidth - openW) * 0.5f);
        float sideOffsetX = openW * 0.5f + sideW * 0.5f;

        CreateBox(parent, $"{name}_SideL", new Vector3(-sideOffsetX, floorY + height * 0.5f, zPos), new Vector3(sideW, height, wallThick), matMahogany, 0, true);
        CreateBox(parent, $"{name}_SideR", new Vector3(sideOffsetX, floorY + height * 0.5f, zPos), new Vector3(sideW, height, wallThick), matMahogany, 0, true);

        float headerH = Mathf.Max(0.2f, height - openH);
        CreateBox(parent, $"{name}_Header", new Vector3(0f, floorY + openH + headerH * 0.5f, zPos), new Vector3(openW + 0.4f, headerH, wallThick), matSagePlaster, 0, true);

        CreateBox(parent, $"{name}_FrameL", new Vector3(-openW * 0.5f, floorY + openH * 0.5f, zPos), new Vector3(0.24f, openH, wallThick + 0.12f), matSteelDark, 0, false);
        CreateBox(parent, $"{name}_FrameR", new Vector3(openW * 0.5f, floorY + openH * 0.5f, zPos), new Vector3(0.24f, openH, wallThick + 0.12f), matSteelDark, 0, false);
        CreateBox(parent, $"{name}_FrameTop", new Vector3(0f, floorY + openH, zPos), new Vector3(openW + 0.48f, 0.24f, wallThick + 0.12f), matSteelDark, 0, false);
    }

    private static void BuildElevatedPartitionWall(
        Transform parent, string name, float zPos, float totalWidth, float totalHeight,
        float openBottomY, float openW, float openH, float wallThick)
    {
        // Solid lower wall underneath the elevated doorway (Y = 0..openBottomY)
        CreateBox(parent, $"{name}_LowerSolid", new Vector3(0f, openBottomY * 0.5f, zPos), new Vector3(totalWidth + 1.2f, openBottomY, wallThick), matMahogany, 0, true);

        // Upper section with doorway opening (Y = openBottomY..totalHeight)
        BuildPartitionWallWithOpening(parent, name, zPos, totalWidth, totalHeight - openBottomY, openW, openH, wallThick, openBottomY);
    }

    private static void BuildWallRunPanel(
        Transform parent, string name, float innerFaceX, bool isLeftWall, float outerAnchorX,
        float zStart, float zEnd, float yBottom, float yTop)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);

        float thickness = 0.6f;
        float length = zEnd - zStart;
        float height = yTop - yBottom;
        float midZ = (zStart + zEnd) * 0.5f;
        float midY = (yBottom + yTop) * 0.5f;
        float centerX = isLeftWall ? (innerFaceX - thickness * 0.5f) : (innerFaceX + thickness * 0.5f);

        CreateBox(group, "RunnableSurface", new Vector3(centerX, midY, midZ), new Vector3(thickness, height, length), matWallRunPanel, WallLayer, true);

        float strutW = Mathf.Abs(outerAnchorX - centerX);
        if (strutW > 0.2f)
        {
            float strutX = (outerAnchorX + centerX) * 0.5f;
            CreateBox(group, "SupportTop", new Vector3(strutX, yTop - 0.3f, midZ), new Vector3(strutW, 0.4f, length - 0.5f), matSteelDark, 0, false);
            CreateBox(group, "SupportBot", new Vector3(strutX, yBottom + 0.3f, midZ), new Vector3(strutW, 0.4f, length - 0.5f), matSteelDark, 0, false);
        }

        float stripeX = isLeftWall ? (innerFaceX + 0.02f) : (innerFaceX - 0.02f);
        CreateBox(group, "SpeedStripe_Up", new Vector3(stripeX, yBottom + height * 0.62f, midZ), new Vector3(0.04f, 0.14f, length - 0.5f), matWallRunStripe, 0, false);
        CreateBox(group, "SpeedStripe_Lo", new Vector3(stripeX, yBottom + height * 0.34f, midZ), new Vector3(0.04f, 0.14f, length - 0.5f), matWallRunStripe, 0, false);
    }

    private static void BuildRadiator(Transform parent, string name, Vector3 pos)
    {
        Transform rad = new GameObject(name).transform;
        rad.SetParent(parent, false);
        rad.position = pos;
        for (int fin = -4; fin <= 4; fin++)
            CreateBox(rad, $"Fin_{fin}", new Vector3(0f, 0f, fin * 0.14f), new Vector3(0.22f, 0.78f, 0.07f), matRadiator, 0, false);
        CreateBox(rad, "TopPipe", new Vector3(0f, 0.30f, 0f), new Vector3(0.14f, 0.08f, 1.32f), matRadiator, 0, false);
        CreateBox(rad, "BotPipe", new Vector3(0f, -0.30f, 0f), new Vector3(0.14f, 0.08f, 1.32f), matRadiator, 0, false);
    }

    // =========================================================================
    // Props, Trash Clutter, Checkpoints, Time Orbs, Utilities
    // =========================================================================

    private static void PlaceProp(Transform parent, string fbxPath, string name, Vector3 pos, float yaw, bool addCollider, float tiltX = 0f)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (asset == null) return;

        GameObject wrapper = new GameObject(name);
        wrapper.transform.SetParent(parent, false);
        wrapper.transform.SetPositionAndRotation(pos, Quaternion.Euler(tiltX, yaw, 0f));

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.transform.SetParent(wrapper.transform, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = asset.transform.localRotation;
        go.transform.localScale = asset.transform.localScale;

        Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length > 0)
        {
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            float deltaY = pos.y - b.min.y;
            wrapper.transform.position += Vector3.up * deltaY;

            if (addCollider && wrapper.GetComponentInChildren<Collider>() == null)
            {
                Bounds localB = new Bounds(wrapper.transform.InverseTransformPoint(b.center + Vector3.up * deltaY), Vector3.zero);
                Vector3 min = b.min + Vector3.up * deltaY;
                Vector3 max = b.max + Vector3.up * deltaY;
                for (int ix = 0; ix < 2; ix++)
                    for (int iy = 0; iy < 2; iy++)
                        for (int iz = 0; iz < 2; iz++)
                            localB.Encapsulate(wrapper.transform.InverseTransformPoint(
                                new Vector3(ix == 0 ? min.x : max.x, iy == 0 ? min.y : max.y, iz == 0 ? min.z : max.z)));

                BoxCollider bc = wrapper.AddComponent<BoxCollider>();
                bc.center = localB.center;
                bc.size = localB.size;
            }
        }
    }

    private static void CacheTrashMeshes()
    {
        trashMeshes.Clear();
        trashSharedMat = null;
        foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(TrashFbxPath))
        {
            if (sub is Mesh m && !trashMeshes.ContainsKey(m.name))
                trashMeshes[m.name] = m;
            else if (sub is Material mat && trashSharedMat == null)
                trashSharedMat = mat;
        }
    }

    private static void PlaceTrashCluster(Transform parent, string name, Vector3 origin, int seed)
    {
        if (trashMeshes.Count == 0) return;

        Transform cluster = new GameObject(name).transform;
        cluster.SetParent(parent, false);
        cluster.position = origin;

        var rng = new System.Random(seed);
        string[] boxNames = { "CardboardBox_1", "CardboardBox_2", "CardboardBox_3", "CardboardBox_4" };
        string[] clutterNames = { "News_Stack", "Paper_1", "Paper_2", "TrashBag_1", "TrashBag_2", "Coffee_Cup", "Can_1" };

        int boxes = 2 + rng.Next(2);
        for (int i = 0; i < boxes; i++)
        {
            string meshName = boxNames[rng.Next(boxNames.Length)];
            if (!trashMeshes.TryGetValue(meshName, out Mesh m)) continue;
            Vector3 offset = new Vector3((float)(rng.NextDouble() * 1.4 - 0.7), i == 2 ? 0.42f : 0f, (float)(rng.NextDouble() * 1.4 - 0.7));
            SpawnTrashPiece(cluster, $"{meshName}_{i}", m, offset, (float)(rng.NextDouble() * 360.0), 1.15f);
        }

        int pieces = 3 + rng.Next(2);
        for (int i = 0; i < pieces; i++)
        {
            string meshName = clutterNames[rng.Next(clutterNames.Length)];
            if (!trashMeshes.TryGetValue(meshName, out Mesh m)) continue;
            Vector3 offset = new Vector3((float)(rng.NextDouble() * 2.0 - 1.0), 0.02f, (float)(rng.NextDouble() * 2.0 - 1.0));
            SpawnTrashPiece(cluster, $"{meshName}_{i}", m, offset, (float)(rng.NextDouble() * 360.0), 1.0f);
        }
    }

    private static void SpawnTrashPiece(Transform parent, string name, Mesh mesh, Vector3 localPos, float yaw, float scale)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(-90f, yaw, 0f);
        go.transform.localScale = Vector3.one * scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = trashSharedMat != null ? trashSharedMat : matMahogany;
    }

    private static void PlaceCheckpoint(Transform parent, string name, Vector3 pos)
    {
        GameObject cp = new GameObject(name);
        cp.transform.SetParent(parent, false);
        cp.transform.SetPositionAndRotation(pos, Quaternion.identity);
        BoxCollider col = cp.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(12f, 3.8f, 2.4f);
        cp.AddComponent<CheckpointTrigger>();
    }

    private static void PlaceTimeOrb(Transform parent, string name, Vector3 pos, float secondsBonus)
    {
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = name;
        orb.transform.SetParent(parent, false);
        orb.transform.position = pos;
        orb.transform.localScale = Vector3.one * 0.58f;
        orb.GetComponent<Renderer>().sharedMaterial = matTimeOrb;
        SphereCollider col = orb.GetComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 1.6f;

        TimeOrb comp = orb.AddComponent<TimeOrb>();
        SerializedObject so = new SerializedObject(comp);
        SerializedProperty bonusProp = so.FindProperty("secondsBonus");
        if (bonusProp != null) bonusProp.floatValue = secondsBonus;
        so.ApplyModifiedPropertiesWithoutUndo();

        AddPointLight(orb.transform, "OrbGlow", Vector3.zero, new Color(1f, 0.85f, 0.25f), 6f, 6f);
    }

    private static GameObject CreateBox(
        Transform parent, string name, Vector3 pos, Vector3 scale, Material mat,
        int layer, bool hasCollider, bool renderMesh = true)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.layer = layer;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;

        if (renderMesh && mat != null)
            go.GetComponent<Renderer>().sharedMaterial = mat;
        else if (!renderMesh)
        {
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(go.GetComponent<MeshFilter>());
        }

        if (!hasCollider)
            Object.DestroyImmediate(go.GetComponent<Collider>());

        return go;
    }

    private static void AddPointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }

    private static void AddLevel2ToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(s => s.path == ScenePath);
        int l1 = scenes.FindIndex(s => s.path == Level1Path);
        if (l1 >= 0) scenes.Insert(l1 + 1, new EditorBuildSettingsScene(ScenePath, true));
        else scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        if (slash <= 0) return;
        EnsureFolder(path.Substring(0, slash));
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }
}
