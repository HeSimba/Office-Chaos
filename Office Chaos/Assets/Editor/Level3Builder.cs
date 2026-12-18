using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Builds the redesigned closed-space Level 3 ("The Server Core & Data Tower"):
/// - Fully enclosed cool blue-hour twilight server complex (zero signs, zero floating void islands)
/// - Starts with M1911 + Auto Shotgun; AK-47 spotlighted on an Armory Pedestal in Zone 1
/// - Zone 1: Data Intake & AK-47 Armory (Z = -6..30, Y = 0)
/// - Zone 2: Stacked Server Racks & Slide / Wall-Run Corridor (Z = 30..78, Y = 0)
/// - Zone 3: Vertical Elevator Well & 3-Wall Zig-Zag Ascent (Z = 78..128, climbing Y = 0 -> Y = 6.0)
///           plus optional Shotgun Blast-Jump center pillar shortcut
/// - Zone 4: OVERSEER.EXE Mainframe Rotunda Boss Arena (Z = 128..186, Y = 6.0, 14m tall)
///           with blast-jump perimeter catwalks, 3-phase BossOverseer + MinionSpawner + BossShockwave,
///           RetroWindowsGUI Boss UI, and Level 4 Exit Portal revealed on defeat.
/// Run via: Tools -> Level 3 -> Build Complete Level 3 (or Tools -> Build Level 3)
/// </summary>
public static class Level3Builder
{
    public const string ScenePath = "Assets/Scenes/Level3.unity";
    private const string Level2Path = "Assets/Scenes/Level2.unity";
    private const string MaterialFolder = "Assets/Materials/Level3";

    private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    private const string GameUIPrefabPath = "Assets/Prefabs/GameUI.prefab";
    private const string PistolDefPath = "Assets/Baloglan/Weapons/Pistol.asset";
    private const string ShotgunDefPath = "Assets/Baloglan/Weapons/TripleShotgun.asset";
    private const string AssaultPickupPath = "Assets/Baloglan/Weapons/Pickups/AssaultRifle_Pickup.prefab";

    private const string BossUxmlPath = "Assets/UI/Level3BossUI.uxml";
    private const string PanelSettingsPath = "Assets/UI/GameUIPanelSettings.asset";
    private const string StartPortalPath = "Assets/Reversed Interactive/The Portal Collection/Prefabs/PortalOne.prefab";
    private const string ExitPortalPath = "Assets/Reversed Interactive/The Portal Collection/Prefabs/PortalTwo.prefab";
    private const string VolumeProfilePath = "Assets/Settings/DefaultVolumeProfile.asset";
    private const string TrashFbxPath = "Assets/Trash and Debris/Trash and Debris/TrashAndDebris.fbx";

    private const string RangedEnemyPath = "Assets/Baloglan/Enemy/Ranged/RangedCrystal.prefab";
    private const string TurretEnemyPath = "Assets/Baloglan/Enemy/Turret/CrystalTurret.prefab";
    private const string ExplodingDronePath = "Assets/Prefabs/ExplodingDrone.prefab";
    private const string EnemyLaserPath = "Assets/Baloglan/Enemy/Ranged/CrystalLaser.prefab";
    private const string TelegraphVfxPath = "Assets/Baloglan/Plugins/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Impacts/CFXR2 Ground Hit.prefab";
    private const string VanishVfxPath = "Assets/Baloglan/Plugins/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Electric/CFXR3 Hit Electric C (Air).prefab";
    private const string OrbParticleMatPath = "Assets/Baloglan/Weapons/Materials/MuzzleFlashAdditive.mat";

    // Office FBX paths
    private const string Desk1W = "Assets/OFFICE/desks/desk1_weathered.fbx";
    private const string Desk2W = "Assets/OFFICE/desks/desk2_weathered.fbx";
    private const string ConfDeskSq = "Assets/OFFICE/desks/conference_desk_squared.fbx";
    private const string CabLarge = "Assets/OFFICE/file_cabinets/file_cabinet_large.fbx";
    private const string CabLargest = "Assets/OFFICE/file_cabinets/file_cabinet_largest.fbx";
    private const string ChairBlack = "Assets/OFFICE/chairs/office_chair_black.fbx";
    private const string MonitorFbx = "Assets/OFFICE/computers/computer_monitor.fbx";
    private const string TowerFbx = "Assets/OFFICE/computers/computer_tower.fbx";
    private const string DividerBlue = "Assets/OFFICE/dividers/divider_black_blue.fbx";
    private const string DividerBlueLow = "Assets/OFFICE/dividers/divider_black_blue_low.fbx";
    private const string DeskLamp = "Assets/OFFICE/extras/circular_desklamp.fbx";
    private const string PaperStackLarge = "Assets/OFFICE/stationary/paper_stack_large.fbx";

    private const int GroundLayer = 3;
    private const int WallLayer = 6;

    // Materials
    private static Material matRaisedFloor;
    private static Material matFloorGridStrip;
    private static Material matWallSteel;
    private static Material matConcretePlaster;
    private static Material matCeiling;
    private static Material matCeilingLight;
    private static Material matServerRack;
    private static Material matServerLedCyan;
    private static Material matServerLedAmber;
    private static Material matWallRunPanel;
    private static Material matWallRunStripe;
    private static Material matBlastPad;
    private static Material matSlideBeam;
    private static Material matWindowFrame;
    private static Material matSteelDark;
    private static Material matTwilightSky;
    private static Material matOverseerCrimson;
    private static Material matTimeOrb;

    private static readonly Dictionary<string, Mesh> trashMeshes = new Dictionary<string, Mesh>();
    private static Material trashSharedMat;

    [MenuItem("Tools/Level 3/Build Complete Level 3")]
    [MenuItem("Tools/Build Level 3")]
    public static void BuildLevel3()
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

        // 1. Cool blue-hour twilight server interior lighting
        SetupLighting();

        // 2. Scene roots
        Transform gameplayRoot = new GameObject("Gameplay").transform;
        Transform z1Root = new GameObject("01_DataIntakeArmory").transform;
        Transform z2Root = new GameObject("02_ServerRackCorridor").transform;
        Transform z3Root = new GameObject("03_VerticalElevatorWell").transform;
        Transform z4Root = new GameObject("04_OverseerRotundaArena").transform;
        Transform enemiesRoot = new GameObject("Enemies").transform;

        // 3. Gameplay systems
        SetupGameplay(gameplayRoot);

        // 4. Build all 4 interconnected enclosed zones (Z = -6..186)
        BuildZone1_DataIntakeArmory(z1Root);
        BuildZone2_ServerRackCorridor(z2Root);
        BuildZone3_VerticalElevatorWell(z3Root);
        BuildZone4_OverseerRotunda(z4Root, enemiesRoot);

        // 5. Place 12 regular enemies across Zones 1-3 (paced for 10s kill timer)
        PlaceRegularEnemies(enemiesRoot, dronePrefab);

        // 6. Bake NavMesh across all walkable floors & Boss Arena
        BakeNavMesh(z1Root.gameObject);

        // 7. Save scene & ensure Build Settings order
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        UpdateBuildSettingsOrder();
        AssetDatabase.SaveAssets();

        Debug.Log($"[Level3Builder] Built enclosed blue-hour Server Core Level 3 at {ScenePath}");
    }

    // =========================================================================
    // Materials (Cool Blue-Hour Twilight & Data Tower Palette)
    // =========================================================================

    private static void InitMaterials()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? lit;

        matRaisedFloor = MakeMat("L3_RaisedFloor", lit, new Color(0.17f, 0.21f, 0.26f), 0.18f, 0.42f);
        matFloorGridStrip = MakeMat("L3_FloorGridStrip", lit, new Color(0.12f, 0.72f, 0.88f), 0.1f, 0.55f, new Color(0.14f, 0.80f, 1.0f) * 1.4f);
        matWallSteel = MakeMat("L3_WallSteel", lit, new Color(0.20f, 0.25f, 0.32f), 0.30f, 0.44f);
        matConcretePlaster = MakeMat("L3_ConcretePlaster", lit, new Color(0.58f, 0.64f, 0.72f), 0.0f, 0.18f);
        matCeiling = MakeMat("L3_Ceiling", lit, new Color(0.15f, 0.19f, 0.25f), 0.12f, 0.22f);
        matCeilingLight = MakeMat("L3_CeilingLight", unlit, new Color(0.84f, 0.94f, 1.0f), 0f, 0f, new Color(0.84f, 0.94f, 1.0f) * 2.0f);
        matServerRack = MakeMat("L3_ServerRack", lit, new Color(0.11f, 0.14f, 0.18f), 0.48f, 0.52f);
        matServerLedCyan = MakeMat("L3_ServerLedCyan", unlit, new Color(0.08f, 0.88f, 1.0f), 0f, 0f, new Color(0.08f, 0.88f, 1.0f) * 2.6f);
        matServerLedAmber = MakeMat("L3_ServerLedAmber", unlit, new Color(1.0f, 0.64f, 0.16f), 0f, 0f, new Color(1.0f, 0.64f, 0.16f) * 2.3f);
        matWallRunPanel = MakeMat("L3_WallRunPanel", lit, new Color(0.16f, 0.36f, 0.56f), 0.28f, 0.52f);
        matWallRunStripe = MakeMat("L3_WallRunStripe", unlit, new Color(0.16f, 0.95f, 1.0f), 0f, 0f, new Color(0.16f, 0.95f, 1.0f) * 2.8f);
        matBlastPad = MakeMat("L3_BlastPad", unlit, new Color(1.0f, 0.54f, 0.12f), 0f, 0f, new Color(1.0f, 0.54f, 0.12f) * 2.6f);
        matSlideBeam = MakeMat("L3_SlideBeam", lit, new Color(0.86f, 0.60f, 0.14f), 0.22f, 0.38f);
        matWindowFrame = MakeMat("L3_WindowFrame", lit, new Color(0.12f, 0.15f, 0.20f), 0.45f, 0.48f);
        matSteelDark = MakeMat("L3_SteelDark", lit, new Color(0.18f, 0.21f, 0.26f), 0.55f, 0.50f);
        matTwilightSky = MakeMat("L3_TwilightSky", unlit, new Color(0.38f, 0.58f, 0.88f), 0f, 0f, new Color(0.45f, 0.68f, 1.0f) * 1.45f);
        matOverseerCrimson = MakeMat("L3_OverseerCrimson", unlit, new Color(1.0f, 0.18f, 0.16f), 0f, 0f, new Color(1.0f, 0.18f, 0.16f) * 3.0f);
        matTimeOrb = MakeMat("L3_TimeOrb", unlit, new Color(1.0f, 0.82f, 0.22f), 0f, 0f, new Color(1.0f, 0.82f, 0.22f) * 2.4f);
    }

    private static Material MakeMat(string name, Shader shader, Color baseCol, float metallic, float smoothness, Color? emission = null)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        else
        {
            m.shader = shader;
        }

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
        if (m.HasProperty("_Color")) m.SetColor("_Color", baseCol);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (emission.HasValue && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
        }

        EditorUtility.SetDirty(m);
        return m;
    }

    // =========================================================================
    // Lighting (Cool Blue-Hour Twilight & Crisp Server Illumination)
    // =========================================================================

    private static void SetupLighting()
    {
        Transform lightRoot = new GameObject("Lighting").transform;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.42f, 0.56f, 0.78f);
        RenderSettings.ambientEquatorColor = new Color(0.32f, 0.40f, 0.52f);
        RenderSettings.ambientGroundColor = new Color(0.18f, 0.22f, 0.28f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.14f, 0.20f, 0.30f);
        RenderSettings.fogStartDistance = 60f;
        RenderSettings.fogEndDistance = 175f;

        GameObject sunGo = new GameObject("Twilight_DirectionalLight");
        sunGo.transform.SetParent(lightRoot, false);
        sunGo.transform.rotation = Quaternion.Euler(34f, 48f, 0f);
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(0.76f, 0.87f, 1.0f);
        sun.intensity = 1.65f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.62f;

        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
        if (profile != null)
        {
            GameObject volGo = new GameObject("Global Volume");
            volGo.transform.SetParent(lightRoot, false);
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.profile = profile;
        }
    }

    // =========================================================================
    // Gameplay Systems (Player w/ M1911 + Auto Shotgun, GameUI, Checkpoints)
    // =========================================================================

    private static void SetupGameplay(Transform root)
    {
        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (playerPrefab != null)
        {
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.SetParent(root, false);
            player.transform.SetPositionAndRotation(new Vector3(0f, 1.05f, -2.0f), Quaternion.identity);
            player.tag = "Player";

            if (player.GetComponent<Health>() == null) player.AddComponent<Health>();
            if (player.GetComponent<PlayerSlow>() == null) player.AddComponent<PlayerSlow>();
            if (player.GetComponent<PlayerHitReceiver>() == null) player.AddComponent<PlayerHitReceiver>();

            // Start Level 3 with M1911 + Auto Shotgun; AK-47 is spotlighted on Zone 1 pedestal
            WeaponController wc = player.GetComponentInChildren<WeaponController>();
            WeaponDefinition pistolDef = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(PistolDefPath);
            WeaponDefinition shotgunDef = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(ShotgunDefPath);
            if (wc != null && pistolDef != null)
            {
                SerializedObject soWc = new SerializedObject(wc);
                SerializedProperty loadoutProp = soWc.FindProperty("loadout");
                if (loadoutProp != null)
                {
                    if (shotgunDef != null)
                    {
                        loadoutProp.arraySize = 2;
                        loadoutProp.GetArrayElementAtIndex(0).objectReferenceValue = pistolDef;
                        loadoutProp.GetArrayElementAtIndex(1).objectReferenceValue = shotgunDef;
                    }
                    else
                    {
                        loadoutProp.arraySize = 1;
                        loadoutProp.GetArrayElementAtIndex(0).objectReferenceValue = pistolDef;
                    }
                }
                soWc.ApplyModifiedPropertiesWithoutUndo();
            }

            Camera cam = player.GetComponentInChildren<Camera>();
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.14f, 0.22f, 0.36f, 1f);
                if (cam.GetComponent<PlayerActivityMonitor>() == null)
                    cam.gameObject.AddComponent<PlayerActivityMonitor>();
            }
        }

        GameObject uiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameUIPrefabPath);
        if (uiPrefab != null)
        {
            GameObject ui = (GameObject)PrefabUtility.InstantiatePrefab(uiPrefab);
            ui.transform.SetParent(root, false);

            TimeManager tm = ui.GetComponent<TimeManager>() ?? ui.AddComponent<TimeManager>();
            tm.startTime = 85f;
            tm.maxTime = 115f;
            tm.drainRate = 0.85f;
            tm.isRunning = true;
            tm.stillTimeLimit = 4f;
            tm.killTimeLimit = 10f;
        }

        GameObject cpMgr = new GameObject("CheckpointManager");
        cpMgr.transform.SetParent(root, false);
        cpMgr.AddComponent<CheckpointManager>();
    }

    // =========================================================================
    // ZONE 1: Data Intake & AK-47 Armory (Z = -6..30, W = 16m, H = 5.4m, Y = 0)
    // =========================================================================

    private static void BuildZone1_DataIntakeArmory(Transform parent)
    {
        float zStart = -6f, zEnd = 30f, width = 16f, floorY = 0f, ceilY = 5.4f;
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;

        // Floor + cyan center guide strip + ceiling + back wall
        CreateBox(parent, "Z1_Floor", new Vector3(0f, floorY - 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matRaisedFloor, GroundLayer, true);
        CreateBox(parent, "Z1_FloorGuideL", new Vector3(-1.35f, floorY + 0.015f, midZ + 1f), new Vector3(0.08f, 0.03f, length - 4f), matFloorGridStrip, 0, false);
        CreateBox(parent, "Z1_FloorGuideR", new Vector3(1.35f, floorY + 0.015f, midZ + 1f), new Vector3(0.08f, 0.03f, length - 4f), matFloorGridStrip, 0, false);
        CreateBox(parent, "Z1_Ceiling", new Vector3(0f, ceilY + 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matCeiling, 0, true);
        CreateBox(parent, "Z1_BackWall", new Vector3(0f, floorY + (ceilY - floorY) * 0.5f, zStart - 0.3f), new Vector3(width + 1.2f, ceilY - floorY, 0.6f), matWallSteel, 0, true);

        // Left wall: Tall blue-hour twilight clerestory windows
        BuildWindowedSideWall(parent, "Z1_LeftWindows", zStart, zEnd, -width * 0.5f, floorY, ceilY, 3, isLeft: true);
        // Right wall: Steel paneled wall with embedded glowing server rack alcoves
        BuildPaneledSideWall(parent, "Z1_RightWall", zStart, zEnd, width * 0.5f, floorY, ceilY, isLeft: false);

        for (float rz = 2f; rz <= 26f; rz += 6.0f)
            BuildServerRackUnit(parent, $"Z1_WallRack_{rz:0}", new Vector3(width * 0.5f - 0.85f, floorY, rz), 180f, cyanLeds: ((int)rz % 12 == 0));

        // Partition wall into Zone 2 (Z = 30) with wide 6.4m x 4.0m doorway
        BuildPartitionWallWithOpening(parent, "Z1_Z2_Partition", zEnd, width, ceilY - floorY, 6.4f, 4.0f, 0.6f, floorY);

        // Ceiling strip lights
        for (float lz = -1f; lz <= 26f; lz += 6.5f)
        {
            CreateBox(parent, $"Z1_CeilLight_{lz:0}", new Vector3(0f, ceilY - 0.06f, lz), new Vector3(3.6f, 0.12f, 0.32f), matCeilingLight, 0, false);
            AddPointLight(parent, $"Z1_Light_{lz:0}", new Vector3(0f, ceilY - 0.7f, lz), new Color(0.84f, 0.93f, 1.0f), 11f, 18f);
        }

        // Entry Portal at Z = -4.4 (rotated 90° Y so ring faces +Z)
        GameObject startPortal = AssetDatabase.LoadAssetAtPath<GameObject>(StartPortalPath);
        if (startPortal != null)
        {
            GameObject pInst = (GameObject)PrefabUtility.InstantiatePrefab(startPortal);
            pInst.name = "StartPortal_Visual";
            pInst.transform.SetParent(parent, false);
            pInst.transform.SetPositionAndRotation(new Vector3(0f, floorY, -4.4f), Quaternion.Euler(0f, 90f, 0f));
        }

        // AK-47 Armory Pedestal right ahead at (0, 0, 5.5)
        Transform ped = new GameObject("AK47_ArmoryPedestal").transform;
        ped.SetParent(parent, false);
        CreateBox(ped, "PedestalBase", new Vector3(0f, 0.42f, 5.5f), new Vector3(2.4f, 0.84f, 1.35f), matServerRack, 0, true);
        CreateBox(ped, "PedestalGlowTrim", new Vector3(0f, 0.86f, 5.5f), new Vector3(2.48f, 0.06f, 1.42f), matServerLedCyan, 0, false);
        AddPointLight(ped, "AK47_Spotlight", new Vector3(0f, 2.5f, 5.5f), new Color(0.45f, 0.92f, 1.0f), 12f, 9f);

        GameObject akPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssaultPickupPath);
        if (akPrefab != null)
        {
            GameObject ak = (GameObject)PrefabUtility.InstantiatePrefab(akPrefab);
            ak.name = "AK47_Pickup";
            ak.transform.SetParent(ped, false);
            ak.transform.SetPositionAndRotation(new Vector3(0f, 1.18f, 5.5f), Quaternion.Euler(0f, 90f, 0f));
        }

        // Tactical security desks, monitors & clutter
        PlaceProp(parent, Desk1W, "Z1_Desk_L1", new Vector3(-5.2f, floorY, 10.5f), 90f, true);
        PlaceProp(parent, MonitorFbx, "Z1_Mon_L1", new Vector3(-5.0f, floorY + 0.78f, 10.5f), 90f, false);
        PlaceProp(parent, ChairBlack, "Z1_Chair_L1", new Vector3(-3.8f, floorY, 10.8f), 255f, false);

        PlaceProp(parent, Desk2W, "Z1_Desk_R1", new Vector3(4.6f, floorY, 14.5f), 270f, true);
        PlaceProp(parent, TowerFbx, "Z1_Tower_R1", new Vector3(4.8f, floorY + 0.78f, 14.1f), 260f, false);
        PlaceProp(parent, DividerBlueLow, "Z1_Cover_MidL", new Vector3(-2.8f, floorY, 19.5f), 0f, true);
        PlaceProp(parent, DividerBlueLow, "Z1_Cover_MidR", new Vector3(3.4f, floorY, 23.0f), 0f, true);
        PlaceProp(parent, CabLarge, "Z1_Cab_L2", new Vector3(-6.4f, floorY, 25.0f), 90f, true);

        PlaceTrashCluster(parent, "Z1_Clutter_1", new Vector3(-6.0f, floorY, 4.0f), 301);
        PlaceTrashCluster(parent, "Z1_Clutter_2", new Vector3(5.8f, floorY, 21.0f), 302);
    }

    // =========================================================================
    // ZONE 2: Stacked Server Racks & Slide / Wall-Run Corridor (Z = 30..78, W = 18m)
    // =========================================================================

    private static void BuildZone2_ServerRackCorridor(Transform parent)
    {
        float zStart = 30f, zEnd = 78f, width = 18f, floorY = 0f, ceilY = 6.2f;
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;

        // Floor, ceiling, side walls (with upper twilight clerestory windows)
        CreateBox(parent, "Z2_Floor", new Vector3(0f, floorY - 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matRaisedFloor, GroundLayer, true);
        CreateBox(parent, "Z2_CenterGuide", new Vector3(0f, floorY + 0.015f, midZ), new Vector3(0.24f, 0.03f, length - 2f), matFloorGridStrip, 0, false);
        CreateBox(parent, "Z2_Ceiling", new Vector3(0f, ceilY + 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matCeiling, 0, true);

        BuildClerestorySideWall(parent, "Z2_LeftWall", zStart, zEnd, -width * 0.5f, floorY, ceilY, 4, isLeft: true);
        BuildClerestorySideWall(parent, "Z2_RightWall", zStart, zEnd, width * 0.5f, floorY, ceilY, 4, isLeft: false);

        // Partition wall into Zone 3 Elevator Well (Z = 78) with wide 7.4m x 4.4m doorway
        BuildPartitionWallWithOpening(parent, "Z2_Z3_Partition", zEnd, width, ceilY - floorY, 7.4f, 4.4f, 0.6f, floorY);

        // Checkpoint 1 at Zone 2 entry
        CreateCheckpoint(parent, "Checkpoint_1_ServerHall", new Vector3(0f, floorY, 32.5f), 5f);

        // Twin server rack rows flanking the center slide lane (leaving gaps for cross-lane movement)
        float[] rackZs = { 36.0f, 40.5f, 48.0f, 52.5f, 59.5f, 67.0f, 71.5f };
        for (int i = 0; i < rackZs.Length; i++)
        {
            float rz = rackZs[i];
            BuildServerRackUnit(parent, $"Z2_Rack_L_{i}", new Vector3(-4.6f, floorY, rz), 0f, cyanLeds: i % 2 == 0);
            BuildServerRackUnit(parent, $"Z2_Rack_R_{i}", new Vector3(4.6f, floorY, rz), 180f, cyanLeds: i % 2 == 1);
        }

        // Two Collapsed Cable-Tray Slide Obstacles in center lane (1.38m bottom clearance + golden TimeOrb!)
        BuildSlideObstacle(parent, "Z2_SlideObstacle_1", 44.2f, 7.4f, floorY);
        PlaceTimeOrb(parent, "Z2_Orb_Slide1", new Vector3(0f, floorY + 0.78f, 44.2f), 2.5f);

        BuildSlideObstacle(parent, "Z2_SlideObstacle_2", 62.5f, 7.4f, floorY);
        PlaceTimeOrb(parent, "Z2_Orb_Slide2", new Vector3(0f, floorY + 0.78f, 62.5f), 2.5f);

        // Flank Wall-Run Bypass Panels (Layer 6: Wall) along outer corridors!
        BuildWallRunPanel(parent, "Z2_WallRun_LeftFlank", -8.35f, isLeftWall: true, outerAnchorX: -width * 0.5f, zStart: 36.5f, zEnd: 54.5f, yBottom: 0.6f, yTop: 4.2f);
        BuildWallRunPanel(parent, "Z2_WallRun_RightFlank", 8.35f, isLeftWall: false, outerAnchorX: width * 0.5f, zStart: 51.5f, zEnd: 69.5f, yBottom: 0.6f, yTop: 4.2f);

        // Ceiling strip lights + cool illumination
        for (float lz = 34f; lz <= 74f; lz += 8.0f)
        {
            CreateBox(parent, $"Z2_CeilLight_{lz:0}", new Vector3(0f, ceilY - 0.06f, lz), new Vector3(4.6f, 0.12f, 0.34f), matCeilingLight, 0, false);
            AddPointLight(parent, $"Z2_LightC_{lz:0}", new Vector3(0f, ceilY - 0.8f, lz), new Color(0.80f, 0.92f, 1.0f), 13f, 20f);
        }

        // Office cover & cable clutter
        PlaceProp(parent, DividerBlueLow, "Z2_Cover_1", new Vector3(-1.8f, floorY, 53.5f), 0f, true);
        PlaceProp(parent, DividerBlueLow, "Z2_Cover_2", new Vector3(1.8f, floorY, 70.0f), 0f, true);
        PlaceTrashCluster(parent, "Z2_Clutter_1", new Vector3(-7.4f, floorY, 33.5f), 305);
        PlaceTrashCluster(parent, "Z2_Clutter_2", new Vector3(7.4f, floorY, 47.0f), 306);
        PlaceTrashCluster(parent, "Z2_Clutter_3", new Vector3(-7.4f, floorY, 68.5f), 307);
    }

    // =========================================================================
    // ZONE 3: Vertical Elevator Well & 3-Wall Zig-Zag Ascent (Z = 78..128, Y = 0 -> 6.0)
    // =========================================================================

    private static void BuildZone3_VerticalElevatorWell(Transform parent)
    {
        float zStart = 78f, zEnd = 128f, width = 18f, baseFloorY = 0f, upperFloorY = 6.0f, pitFloorY = -7.5f, ceilY = 14.4f;
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;

        // Outer Shaft Enclosure (100% closed vertical data tower shaft)
        CreateBox(parent, "Z3_PitFloor", new Vector3(0f, pitFloorY - 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matCeiling, 0, true);
        CreateBox(parent, "Z3_CeilingL", new Vector3(-5.8f, ceilY + 0.25f, midZ), new Vector3(7.2f, 0.5f, length + 0.5f), matCeiling, 0, true);
        CreateBox(parent, "Z3_CeilingR", new Vector3(5.8f, ceilY + 0.25f, midZ), new Vector3(7.2f, 0.5f, length + 0.5f), matCeiling, 0, true);

        // Glowing blue-hour overhead skylight running the full length of the Elevator Well
        GameObject skyTop = CreateBox(parent, "Z3_SkylightBackdrop", new Vector3(0f, ceilY + 1.2f, midZ), new Vector3(5.2f, 0.1f, length), matTwilightSky, 0, false);
        skyTop.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        for (float bz = zStart + 5f; bz < zEnd; bz += 8.0f)
            CreateBox(parent, $"Z3_SkylightBeam_{bz:0}", new Vector3(0f, ceilY, bz), new Vector3(5.2f, 0.35f, 0.4f), matWindowFrame, 0, false);

        // Left & Right tall shaft walls with high blue-hour twilight windows (Y = 0..14.4)
        BuildWindowedSideWall(parent, "Z3_LeftShaftWall", zStart, zEnd, -width * 0.5f, pitFloorY, ceilY, 4, isLeft: true, sillOffset: 9.2f);
        BuildWindowedSideWall(parent, "Z3_RightShaftWall", zStart, zEnd, width * 0.5f, pitFloorY, ceilY, 4, isLeft: false, sillOffset: 9.2f);

        // Entry Deck (Z = 78..89.5, Y = 0)
        CreateBox(parent, "Z3_EntryDeck", new Vector3(0f, baseFloorY - 0.25f, 83.75f), new Vector3(width + 0.4f, 0.5f, 11.5f), matRaisedFloor, GroundLayer, true);
        CreateBox(parent, "Z3_EntryEdgeGlow", new Vector3(0f, baseFloorY + 0.02f, 89.3f), new Vector3(11.0f, 0.05f, 0.25f), matWallRunStripe, 0, false);

        // Checkpoint 2 on Entry Deck (respawns safely before the 3-wall climb!)
        CreateCheckpoint(parent, "Checkpoint_2_ElevatorWell", new Vector3(0f, baseFloorY, 81.2f), 5f);

        // Optional Shotgun Blast-Jump Shortcut: glowing amber pad on Entry Deck -> Center Steel Pillar at Y=3.0 -> Upper Deck Y=6.0
        CreateBox(parent, "Z3_BlastPad_Lower", new Vector3(0f, baseFloorY + 0.04f, 87.2f), new Vector3(2.8f, 0.08f, 2.4f), matBlastPad, GroundLayer, true);
        AddPointLight(parent, "Z3_BlastPad_Light1", new Vector3(0f, baseFloorY + 0.9f, 87.2f), new Color(1.0f, 0.56f, 0.16f), 8f, 7f);

        // Center Steel Mid-Shaft Pillar Platform (X = -1.6..+1.6, well clear of X = ±3.4 wall-run walls!)
        CreateBox(parent, "Z3_MidPillarDeck", new Vector3(0f, 2.85f, 102.5f), new Vector3(3.2f, 0.35f, 4.0f), matRaisedFloor, GroundLayer, true);
        CreateBox(parent, "Z3_MidPillarColumn", new Vector3(0f, (2.7f + pitFloorY) * 0.5f, 102.5f), new Vector3(1.1f, 2.7f - pitFloorY, 1.1f), matSteelDark, 0, true);
        CreateBox(parent, "Z3_BlastPad_Mid", new Vector3(0f, 3.06f, 103.1f), new Vector3(2.4f, 0.08f, 2.2f), matBlastPad, GroundLayer, true);
        AddPointLight(parent, "Z3_BlastPad_Light2", new Vector3(0f, 3.9f, 103.1f), new Color(1.0f, 0.56f, 0.16f), 8f, 7f);

        // MAIN ROUTE: 3-Wall Zig-Zag Vertical Ascent (Left -> Right -> Left, Layer 6: Wall, X = ±3.4, 3.5m Z-overlap!)
        // Wall 1 (Left): Z = 89.0..101.0, Y = 0.2..5.4
        BuildWallRunPanel(parent, "Z3_AscentWall1_Left", -3.4f, isLeftWall: true, outerAnchorX: -width * 0.5f, zStart: 89.0f, zEnd: 101.0f, yBottom: 0.2f, yTop: 5.4f);
        // Wall 2 (Right): Z = 97.5..109.5, Y = 2.0..7.4
        BuildWallRunPanel(parent, "Z3_AscentWall2_Right", 3.4f, isLeftWall: false, outerAnchorX: width * 0.5f, zStart: 97.5f, zEnd: 109.5f, yBottom: 2.0f, yTop: 7.4f);
        // Wall 3 (Left): Z = 106.0..118.0, Y = 3.8..9.4
        BuildWallRunPanel(parent, "Z3_AscentWall3_Left", -3.4f, isLeftWall: true, outerAnchorX: -width * 0.5f, zStart: 106.0f, zEnd: 118.0f, yBottom: 3.8f, yTop: 9.4f);

        // Floating Time Orbs guiding the zig-zag arc
        PlaceTimeOrb(parent, "Z3_Orb_Wall1", new Vector3(-2.1f, 2.2f, 95.0f), 2.5f);
        PlaceTimeOrb(parent, "Z3_Orb_Wall2", new Vector3(2.1f, 4.3f, 103.5f), 2.5f);
        PlaceTimeOrb(parent, "Z3_Orb_Wall3", new Vector3(-2.1f, 6.4f, 112.0f), 2.5f);

        // Upper Landing Deck (Z = 116.5..128.0, Y = 6.0m) with structural support columns down to pit
        CreateBox(parent, "Z3_UpperDeck", new Vector3(0f, upperFloorY - 0.25f, 122.25f), new Vector3(width + 0.4f, 0.5f, 11.5f), matRaisedFloor, GroundLayer, true);
        CreateBox(parent, "Z3_UpperEdgeGlow", new Vector3(0f, upperFloorY + 0.02f, 116.7f), new Vector3(11.0f, 0.05f, 0.25f), matWallRunStripe, 0, false);
        CreateBox(parent, "Z3_UpperSupportL", new Vector3(-6.2f, (upperFloorY + pitFloorY) * 0.5f, 117.6f), new Vector3(0.9f, upperFloorY - pitFloorY, 0.9f), matSteelDark, 0, true);
        CreateBox(parent, "Z3_UpperSupportR", new Vector3(6.2f, (upperFloorY + pitFloorY) * 0.5f, 117.6f), new Vector3(0.9f, upperFloorY - pitFloorY, 0.9f), matSteelDark, 0, true);

        // Partition wall into Zone 4 Boss Rotunda (Z = 128, solid under Y = 6.0, grand 8.0m x 5.2m doorway above)
        BuildElevatedPartitionWall(parent, "Z3_Z4_Partition", zEnd, width, pitFloorY, ceilY, upperFloorY, 8.0f, 5.2f, 0.7f);

        // KillZone in shaft pit -> fades & respawns at Checkpoint 2 without resetting timer
        GameObject kz = new GameObject("Z3_ShaftKillZone");
        kz.transform.SetParent(parent, false);
        kz.transform.position = new Vector3(0f, -5.2f, 103.0f);
        BoxCollider kzCol = kz.AddComponent<BoxCollider>();
        kzCol.isTrigger = true;
        kzCol.size = new Vector3(width, 3.0f, 34f);
        kz.AddComponent<Level3KillZone>();

        // Shaft ambient + dramatic upward cyan pit uplights
        AddPointLight(parent, "Z3_Light_Entry", new Vector3(0f, 5.0f, 84.0f), new Color(0.82f, 0.92f, 1.0f), 14f, 22f);
        AddPointLight(parent, "Z3_Light_Mid1", new Vector3(0f, 7.0f, 96.0f), new Color(0.62f, 0.86f, 1.0f), 16f, 24f);
        AddPointLight(parent, "Z3_Light_Mid2", new Vector3(0f, 9.5f, 109.0f), new Color(0.62f, 0.86f, 1.0f), 16f, 24f);
        AddPointLight(parent, "Z3_Light_Upper", new Vector3(0f, 11.2f, 122.0f), new Color(0.84f, 0.93f, 1.0f), 14f, 22f);
        AddPointLight(parent, "Z3_PitGlow", new Vector3(0f, -4.5f, 103.0f), new Color(0.10f, 0.55f, 0.95f), 16f, 26f);

        // Props on Entry & Upper decks
        BuildServerRackUnit(parent, "Z3_EntryRackL", new Vector3(-7.5f, baseFloorY, 83.5f), 0f, cyanLeds: true);
        BuildServerRackUnit(parent, "Z3_EntryRackR", new Vector3(7.5f, baseFloorY, 83.5f), 180f, cyanLeds: false);
        BuildServerRackUnit(parent, "Z3_UpperRackL", new Vector3(-7.4f, upperFloorY, 122.0f), 0f, cyanLeds: true);
        BuildServerRackUnit(parent, "Z3_UpperRackR", new Vector3(7.4f, upperFloorY, 122.0f), 180f, cyanLeds: true);
        PlaceProp(parent, DividerBlueLow, "Z3_UpperCover", new Vector3(-2.6f, upperFloorY, 120.5f), 0f, true);
    }

    // =========================================================================
    // ZONE 4: OVERSEER.EXE Mainframe Rotunda Boss Arena (Z = 128..186, W = 36m, Y = 6.0)
    // =========================================================================

    private static void BuildZone4_OverseerRotunda(Transform parent, Transform enemiesRoot)
    {
        float zStart = 128f, zEnd = 186f, width = 36f, floorY = 6.0f, ceilY = 20.0f;
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;
        Vector3 arenaCenter = new Vector3(0f, floorY, 158.0f);

        // Main arena floor, ceiling with central twilight skylight, front wing walls, rear wall
        CreateBox(parent, "Z4_Floor", new Vector3(0f, floorY - 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matRaisedFloor, GroundLayer, true);
        CreateBox(parent, "Z4_CeilingL", new Vector3(-11.5f, ceilY + 0.25f, midZ), new Vector3(14.5f, 0.5f, length + 0.5f), matCeiling, 0, true);
        CreateBox(parent, "Z4_CeilingR", new Vector3(11.5f, ceilY + 0.25f, midZ), new Vector3(14.5f, 0.5f, length + 0.5f), matCeiling, 0, true);
        CreateBox(parent, "Z4_CeilingFront", new Vector3(0f, ceilY + 0.25f, zStart + 4.5f), new Vector3(10.0f, 0.5f, 9.0f), matCeiling, 0, true);
        CreateBox(parent, "Z4_CeilingRear", new Vector3(0f, ceilY + 0.25f, zEnd - 4.5f), new Vector3(10.0f, 0.5f, 9.0f), matCeiling, 0, true);

        GameObject skyRotunda = CreateBox(parent, "Z4_SkylightBackdrop", new Vector3(0f, ceilY + 1.4f, midZ), new Vector3(10.0f, 0.1f, length - 18f), matTwilightSky, 0, false);
        skyRotunda.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        for (float bz = zStart + 12f; bz <= zEnd - 12f; bz += 8.0f)
            CreateBox(parent, $"Z4_SkyTruss_{bz:0}", new Vector3(0f, ceilY, bz), new Vector3(10.2f, 0.45f, 0.45f), matWindowFrame, 0, false);

        // Front side wings sealing the width jump from Zone 3 (18m -> 36m) at Z = 128
        CreateBox(parent, "Z4_FrontWingL", new Vector3(-13.5f, floorY + (ceilY - floorY) * 0.5f, zStart), new Vector3(9.6f, ceilY - floorY, 0.7f), matWallSteel, 0, true);
        CreateBox(parent, "Z4_FrontWingR", new Vector3(13.5f, floorY + (ceilY - floorY) * 0.5f, zStart), new Vector3(9.6f, ceilY - floorY, 0.7f), matWallSteel, 0, true);

        // Rear wall at Z = 186 with central mainframe monolith facade
        CreateBox(parent, "Z4_RearWall", new Vector3(0f, floorY + (ceilY - floorY) * 0.5f, zEnd + 0.35f), new Vector3(width + 1.2f, ceilY - floorY, 0.7f), matWallSteel, 0, true);

        // Tall windowed left & right rotunda walls (blue-hour twilight streaming in)
        BuildWindowedSideWall(parent, "Z4_LeftWindows", zStart, zEnd, -width * 0.5f, floorY, ceilY, 5, isLeft: true, sillOffset: 3.4f);
        BuildWindowedSideWall(parent, "Z4_RightWindows", zStart, zEnd, width * 0.5f, floorY, ceilY, 5, isLeft: false, sillOffset: 3.4f);

        // Octagonal ring of 8 towering illuminated mainframe columns (clear of elevated catwalks)
        for (int i = 0; i < 8; i++)
        {
            float ang = (i * 45f + 22.5f) * Mathf.Deg2Rad;
            Vector3 cPos = new Vector3(Mathf.Cos(ang) * 12.0f, floorY + (ceilY - floorY) * 0.5f, arenaCenter.z + Mathf.Sin(ang) * 18.0f);
            CreateBox(parent, $"Z4_Column_{i}", cPos, new Vector3(1.05f, ceilY - floorY, 1.05f), matSteelDark, 0, true);
            CreateBox(parent, $"Z4_ColumnStrip_{i}", cPos + new Vector3(-Mathf.Cos(ang) * 0.56f, 0f, -Mathf.Sin(ang) * 0.56f), new Vector3(0.14f, ceilY - floorY - 2f, 0.14f), matServerLedCyan, 0, false);
        }

        // Glowing arena floor perimeter ring (visual boundary guide)
        CreateBox(parent, "Z4_FloorGuideL", new Vector3(-9.5f, floorY + 0.015f, arenaCenter.z), new Vector3(0.16f, 0.03f, 34f), matFloorGridStrip, 0, false);
        CreateBox(parent, "Z4_FloorGuideR", new Vector3(9.5f, floorY + 0.015f, arenaCenter.z), new Vector3(0.16f, 0.03f, 34f), matFloorGridStrip, 0, false);

        // Blast-Jumpable Left & Right Elevated Catwalks (Y = 9.8m — dodge BossShockwave & fire down!)
        float catY = floorY + 3.8f;
        BuildElevatedCatwalk(parent, "Z4_Catwalk_L", -15.4f, catY, floorY, 141f, 173f, 3.6f, isLeft: true);
        BuildElevatedCatwalk(parent, "Z4_Catwalk_R", 15.4f, catY, floorY, 141f, 173f, 3.6f, isLeft: false);

        // Glowing amber Blast-Jump Pads below both catwalks (completely clear of columns)
        float[] padZs = { 143.5f, 158.0f };
        for (int i = 0; i < padZs.Length; i++)
        {
            CreateBox(parent, $"Z4_BlastPad_L{i}", new Vector3(-11.8f, floorY + 0.04f, padZs[i]), new Vector3(2.5f, 0.08f, 2.5f), matBlastPad, GroundLayer, true);
            CreateBox(parent, $"Z4_BlastPad_R{i}", new Vector3(11.8f, floorY + 0.04f, padZs[i]), new Vector3(2.5f, 0.08f, 2.5f), matBlastPad, GroundLayer, true);
        }

        // Tactical low server cover clusters around the floor
        Vector3[] coverPos =
        {
            new Vector3(-6.2f, floorY, 145.5f),
            new Vector3(6.2f, floorY, 145.5f),
            new Vector3(-7.0f, floorY, 160.5f),
            new Vector3(7.0f, floorY, 160.5f)
        };
        for (int i = 0; i < coverPos.Length; i++)
        {
            CreateBox(parent, $"Z4_CoverConsole_{i}", coverPos[i] + Vector3.up * 0.65f, new Vector3(3.2f, 1.3f, 0.9f), matServerRack, 0, true);
            CreateBox(parent, $"Z4_CoverTrim_{i}", coverPos[i] + Vector3.up * 1.32f, new Vector3(3.24f, 0.06f, 0.94f), matServerLedCyan, 0, false);
        }

        // Rear server racks flanking the Exit Portal dais
        BuildServerRackUnit(parent, "Z4_RearRack_L1", new Vector3(-7.5f, floorY, 183.5f), 90f, cyanLeds: true);
        BuildServerRackUnit(parent, "Z4_RearRack_L2", new Vector3(-10.5f, floorY, 183.5f), 90f, cyanLeds: false);
        BuildServerRackUnit(parent, "Z4_RearRack_R1", new Vector3(7.5f, floorY, 183.5f), 90f, cyanLeds: true);
        BuildServerRackUnit(parent, "Z4_RearRack_R2", new Vector3(10.5f, floorY, 183.5f), 90f, cyanLeds: false);

        // Checkpoint 3 right inside Boss Arena entrance
        CreateCheckpoint(parent, "Checkpoint_3_OverseerRotunda", new Vector3(0f, floorY, 131.5f), 5f);

        // Bright architectural fill lights across the rotunda
        AddPointLight(parent, "Z4_Light_Front", new Vector3(0f, ceilY - 2.5f, 140.0f), new Color(0.84f, 0.93f, 1.0f), 26f, 36f);
        AddPointLight(parent, "Z4_Light_Center", new Vector3(0f, ceilY - 2.0f, 158.0f), new Color(0.80f, 0.90f, 1.0f), 30f, 40f);
        AddPointLight(parent, "Z4_Light_Rear", new Vector3(0f, ceilY - 2.5f, 176.0f), new Color(0.75f, 0.88f, 1.0f), 24f, 34f);

        // ---------------------------------------------------------------------
        // OVERSEER BOSS ENCOUNTER WIRING
        // ---------------------------------------------------------------------
        GameObject rangedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RangedEnemyPath);
        GameObject turretPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurretEnemyPath);
        GameObject telegraphPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TelegraphVfxPath);
        GameObject vanishPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VanishVfxPath);
        Material orbParticleMat = AssetDatabase.LoadAssetAtPath<Material>(OrbParticleMatPath);

        // Phase 3 Rim Turrets on the elevated catwalks (disabled until Phase 3 by BossOverseer.Awake)
        Health tL = SpawnEnemy(turretPrefab, enemiesRoot, "Overseer_P3_TurretL", new Vector3(-15.0f, catY + 0.05f, 168.0f), 135f, 4.0f);
        Health tR = SpawnEnemy(turretPrefab, enemiesRoot, "Overseer_P3_TurretR", new Vector3(15.0f, catY + 0.05f, 168.0f), -135f, 4.0f);

        // 8 Rim Minion Spawn Points on the baked NavMesh floor (radius = 11.5m around arenaCenter)
        GameObject spawnerGo = new GameObject("Overseer_MinionSpawner");
        spawnerGo.transform.SetParent(parent, false);
        spawnerGo.transform.position = arenaCenter;

        Transform[] spawnPts = new Transform[8];
        GameObject[] markers = new GameObject[8];
        for (int i = 0; i < 8; i++)
        {
            float ang = i * (Mathf.PI * 2f / 8f);
            Vector3 p = arenaCenter + new Vector3(Mathf.Cos(ang) * 11.2f, 0.05f, Mathf.Sin(ang) * 11.2f);

            GameObject pt = new GameObject($"MinionSpawn_{i + 1}");
            pt.transform.SetParent(spawnerGo.transform, false);
            pt.transform.position = p;
            pt.transform.LookAt(arenaCenter);
            spawnPts[i] = pt.transform;

            GameObject marker = new GameObject($"MinionTelegraph_{i + 1}");
            marker.transform.SetParent(spawnerGo.transform, false);
            marker.transform.position = p + Vector3.up * 0.15f;
            AddPointLight(marker.transform, "TelegraphGlow", Vector3.zero, new Color(1f, 0.28f, 0.20f), 6f, 6f);
            if (telegraphPrefab != null)
            {
                GameObject vfx = (GameObject)PrefabUtility.InstantiatePrefab(telegraphPrefab);
                vfx.transform.SetParent(marker.transform, false);
            }
            markers[i] = marker;
            marker.SetActive(false);
        }

        ParticleSystem vanishPs = null;
        if (vanishPrefab != null)
        {
            GameObject vfxGo = (GameObject)PrefabUtility.InstantiatePrefab(vanishPrefab);
            vfxGo.name = "MinionVanishVfx";
            vfxGo.transform.SetParent(spawnerGo.transform, false);
            vanishPs = vfxGo.GetComponent<ParticleSystem>();
        }

        MinionSpawner spawner = spawnerGo.AddComponent<MinionSpawner>();
        SerializedObject soSp = new SerializedObject(spawner);
        soSp.FindProperty("minionPrefab").objectReferenceValue = rangedPrefab;
        soSp.FindProperty("poolSize").intValue = 10;
        soSp.FindProperty("minionHealth").floatValue = 40f;
        soSp.FindProperty("minionSecondsReward").floatValue = 1.5f;
        soSp.FindProperty("aliveCap").intValue = 8;
        soSp.FindProperty("minSpawnInterval").floatValue = 4.5f;
        soSp.FindProperty("maxSpawnInterval").floatValue = 6.0f;
        soSp.FindProperty("minPlayerDistance").floatValue = 10.0f;
        soSp.FindProperty("telegraphSeconds").floatValue = 0.8f;
        SerializedProperty spArr = soSp.FindProperty("spawnPoints");
        spArr.arraySize = spawnPts.Length;
        for (int i = 0; i < spawnPts.Length; i++) spArr.GetArrayElementAtIndex(i).objectReferenceValue = spawnPts[i];
        SetGameObjectArray(soSp.FindProperty("telegraphMarkers"), markers);
        soSp.FindProperty("vanishVfxTemplate").objectReferenceValue = vanishPs;
        soSp.ApplyModifiedPropertiesWithoutUndo();

        // Boss Shockwave (deals 20 HP damage + knockback; player can jump or blast-jump onto catwalks)
        GameObject shockGo = new GameObject("Overseer_Shockwave");
        shockGo.transform.SetParent(parent, false);
        shockGo.transform.position = arenaCenter;
        Light pulseLight = new GameObject("ShockwaveLight").AddComponent<Light>();
        pulseLight.transform.SetParent(shockGo.transform, false);
        pulseLight.type = LightType.Point;
        pulseLight.range = 18f;
        pulseLight.shadows = LightShadows.None;
        BossShockwave shockwave = shockGo.AddComponent<BossShockwave>();
        SerializedObject soSw = new SerializedObject(shockwave);
        soSw.FindProperty("pulseLight").objectReferenceValue = pulseLight;
        soSw.FindProperty("shockwaveDamage").floatValue = 20f;
        soSw.FindProperty("shockwaveKnockback").floatValue = 13f;
        soSw.ApplyModifiedPropertiesWithoutUndo();

        // Exit Portal -> Level4 via Loading (rotated 90° Y so ring faces -Z toward player!)
        GameObject exitRoot = new GameObject("Level3_ExitPortal");
        exitRoot.transform.SetParent(parent, false);
        exitRoot.transform.position = new Vector3(0f, floorY, 181.5f);
        GameObject exitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExitPortalPath);
        if (exitPrefab != null)
        {
            GameObject pVis = (GameObject)PrefabUtility.InstantiatePrefab(exitPrefab);
            pVis.name = "ExitPortal_Visual";
            pVis.transform.SetParent(exitRoot.transform, false);
            pVis.transform.localPosition = Vector3.zero;
            pVis.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        }
        BoxCollider pCol = exitRoot.AddComponent<BoxCollider>();
        pCol.isTrigger = true;
        pCol.center = new Vector3(0f, 2.0f, 0f);
        pCol.size = new Vector3(3.8f, 4.2f, 2.4f);
        PortalTrigger portalTrigger = exitRoot.AddComponent<PortalTrigger>();
        SerializedObject soPt = new SerializedObject(portalTrigger);
        soPt.FindProperty("targetScene").stringValue = "Level4";
        soPt.FindProperty("loadingSceneName").stringValue = "Loading";
        soPt.FindProperty("playerTag").stringValue = "Player";
        soPt.ApplyModifiedPropertiesWithoutUndo();

        // Central Mainframe Plinth under OVERSEER.EXE with glowing vertical conduit core
        CreateBox(parent, "Overseer_Plinth", new Vector3(0f, floorY + 0.35f, 165.0f), new Vector3(6.0f, 0.7f, 6.0f), matServerRack, 0, true);
        CreateBox(parent, "Overseer_PlinthRing", new Vector3(0f, floorY + 0.72f, 165.0f), new Vector3(6.15f, 0.06f, 6.15f), matOverseerCrimson, 0, false);
        CreateBox(parent, "Overseer_CoreBeam", new Vector3(0f, floorY + 1.45f, 165.0f), new Vector3(0.45f, 1.5f, 0.45f), matOverseerCrimson, 0, false);

        // OVERSEER.EXE BOSS (floating towering mainframe monolith)
        GameObject bossGo = new GameObject("Boss_OVERSEER");
        bossGo.transform.SetParent(enemiesRoot, false);
        bossGo.transform.position = new Vector3(0f, floorY + 3.6f, 165.0f);
        bossGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        bossGo.tag = "Enemy";

        BoxCollider bossCol = bossGo.AddComponent<BoxCollider>();
        bossCol.size = new Vector3(3.4f, 4.4f, 3.4f);

        GameObject visualRoot = new GameObject("Visual");
        visualRoot.transform.SetParent(bossGo.transform, false);
        visualRoot.transform.localPosition = Vector3.zero;

        // Towering mainframe monolith body + glowing crimson Overseer eye + armored wing fins
        CreateLocalBox(visualRoot.transform, "CoreChassis", Vector3.zero, new Vector3(2.4f, 3.8f, 2.2f), matServerRack, 0, false);
        CreateLocalBox(visualRoot.transform, "ArmoredWingL", new Vector3(-1.55f, 0.25f, -0.2f), new Vector3(0.55f, 2.8f, 1.5f), matWallSteel, 0, false);
        CreateLocalBox(visualRoot.transform, "ArmoredWingR", new Vector3(1.55f, 0.25f, -0.2f), new Vector3(0.55f, 2.8f, 1.5f), matWallSteel, 0, false);
        CreateLocalBox(visualRoot.transform, "CrownBar", new Vector3(0f, 2.05f, 0f), new Vector3(3.2f, 0.35f, 1.8f), matSteelDark, 0, false);
        CreateLocalBox(visualRoot.transform, "OverseerEyeVisor", new Vector3(0f, 0.65f, 1.15f), new Vector3(1.85f, 0.95f, 0.16f), matOverseerCrimson, 0, false);
        CreateLocalBox(visualRoot.transform, "CoreVerticalBarL", new Vector3(-0.95f, -0.75f, 1.12f), new Vector3(0.16f, 1.5f, 0.08f), matServerLedAmber, 0, false);
        CreateLocalBox(visualRoot.transform, "CoreVerticalBarR", new Vector3(0.95f, -0.75f, 1.12f), new Vector3(0.16f, 1.5f, 0.08f), matServerLedAmber, 0, false);

        AddPointLight(bossGo.transform, "OverseerGlow", new Vector3(0f, 0.6f, 1.8f), new Color(1f, 0.22f, 0.18f), 14f, 14f);

        GameObject muzzle = new GameObject("FireMuzzle");
        muzzle.transform.SetParent(bossGo.transform, false);
        muzzle.transform.localPosition = new Vector3(0f, 0.55f, 1.65f);

        // Enrage Shield Visual
        GameObject shieldGo = new GameObject("EnrageShield");
        shieldGo.transform.SetParent(bossGo.transform, false);
        ParticleSystem shieldPs = shieldGo.AddComponent<ParticleSystem>();
        var sm = shieldPs.main;
        sm.loop = true;
        sm.startLifetime = 0.6f;
        sm.startSpeed = 0.5f;
        sm.startSize = 0.55f;
        sm.startColor = new Color(1f, 0.22f, 0.18f, 0.9f);
        var sem = shieldPs.emission;
        sem.rateOverTime = 26f;
        var ssh = shieldPs.shape;
        ssh.shapeType = ParticleSystemShapeType.Sphere;
        ssh.radius = 2.4f;
        ParticleSystemRenderer spsr = shieldGo.GetComponent<ParticleSystemRenderer>();
        spsr.shadowCastingMode = ShadowCastingMode.Off;
        if (orbParticleMat != null) spsr.sharedMaterial = orbParticleMat;
        AddPointLight(shieldGo.transform, "ShieldLight", Vector3.zero, new Color(1f, 0.20f, 0.15f), 10f, 11f);

        GameObject floorOrigin = new GameObject("ShockwaveFloorOrigin");
        floorOrigin.transform.SetParent(parent, false);
        floorOrigin.transform.position = new Vector3(0f, floorY + 0.05f, 165.0f);

        BossOverseer boss = bossGo.AddComponent<BossOverseer>();
        EnemyLaserProjectile laserPrefab = AssetDatabase.LoadAssetAtPath<EnemyLaserProjectile>(EnemyLaserPath);
        SerializedObject soBoss = new SerializedObject(boss);
        soBoss.FindProperty("health").intValue = 1200;
        soBoss.FindProperty("secondsReward").floatValue = 15f;
        soBoss.FindProperty("projectileHealthDamage").floatValue = 12f;
        soBoss.FindProperty("visualRoot").objectReferenceValue = visualRoot.transform;
        soBoss.FindProperty("fireMuzzle").objectReferenceValue = muzzle.transform;
        soBoss.FindProperty("projectilePrefab").objectReferenceValue = laserPrefab;
        soBoss.FindProperty("minionSpawner").objectReferenceValue = spawner;
        soBoss.FindProperty("shockwave").objectReferenceValue = shockwave;
        soBoss.FindProperty("shieldVisual").objectReferenceValue = shieldGo;
        soBoss.FindProperty("exitPortalRoot").objectReferenceValue = exitRoot;
        soBoss.FindProperty("shockwaveFloorOrigin").objectReferenceValue = floorOrigin.transform;
        SetGameObjectArray(soBoss.FindProperty("phase3Turrets"), new[]
        {
            tL != null ? tL.gameObject : null,
            tR != null ? tR.gameObject : null
        });
        soBoss.ApplyModifiedPropertiesWithoutUndo();

        // Boss Arena Entry Trigger
        GameObject trigGo = new GameObject("OverseerArenaTrigger");
        trigGo.transform.SetParent(parent, false);
        trigGo.transform.position = new Vector3(0f, floorY + 3.5f, 143.0f);
        BoxCollider trigCol = trigGo.AddComponent<BoxCollider>();
        trigCol.isTrigger = true;
        trigCol.size = new Vector3(34f, 8f, 26f);
        OverseerArenaTrigger arenaTrig = trigGo.AddComponent<OverseerArenaTrigger>();
        SerializedObject soTrig = new SerializedObject(arenaTrig);
        soTrig.FindProperty("boss").objectReferenceValue = boss;
        soTrig.ApplyModifiedPropertiesWithoutUndo();

        // RetroWindowsGUI Boss UI
        GameObject bossUiGo = new GameObject("Level3_BossUI");
        bossUiGo.transform.SetParent(parent, false);
        UIDocument bossUiDoc = bossUiGo.AddComponent<UIDocument>();
        bossUiDoc.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        bossUiDoc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(BossUxmlPath);
        bossUiDoc.sortingOrder = 5;

        Level3BossUIController bossUiCtrl = bossUiGo.AddComponent<Level3BossUIController>();
        SerializedObject soUi = new SerializedObject(bossUiCtrl);
        soUi.FindProperty("boss").objectReferenceValue = boss;
        soUi.FindProperty("minionSpawner").objectReferenceValue = spawner;
        soUi.ApplyModifiedPropertiesWithoutUndo();
    }

    // =========================================================================
    // Regular Enemies (12 Enemies across Zones 1-3, Paced for 10s Kill Timer)
    // =========================================================================

    private static void PlaceRegularEnemies(Transform enemiesRoot, GameObject dronePrefab)
    {
        GameObject rangedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RangedEnemyPath);
        GameObject turretPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurretEnemyPath);

        // Zone 1: 3 enemies (Z = 16.5, 22.0, 27.5)
        SpawnEnemy(rangedPrefab, enemiesRoot, "Z1_Ranged_1", new Vector3(-4.2f, 0.05f, 16.5f), 170f, 3.0f);
        SpawnDrone(dronePrefab, enemiesRoot, "Z1_Drone_1", new Vector3(3.6f, 2.2f, 22.0f), 180f);
        SpawnEnemy(turretPrefab, enemiesRoot, "Z1_Turret_1", new Vector3(0.0f, 0.05f, 27.5f), 180f, 4.0f);

        // Zone 2: 5 enemies (Z = 39.5, 47.5, 55.5, 65.5, 73.0)
        SpawnEnemy(rangedPrefab, enemiesRoot, "Z2_Ranged_1", new Vector3(-2.4f, 0.05f, 39.5f), 180f, 3.0f);
        SpawnDrone(dronePrefab, enemiesRoot, "Z2_Drone_1", new Vector3(2.2f, 2.3f, 47.5f), 180f);
        SpawnEnemy(rangedPrefab, enemiesRoot, "Z2_Ranged_2", new Vector3(6.2f, 0.05f, 55.5f), 195f, 3.0f);
        SpawnEnemy(turretPrefab, enemiesRoot, "Z2_Turret_1", new Vector3(-1.8f, 0.05f, 65.5f), 180f, 4.0f);
        SpawnDrone(dronePrefab, enemiesRoot, "Z2_Drone_2", new Vector3(2.4f, 2.5f, 73.0f), 180f);

        // Zone 3: 4 enemies (Entry deck, mid-climb drones for air kills, upper deck guard)
        SpawnEnemy(rangedPrefab, enemiesRoot, "Z3_Ranged_1", new Vector3(-4.2f, 0.05f, 85.5f), 165f, 3.0f);
        SpawnDrone(dronePrefab, enemiesRoot, "Z3_Drone_1", new Vector3(0.0f, 3.8f, 95.5f), 180f);
        SpawnDrone(dronePrefab, enemiesRoot, "Z3_Drone_2", new Vector3(0.0f, 6.4f, 109.5f), 180f);
        SpawnEnemy(rangedPrefab, enemiesRoot, "Z3_Ranged_2", new Vector3(0.0f, 6.05f, 123.5f), 180f, 3.0f);
    }

    private static Health SpawnEnemy(GameObject prefab, Transform parent, string name, Vector3 pos, float yaw, float rewardSeconds)
    {
        if (prefab == null) return null;
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.name = name;
        inst.transform.SetParent(parent, false);
        inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

        HealthTimeReward reward = inst.GetComponent<HealthTimeReward>() ?? inst.AddComponent<HealthTimeReward>();
        reward.secondsReward = rewardSeconds;
        return inst.GetComponent<Health>();
    }

    private static void SpawnDrone(GameObject dronePrefab, Transform parent, string name, Vector3 pos, float yaw)
    {
        if (dronePrefab == null) return;
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(dronePrefab);
        inst.name = name;
        inst.transform.SetParent(parent, false);
        inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
    }

    // =========================================================================
    // NavMesh Baking
    // =========================================================================

    private static void BakeNavMesh(GameObject host)
    {
        NavMeshSurface surface = host.GetComponent<NavMeshSurface>() ?? host.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.layerMask = (1 << 0) | (1 << GroundLayer);
        surface.BuildNavMesh();
    }

    // =========================================================================
    // Modular Server Core & Twilight Architecture Helpers
    // =========================================================================

    private static void BuildServerRackUnit(Transform parent, string name, Vector3 pos, float yaw, bool cyanLeds)
    {
        Transform rack = new GameObject(name).transform;
        rack.SetParent(parent, false);
        rack.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

        CreateLocalBox(rack, "Cabinet", new Vector3(0f, 1.35f, 0f), new Vector3(1.15f, 2.7f, 1.7f), matServerRack, 0, true);
        CreateLocalBox(rack, "TopCap", new Vector3(0f, 2.74f, 0f), new Vector3(1.22f, 0.08f, 1.76f), matSteelDark, 0, false);

        Material ledMat = cyanLeds ? matServerLedCyan : matServerLedAmber;
        Material altMat = cyanLeds ? matServerLedAmber : matServerLedCyan;
        for (int s = -1; s <= 1; s += 2)
        {
            float lx = 0.59f * s;
            CreateLocalBox(rack, $"LedStrip_L_{s}", new Vector3(lx, 1.45f, -0.58f), new Vector3(0.03f, 2.1f, 0.07f), ledMat, 0, false);
            CreateLocalBox(rack, $"LedStrip_R_{s}", new Vector3(lx, 1.45f, 0.58f), new Vector3(0.03f, 2.1f, 0.07f), ledMat, 0, false);
            CreateLocalBox(rack, $"LedBar_Hi_{s}", new Vector3(lx, 2.20f, 0f), new Vector3(0.03f, 0.08f, 1.0f), ledMat, 0, false);
            CreateLocalBox(rack, $"LedBar_Mid_{s}", new Vector3(lx, 1.45f, 0f), new Vector3(0.03f, 0.08f, 1.0f), altMat, 0, false);
        }
    }

    private static void BuildSlideObstacle(Transform parent, string name, float zPos, float width, float floorY)
    {
        Transform obs = new GameObject(name).transform;
        obs.SetParent(parent, false);

        // Overhead collapsed cable-tray beam: bottom = 1.38m (comfortably slideable), top = 3.2m
        float bottomY = floorY + 1.38f;
        float beamH = 1.80f;
        CreateBox(obs, "CableTrayBody", new Vector3(0f, bottomY + beamH * 0.5f, zPos), new Vector3(width, beamH, 1.25f), matServerRack, 0, true);
        CreateBox(obs, "HazardLip", new Vector3(0f, bottomY + 0.08f, zPos), new Vector3(width + 0.06f, 0.16f, 1.32f), matSlideBeam, 0, false);
        CreateBox(obs, "SidePillarL", new Vector3(-width * 0.5f - 0.25f, floorY + 1.6f, zPos), new Vector3(0.5f, 3.2f, 1.25f), matSteelDark, 0, true);
        CreateBox(obs, "SidePillarR", new Vector3(width * 0.5f + 0.25f, floorY + 1.6f, zPos), new Vector3(0.5f, 3.2f, 1.25f), matSteelDark, 0, true);
    }

    private static void BuildElevatedCatwalk(Transform parent, string name, float centerX, float catY, float floorY, float zStart, float zEnd, float width, bool isLeft)
    {
        Transform cat = new GameObject(name).transform;
        cat.SetParent(parent, false);

        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;
        float innerEdgeX = isLeft ? (centerX + width * 0.5f) : (centerX - width * 0.5f);

        CreateBox(cat, "Deck", new Vector3(centerX, catY - 0.16f, midZ), new Vector3(width, 0.32f, length), matRaisedFloor, GroundLayer, true);
        CreateBox(cat, "EdgeGlow", new Vector3(innerEdgeX, catY + 0.02f, midZ), new Vector3(0.14f, 0.06f, length), matFloorGridStrip, 0, false);

        // Sturdy steel support columns down to arena floor
        float colH = catY - floorY - 0.16f;
        float colY = floorY + colH * 0.5f;
        for (float cz = zStart + 2.5f; cz <= zEnd - 2.0f; cz += 9.0f)
        {
            CreateBox(cat, $"SupportCol_{cz:0}", new Vector3(innerEdgeX + (isLeft ? -0.35f : 0.35f), colY, cz), new Vector3(0.55f, colH, 0.55f), matSteelDark, 0, true);
        }
    }

    private static void BuildPaneledSideWall(Transform parent, string name, float zStart, float zEnd, float wallX, float floorY, float ceilY, bool isLeft)
    {
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;
        float height = ceilY - floorY;
        float sign = isLeft ? -1f : 1f;
        float wallCenterX = wallX + sign * 0.3f;

        CreateBox(parent, $"{name}_Lower", new Vector3(wallCenterX, floorY + 1.1f, midZ), new Vector3(0.6f, 2.2f, length), matWallSteel, 0, true);
        CreateBox(parent, $"{name}_Upper", new Vector3(wallCenterX, floorY + 2.2f + (height - 2.2f) * 0.5f, midZ), new Vector3(0.6f, height - 2.2f, length), matConcretePlaster, 0, true);
        CreateBox(parent, $"{name}_AccentBar", new Vector3(wallX - sign * 0.04f, floorY + 2.2f, midZ), new Vector3(0.08f, 0.10f, length), matServerLedCyan, 0, false);
    }

    private static void BuildClerestorySideWall(Transform parent, string name, float zStart, float zEnd, float wallX, float floorY, float ceilY, int windowCount, bool isLeft)
    {
        BuildWindowedSideWall(parent, name, zStart, zEnd, wallX, floorY, ceilY, windowCount, isLeft, sillOffset: 3.4f);
    }

    private static void BuildWindowedSideWall(
        Transform parent, string name, float zStart, float zEnd, float wallX,
        float floorY, float ceilY, int windowCount, bool isLeft, float sillOffset = 1.45f)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);

        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;
        float wallThick = 0.55f;
        float height = ceilY - floorY;
        float sillY = floorY + sillOffset;
        float headY = ceilY - 0.65f;
        float winH = Mathf.Max(1.6f, headY - sillY);
        float sign = isLeft ? -1f : 1f;
        float wallCenterX = wallX + sign * wallThick * 0.5f;

        CreateBox(group, "LowerWall", new Vector3(wallCenterX, floorY + (sillY - floorY) * 0.5f, midZ), new Vector3(wallThick, sillY - floorY, length), matWallSteel, 0, true);
        CreateBox(group, "Sill", new Vector3(wallX - sign * 0.08f, sillY, midZ), new Vector3(0.30f, 0.12f, length), matWindowFrame, 0, true);
        CreateBox(group, "Header", new Vector3(wallCenterX, headY + (ceilY - headY) * 0.5f, midZ), new Vector3(wallThick, ceilY - headY, length), matConcretePlaster, 0, true);
        CreateBox(group, "GlassCollider", new Vector3(wallCenterX, sillY + winH * 0.5f, midZ), new Vector3(0.15f, winH, length), null, 0, true, renderMesh: false);

        // Exact room length twilight sky backdrop (never pokes into adjacent rooms, casts no shadows)
        GameObject sky = CreateBox(group, "SkyBackdrop", new Vector3(wallX + sign * 2.0f, sillY + winH * 0.5f, midZ), new Vector3(0.1f, winH + 2.0f, length), matTwilightSky, 0, false);
        sky.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        float bayLen = length / Mathf.Max(1, windowCount);
        float pillarZ = Mathf.Clamp(bayLen * 0.22f, 1.3f, 2.5f);
        for (int i = 0; i <= windowCount; i++)
        {
            float pSize = (i == 0 || i == windowCount) ? pillarZ * 0.6f : pillarZ;
            float pCenter = (i == 0) ? (zStart + pSize * 0.5f) : (i == windowCount) ? (zEnd - pSize * 0.5f) : (zStart + i * bayLen);
            CreateBox(group, $"Pillar_{i}", new Vector3(wallCenterX, sillY + winH * 0.5f, pCenter), new Vector3(wallThick, winH, pSize), matWallSteel, 0, true);
        }

        for (int i = 0; i < windowCount; i++)
        {
            float wz = zStart + (i + 0.5f) * bayLen;
            float winW = bayLen - pillarZ;
            float frameX = wallX + sign * 0.10f;
            CreateBox(group, $"Mullion_V1_{i}", new Vector3(frameX, sillY + winH * 0.5f, wz - winW * 0.2f), new Vector3(0.12f, winH, 0.10f), matWindowFrame, 0, false);
            CreateBox(group, $"Mullion_V2_{i}", new Vector3(frameX, sillY + winH * 0.5f, wz + winW * 0.2f), new Vector3(0.12f, winH, 0.10f), matWindowFrame, 0, false);
            CreateBox(group, $"Mullion_H_{i}", new Vector3(frameX, sillY + winH * 0.52f, wz), new Vector3(0.10f, 0.09f, winW), matWindowFrame, 0, false);
        }
    }

    private static void BuildPartitionWallWithOpening(
        Transform parent, string name, float zPos, float totalWidth, float height,
        float openW, float openH, float wallThick, float floorY)
    {
        float sideW = Mathf.Max(0.4f, (totalWidth - openW) * 0.5f);
        float sideOffsetX = openW * 0.5f + sideW * 0.5f;

        CreateBox(parent, $"{name}_SideL", new Vector3(-sideOffsetX, floorY + height * 0.5f, zPos), new Vector3(sideW, height, wallThick), matWallSteel, 0, true);
        CreateBox(parent, $"{name}_SideR", new Vector3(sideOffsetX, floorY + height * 0.5f, zPos), new Vector3(sideW, height, wallThick), matWallSteel, 0, true);

        float headerH = Mathf.Max(0.2f, height - openH);
        CreateBox(parent, $"{name}_Header", new Vector3(0f, floorY + openH + headerH * 0.5f, zPos), new Vector3(openW + 0.4f, headerH, wallThick), matConcretePlaster, 0, true);

        CreateBox(parent, $"{name}_FrameL", new Vector3(-openW * 0.5f, floorY + openH * 0.5f, zPos), new Vector3(0.24f, openH, wallThick + 0.14f), matSteelDark, 0, false);
        CreateBox(parent, $"{name}_FrameR", new Vector3(openW * 0.5f, floorY + openH * 0.5f, zPos), new Vector3(0.24f, openH, wallThick + 0.14f), matSteelDark, 0, false);
        CreateBox(parent, $"{name}_FrameTop", new Vector3(0f, floorY + openH, zPos), new Vector3(openW + 0.48f, 0.24f, wallThick + 0.14f), matServerLedCyan, 0, false);
    }

    private static void BuildElevatedPartitionWall(
        Transform parent, string name, float zPos, float totalWidth, float pitY, float ceilY,
        float openBottomY, float openW, float openH, float wallThick)
    {
        float lowerH = openBottomY - pitY;
        CreateBox(parent, $"{name}_LowerSolid", new Vector3(0f, pitY + lowerH * 0.5f, zPos), new Vector3(totalWidth + 1.2f, lowerH, wallThick), matWallSteel, 0, true);
        BuildPartitionWallWithOpening(parent, name, zPos, totalWidth, ceilY - openBottomY, openW, openH, wallThick, openBottomY);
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
            float armOffsetZ = length * 0.34f;
            CreateBox(group, "SupportArm_FTop", new Vector3(strutX, yTop - 0.55f, midZ - armOffsetZ), new Vector3(strutW, 0.36f, 0.42f), matSteelDark, 0, false);
            CreateBox(group, "SupportArm_FBot", new Vector3(strutX, yBottom + 0.55f, midZ - armOffsetZ), new Vector3(strutW, 0.36f, 0.42f), matSteelDark, 0, false);
            CreateBox(group, "SupportArm_BTop", new Vector3(strutX, yTop - 0.55f, midZ + armOffsetZ), new Vector3(strutW, 0.36f, 0.42f), matSteelDark, 0, false);
            CreateBox(group, "SupportArm_BBot", new Vector3(strutX, yBottom + 0.55f, midZ + armOffsetZ), new Vector3(strutW, 0.36f, 0.42f), matSteelDark, 0, false);
        }

        float stripeX = isLeftWall ? (innerFaceX + 0.02f) : (innerFaceX - 0.02f);
        CreateBox(group, "SpeedStripe_Up", new Vector3(stripeX, yBottom + height * 0.62f, midZ), new Vector3(0.04f, 0.14f, length - 0.5f), matWallRunStripe, 0, false);
        CreateBox(group, "SpeedStripe_Lo", new Vector3(stripeX, yBottom + height * 0.34f, midZ), new Vector3(0.04f, 0.14f, length - 0.5f), matWallRunStripe, 0, false);
    }

    // =========================================================================
    // Props, Clutter, Checkpoints, Time Orbs, Utilities
    // =========================================================================

    private static void PlaceProp(Transform parent, string fbxPath, string name, Vector3 pos, float yaw, bool addCollider)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (asset == null) return;

        GameObject wrapper = new GameObject(name);
        wrapper.transform.SetParent(parent, false);
        wrapper.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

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
        string[] boxNames = { "CardboardBox_1", "CardboardBox_2", "CardboardBox_3" };
        string[] clutterNames = { "News_Stack", "Paper_1", "TrashBag_1", "TrashBag_2", "Coffee_Cup" };

        for (int i = 0; i < 2; i++)
        {
            string meshName = boxNames[rng.Next(boxNames.Length)];
            if (!trashMeshes.TryGetValue(meshName, out Mesh m)) continue;
            Vector3 offset = new Vector3((float)(rng.NextDouble() * 1.2 - 0.6), 0f, (float)(rng.NextDouble() * 1.2 - 0.6));
            SpawnTrashPiece(cluster, $"{meshName}_{i}", m, offset, (float)(rng.NextDouble() * 360.0), 1.1f);
        }

        for (int i = 0; i < 3; i++)
        {
            string meshName = clutterNames[rng.Next(clutterNames.Length)];
            if (!trashMeshes.TryGetValue(meshName, out Mesh m)) continue;
            Vector3 offset = new Vector3((float)(rng.NextDouble() * 1.8 - 0.9), 0.02f, (float)(rng.NextDouble() * 1.8 - 0.9));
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
        mr.sharedMaterial = trashSharedMat != null ? trashSharedMat : matWallSteel;
    }

    private static void CreateCheckpoint(Transform parent, string name, Vector3 pos, float bonusSeconds)
    {
        GameObject cp = new GameObject(name);
        cp.transform.SetParent(parent, false);
        cp.transform.position = pos;

        BoxCollider trig = cp.AddComponent<BoxCollider>();
        trig.isTrigger = true;
        trig.size = new Vector3(14f, 4.5f, 3.0f);
        trig.center = new Vector3(0f, 2.2f, 0f);

        GameObject respawn = new GameObject("RespawnPoint");
        respawn.transform.SetParent(cp.transform, false);
        respawn.transform.localPosition = new Vector3(0f, 1.1f, 0f);

        Light ind = new GameObject("CheckpointLight").AddComponent<Light>();
        ind.transform.SetParent(cp.transform, false);
        ind.transform.localPosition = new Vector3(0f, 2.4f, 0f);
        ind.type = LightType.Point;
        ind.color = new Color(0.25f, 0.85f, 1.0f);
        ind.intensity = 5.0f;
        ind.range = 8.0f;
        ind.shadows = LightShadows.None;

        Level3CheckpointTrigger trigger = cp.AddComponent<Level3CheckpointTrigger>();
        SerializedObject so = new SerializedObject(trigger);
        so.FindProperty("respawnPoint").objectReferenceValue = respawn.transform;
        so.FindProperty("indicatorLight").objectReferenceValue = ind;
        so.FindProperty("checkpointTimeBonus").floatValue = bonusSeconds;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void PlaceTimeOrb(Transform parent, string name, Vector3 pos, float secondsBonus)
    {
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = name;
        orb.transform.SetParent(parent, false);
        orb.transform.position = pos;
        orb.transform.localScale = Vector3.one * 0.56f;
        orb.GetComponent<Renderer>().sharedMaterial = matTimeOrb;
        SphereCollider col = orb.GetComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 1.6f;

        TimeOrb comp = orb.AddComponent<TimeOrb>();
        SerializedObject so = new SerializedObject(comp);
        SerializedProperty bonusProp = so.FindProperty("secondsBonus");
        if (bonusProp != null) bonusProp.floatValue = secondsBonus;
        so.ApplyModifiedPropertiesWithoutUndo();

        AddPointLight(orb.transform, "OrbGlow", Vector3.zero, new Color(1f, 0.84f, 0.22f), 6f, 6f);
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

    private static GameObject CreateLocalBox(
        Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat,
        int layer, bool hasCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.layer = layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = scale;

        if (mat != null)
            go.GetComponent<Renderer>().sharedMaterial = mat;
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

    private static void SetGameObjectArray(SerializedProperty prop, GameObject[] items)
    {
        prop.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    private static void UpdateBuildSettingsOrder()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(s => s.path == ScenePath);
        int l2 = scenes.FindIndex(s => s.path == Level2Path);
        if (l2 >= 0) scenes.Insert(l2 + 1, new EditorBuildSettingsScene(ScenePath, true));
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
