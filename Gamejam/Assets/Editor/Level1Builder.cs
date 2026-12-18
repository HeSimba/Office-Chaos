using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds Assets/Prefabs/ExplodingDrone.prefab and the redesigned closed-space Level 1
/// (Assets/Scenes/Level1.unity):
/// - Retro sunlit abandoned wood-paneled office (inspired by reference photo), 100% enclosed
/// - Zero text signs; environmental lighting, windows, doorways, and portal guide the player
/// - ~186m across 5 connected indoor zones with 14 enemies (RangedCrystal, CrystalTurret, ExplodingDrone)
///   paced for the 10-second kill timer
/// - Final Collapsed Atrium Shaft with 2 staggered wall-run walls (Layer 6: Wall) leading onto
///   the Portal Platform and open Level 2 Exit Portal.
/// Run via: Tools -> Level 1 -> Build Level 1 (Closed Office Redesign)
/// </summary>
public static class Level1Builder
{
    private const string ScenePath = "Assets/Scenes/Level1.unity";
    private const string MaterialFolder = "Assets/Materials/Level1";
    private const string ExplodingDronePrefabPath = "Assets/Prefabs/ExplodingDrone.prefab";

    private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    private const string GameUIPrefabPath = "Assets/Prefabs/GameUI.prefab";
    private const string PistolDefPath = "Assets/Baloglan/Weapons/Pistol.asset";
    private const string RangedEnemyPath = "Assets/Baloglan/Enemy/Ranged/RangedCrystal.prefab";
    private const string TurretEnemyPath = "Assets/Baloglan/Enemy/Turret/CrystalTurret.prefab";
    private const string DroneFbxPath = "Assets/Prefabs/drone.fbx";
    private const string ExplosionVfxPath = "Assets/Baloglan/Plugins/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Explosions/CFXR3 Fire Explosion B.prefab";
    private const string StartPortalPath = "Assets/Reversed Interactive/The Portal Collection/Prefabs/PortalOne.prefab";
    private const string ExitPortalPath = "Assets/Reversed Interactive/The Portal Collection/Prefabs/PortalTwo.prefab";
    private const string VolumeProfilePath = "Assets/Settings/DefaultVolumeProfile.asset";
    private const string TrashFbxPath = "Assets/Trash and Debris/Trash and Debris/TrashAndDebris.fbx";

    // Office prop FBX paths
    private const string Desk1W = "Assets/OFFICE/desks/desk1_weathered.fbx";
    private const string Desk2W = "Assets/OFFICE/desks/desk2_weathered.fbx";
    private const string Desk1AltW = "Assets/OFFICE/desks/desk1_alt_weathered.fbx";
    private const string ConfDesk = "Assets/OFFICE/desks/conference_desk.fbx";
    private const string CabLarge = "Assets/OFFICE/file_cabinets/file_cabinet_large.fbx";
    private const string CabLargeOpen = "Assets/OFFICE/file_cabinets/file_cabinet_large_open.fbx";
    private const string CabLargest = "Assets/OFFICE/file_cabinets/file_cabinet_largest.fbx";
    private const string Bookcase = "Assets/OFFICE/book_things/book_case.fbx";
    private const string BookcaseBack = "Assets/OFFICE/book_things/book_case_with_back.fbx";
    private const string ChairBlack = "Assets/OFFICE/chairs/office_chair_black.fbx";
    private const string ChairGrey = "Assets/OFFICE/chairs/office_chair_grey.fbx";
    private const string Monitor = "Assets/OFFICE/computers/computer_monitor.fbx";
    private const string Tower = "Assets/OFFICE/computers/computer_tower.fbx";
    private const string Keyboard = "Assets/OFFICE/computers/computer_keyboard.fbx";
    private const string DividerWood = "Assets/OFFICE/dividers/divider_wood.fbx";
    private const string DividerWoodLow = "Assets/OFFICE/dividers/divider_wood_low.fbx";
    private const string CoffeeMachine = "Assets/OFFICE/extras/coffee_machine.fbx";
    private const string WaterCooler = "Assets/OFFICE/extras/water_cooler_bottle_attached.fbx";
    private const string DeskPhone = "Assets/OFFICE/extras/desk_phone.fbx";
    private const string PaperStackLarge = "Assets/OFFICE/stationary/paper_stack_large.fbx";
    private const string PaperStack = "Assets/OFFICE/stationary/paper_stack.fbx";

    private const int GroundLayer = 3;
    private const int WallLayer = 6;
    private const int EnemyLayer = 7;

    private static Material matWoodFloor;
    private static Material matWoodPanel;
    private static Material matWallPlaster;
    private static Material matCeiling;
    private static Material matCeilingLight;
    private static Material matWindowFrame;
    private static Material matWindowSky;
    private static Material matRadiator;
    private static Material matTrimDark;
    private static Material matAtriumConcrete;
    private static Material matWallRunPanel;
    private static Material matWallRunStripe;
    private static Material matHazardTrim;
    private static Material matTimeOrb;

    private static readonly Dictionary<string, Mesh> trashMeshes = new Dictionary<string, Mesh>();
    private static Material trashSharedMat;

    [MenuItem("Tools/Level 1/Build Exploding Drone Prefab")]
    public static GameObject BuildExplodingDronePrefab()
    {
        EnsureFolder("Assets/Materials");
        EnsureFolder(MaterialFolder);
        EnsureFolder("Assets/Prefabs");

        GameObject droneFbx = AssetDatabase.LoadAssetAtPath<GameObject>(DroneFbxPath);
        if (droneFbx == null)
        {
            Debug.LogError($"[Level1Builder] Missing drone FBX at {DroneFbxPath}");
            return null;
        }

        Material bodyMat = CreateOrUpdateLitMat($"{MaterialFolder}/ExplodingDrone_Body.mat",
            new Color(0.16f, 0.17f, 0.20f), 0.72f, 0.55f);
        Material coreMat = CreateOrUpdateLitMat($"{MaterialFolder}/ExplodingDrone_Core.mat",
            new Color(1.0f, 0.18f, 0.06f), 0.15f, 0.75f, new Color(2.4f, 0.35f, 0.08f));

        GameObject root = new GameObject("ExplodingDrone");
        try
        {
            root.layer = EnemyLayer;

            SphereCollider col = root.AddComponent<SphereCollider>();
            col.radius = 0.58f;
            col.center = Vector3.zero;
            col.isTrigger = false;

            GameObject visualHolder = new GameObject("VisualRoot");
            visualHolder.layer = EnemyLayer;
            visualHolder.transform.SetParent(root.transform, false);
            visualHolder.transform.localPosition = Vector3.zero;
            visualHolder.transform.localRotation = Quaternion.identity;
            visualHolder.transform.localScale = Vector3.one * 0.52f;

            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(droneFbx);
            visual.name = "DroneModel";
            visual.transform.SetParent(visualHolder.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = droneFbx.transform.localRotation;
            visual.transform.localScale = droneFbx.transform.localScale;

            Renderer coreRenderer = null;
            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true))
            {
                r.gameObject.layer = EnemyLayer;
                string meshName = r.GetComponent<MeshFilter>()?.sharedMesh?.name ?? string.Empty;
                bool isCore = meshName.IndexOf("Icosphere", System.StringComparison.OrdinalIgnoreCase) >= 0;
                if (isCore)
                {
                    r.sharedMaterial = coreMat;
                    coreRenderer = r;
                }
                else
                {
                    r.sharedMaterial = bodyMat;
                }
            }

            GameObject lightGo = new GameObject("WarningLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            Light warnLight = lightGo.AddComponent<Light>();
            warnLight.type = LightType.Point;
            warnLight.color = new Color(1f, 0.2f, 0.06f);
            warnLight.intensity = 3.2f;
            warnLight.range = 6.5f;
            warnLight.shadows = LightShadows.None;

            ExplodingDrone drone = root.AddComponent<ExplodingDrone>();
            drone.health = 45;
            drone.secondsReward = 4f;
            drone.detectionRange = 26f;
            drone.chaseSpeed = 6.2f;
            drone.armingChaseSpeed = 7.8f;
            drone.armDistance = 4.5f;
            drone.detonateDistance = 2.1f;
            drone.fuseDuration = 0.72f;
            drone.explosionRadius = 5.2f;
            drone.maxPlayerDamage = 35f;
            drone.minPlayerDamage = 15f;
            drone.explosionKnockback = 11f;
            drone.explosionVfxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionVfxPath);

            SerializedObject so = new SerializedObject(drone);
            so.FindProperty("visualRoot").objectReferenceValue = visualHolder.transform;
            so.FindProperty("warningLight").objectReferenceValue = warnLight;
            so.FindProperty("coreRenderer").objectReferenceValue = coreRenderer;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, ExplodingDronePrefabPath);
            Debug.Log($"[Level1Builder] Saved ExplodingDrone prefab at {ExplodingDronePrefabPath}");
            return saved;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [MenuItem("Tools/Level 1/Build Level 1 (Closed Office Redesign)")]
    public static void BuildLevel1()
    {
        EnsureFolder("Assets/Materials");
        EnsureFolder(MaterialFolder);
        EnsureFolder("Assets/Scenes");

        GameObject explodingDronePrefab = BuildExplodingDronePrefab();
        InitMaterials();
        CacheTrashMeshes();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 1. Lighting & Atmosphere (warm sunlight streaming through side windows)
        SetupLighting();

        // 2. Scene Hierarchy Roots
        Transform gameplayRoot = new GameObject("Gameplay").transform;
        Transform z1Root = new GameObject("01_AbandonedReception").transform;
        Transform z2Root = new GameObject("02_CubicleHallway").transform;
        Transform z3Root = new GameObject("03_SunlitOfficeBullpen").transform;
        Transform z4Root = new GameObject("04_RecordsCorridor").transform;
        Transform z5Root = new GameObject("05_AtriumWallRunShaft").transform;
        Transform enemiesRoot = new GameObject("Enemies").transform;

        // 3. Gameplay Systems (Player with M1911, PlayerActivityMonitor, GameUI, Checkpoints, KillZone)
        SetupGameplay(gameplayRoot);

        // 4. Build the 5 Enclosed Indoor Zones (Z = -6 to Z = 180)
        BuildZone1_Reception(z1Root);
        BuildZone2_CubicleHallway(z2Root);
        BuildZone3_OfficeBullpen(z3Root);
        BuildZone4_RecordsCorridor(z4Root);
        BuildZone5_AtriumWallRunShaft(z5Root);

        // 5. Place 14 Enemies spaced cleanly for the 10-second kill timer
        PlaceEnemies(enemiesRoot, explodingDronePrefab);

        // 6. Save & Bake NavMeshSurface
        NavMeshSurface navSurface = new GameObject("Level1 NavMesh").AddComponent<NavMeshSurface>();
        navSurface.transform.SetParent(gameplayRoot, false);
        navSurface.collectObjects = CollectObjects.All;
        navSurface.layerMask = (1 << 0) | (1 << GroundLayer);
        navSurface.BuildNavMesh();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[Level1Builder] Redesigned closed-space Level 1 built, NavMesh baked, and saved!");
    }

    // =========================================================================
    // Materials & Lighting
    // =========================================================================

    private static void InitMaterials()
    {
        matWoodFloor = CreateOrUpdateLitMat($"{MaterialFolder}/L1_WoodFloor.mat", new Color(0.41f, 0.29f, 0.20f), 0.04f, 0.34f);
        matWoodPanel = CreateOrUpdateLitMat($"{MaterialFolder}/L1_WoodPanel.mat", new Color(0.48f, 0.34f, 0.21f), 0.03f, 0.26f);
        matWallPlaster = CreateOrUpdateLitMat($"{MaterialFolder}/L1_WallPlaster.mat", new Color(0.76f, 0.72f, 0.65f), 0.0f, 0.12f);
        matCeiling = CreateOrUpdateLitMat($"{MaterialFolder}/L1_Ceiling.mat", new Color(0.78f, 0.76f, 0.72f), 0.0f, 0.08f);
        matCeilingLight = CreateOrUpdateLitMat($"{MaterialFolder}/L1_CeilingLight.mat", new Color(1.0f, 0.96f, 0.88f), 0.0f, 0.2f, new Color(1.65f, 1.50f, 1.22f));
        matWindowFrame = CreateOrUpdateLitMat($"{MaterialFolder}/L1_WindowFrame.mat", new Color(0.84f, 0.83f, 0.79f), 0.05f, 0.28f);
        matWindowSky = CreateOrUpdateUnlitMat($"{MaterialFolder}/L1_WindowSky.mat", new Color(0.98f, 0.99f, 1.0f));
        matRadiator = CreateOrUpdateLitMat($"{MaterialFolder}/L1_Radiator.mat", new Color(0.24f, 0.37f, 0.35f), 0.55f, 0.42f);
        matTrimDark = CreateOrUpdateLitMat($"{MaterialFolder}/L1_TrimDark.mat", new Color(0.20f, 0.15f, 0.12f), 0.10f, 0.28f);
        matAtriumConcrete = CreateOrUpdateLitMat($"{MaterialFolder}/L1_AtriumConcrete.mat", new Color(0.27f, 0.26f, 0.26f), 0.08f, 0.20f);
        matWallRunPanel = CreateOrUpdateLitMat($"{MaterialFolder}/L1_WallRunPanel.mat", new Color(0.16f, 0.36f, 0.48f), 0.20f, 0.35f);
        matWallRunStripe = CreateOrUpdateLitMat($"{MaterialFolder}/L1_WallRunStripe.mat", new Color(0.35f, 0.92f, 1.0f), 0.1f, 0.6f, new Color(0.45f, 1.55f, 2.0f));
        matHazardTrim = CreateOrUpdateLitMat($"{MaterialFolder}/L1_HazardTrim.mat", new Color(0.86f, 0.64f, 0.14f), 0.15f, 0.32f);
        matTimeOrb = CreateOrUpdateLitMat($"{MaterialFolder}/L1_TimeOrb.mat", new Color(1f, 0.84f, 0.22f), 0.2f, 0.85f, new Color(1.5f, 1.05f, 0.2f));
    }

    private static Material CreateOrUpdateLitMat(string path, Color baseColor, float metallic, float smoothness, Color? emission = null)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }

        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateUnlitMat(string path, Color baseColor)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }
        mat.SetColor("_BaseColor", baseColor);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void SetupLighting()
    {
        Transform lightRoot = new GameObject("Lighting").transform;

        // Warm morning/afternoon sunlight angled from left (-X) windows across the wood floor
        GameObject sunGo = new GameObject("Sun Key Light");
        sunGo.transform.SetParent(lightRoot, false);
        sunGo.transform.rotation = Quaternion.Euler(34f, 72f, 0f);
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.93f, 0.82f);
        sun.intensity = 2.4f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.78f;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.56f, 0.54f, 0.50f);
        RenderSettings.ambientEquatorColor = new Color(0.42f, 0.36f, 0.30f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.18f, 0.14f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.45f, 0.41f, 0.36f);
        RenderSettings.fogStartDistance = 42f;
        RenderSettings.fogEndDistance = 120f;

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
    // Gameplay Systems (Player + M1911 + UI + Checkpoints + KillZone)
    // =========================================================================

    private static void SetupGameplay(Transform gameplayRoot)
    {
        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
        player.name = "Player";
        player.tag = "Player";
        player.transform.SetParent(gameplayRoot, false);
        player.transform.SetPositionAndRotation(new Vector3(0f, 1.05f, 0f), Quaternion.identity);

        // Give Level 1 Player M1911 (Pistol.asset) only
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

        // Attach PlayerActivityMonitor onto Player camera so 4s MOVE + 10s KILL timers run cleanly
        Camera cam = player.GetComponentInChildren<Camera>(true);
        if (cam != null && cam.GetComponent<PlayerActivityMonitor>() == null)
            cam.gameObject.AddComponent<PlayerActivityMonitor>();

        // GameUI + TimeManager (4s move / 10s kill)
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

        // CheckpointManager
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

        // KillZone beneath the Atrium Shaft (respawns cleanly at Checkpoint 3)
        GameObject killZone = new GameObject("Atrium_KillZone");
        killZone.transform.SetParent(gameplayRoot, false);
        killZone.transform.position = new Vector3(0f, -6.5f, 154f);
        BoxCollider kzCol = killZone.AddComponent<BoxCollider>();
        kzCol.isTrigger = true;
        kzCol.size = new Vector3(36f, 2f, 44f);
        killZone.AddComponent<KillZoneRespawn>();
    }

    // =========================================================================
    // Zone 1: Abandoned Reception & Lobby (Z = -6..28, W = 16, H = 5.4)
    // =========================================================================

    private static void BuildZone1_Reception(Transform root)
    {
        BuildEnclosedRoom(root, "Reception",
            zStart: -6f, zEnd: 28f, width: 16f, height: 5.4f,
            backOpeningWidth: 0f, frontOpeningWidth: 6.2f, frontOpeningHeight: 4.1f,
            windowCountLeft: 3, lightRows: 3);

        // Arrival portal behind spawn (decorative entry point)
        GameObject arrivalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StartPortalPath);
        if (arrivalPrefab != null)
        {
            GameObject arrival = (GameObject)PrefabUtility.InstantiatePrefab(arrivalPrefab);
            arrival.name = "ArrivalPortal";
            arrival.transform.SetParent(root, false);
            arrival.transform.SetPositionAndRotation(new Vector3(0f, 0.1f, -4.4f), Quaternion.Euler(0f, 90f, 0f));
            arrival.transform.localScale = Vector3.one * 0.85f;
        }

        // Photo-inspired cluttered reception left side (desks, CRT, stacked boxes, spilled trash)
        PlaceProp(root, Desk1W, "Rec_Desk_L1", new Vector3(-5.2f, 0f, 4.5f), 14f, true);
        PlaceProp(root, Monitor, "Rec_Monitor_L1", new Vector3(-5.1f, 0.89f, 4.5f), 25f, false);
        PlaceProp(root, Keyboard, "Rec_Key_L1", new Vector3(-4.8f, 0.89f, 4.1f), 20f, false);
        PlaceProp(root, DeskPhone, "Rec_Phone_L1", new Vector3(-5.7f, 0.89f, 4.8f), 10f, false);
        PlaceProp(root, Desk2W, "Rec_Desk_L2", new Vector3(-4.6f, 0f, 11.5f), -8f, true);
        PlaceProp(root, Tower, "Rec_Tower_L2", new Vector3(-4.3f, 0.89f, 11.6f), 18f, false);
        PlaceProp(root, ChairBlack, "Rec_Chair_L1", new Vector3(-3.3f, 0.17f, 6.4f), 130f, false);
        PlaceProp(root, ChairGrey, "Rec_Chair_Tipped", new Vector3(-5.8f, 0.45f, 14.5f), 55f, false, tiltX: 78f);

        // Right side: tall bookcases, open file cabinets, coffee station, desk cover
        PlaceProp(root, BookcaseBack, "Rec_Bookcase_R1", new Vector3(7.2f, 0f, 3.0f), -90f, true);
        PlaceProp(root, Bookcase, "Rec_Bookcase_R2", new Vector3(7.2f, 0f, 6.0f), -90f, true);
        PlaceProp(root, CoffeeMachine, "Rec_Coffee_R", new Vector3(6.6f, 0f, 10.5f), -90f, true);
        PlaceProp(root, CabLargeOpen, "Rec_Cab_R1", new Vector3(6.8f, 0f, 16.0f), -95f, true);
        PlaceProp(root, Desk1AltW, "Rec_Desk_R2", new Vector3(4.8f, 0f, 20.5f), -165f, true);
        PlaceProp(root, Monitor, "Rec_Monitor_R2", new Vector3(4.9f, 0.89f, 20.6f), 170f, false);
        PlaceProp(root, PaperStackLarge, "Rec_Papers_R2", new Vector3(4.2f, 0.89f, 20.2f), 22f, false);

        // Clutter & cardboard box stacks (echoing reference photo!)
        PlaceTrashCluster(root, "Rec_Trash_L1", new Vector3(-6.2f, 0f, 8.2f), 11);
        PlaceTrashCluster(root, "Rec_Trash_L2", new Vector3(-5.8f, 0f, 18.8f), 23);
        PlaceTrashCluster(root, "Rec_Trash_R1", new Vector3(5.6f, 0f, 13.4f), 37);
        PlaceTrashCluster(root, "Rec_Trash_Corner", new Vector3(-6.0f, 0f, 25.0f), 41);

        // Mid-room waist-high cover desk near Z=14 (clear center/flank lanes)
        PlaceProp(root, DividerWoodLow, "Rec_LowCover_L", new Vector3(-3.8f, 0f, 15.2f), 6f, true);
        PlaceProp(root, CabLarge, "Rec_CoverCab_R", new Vector3(4.0f, 0f, 14.5f), -12f, true);
    }

    // =========================================================================
    // Zone 2: Collapsed Cubicle Hallway + Slide Obstacle (Z = 28..62, W = 12, H = 5.4)
    // =========================================================================

    private static void BuildZone2_CubicleHallway(Transform root)
    {
        BuildEnclosedRoom(root, "CubicleHallway",
            zStart: 28f, zEnd: 62f, width: 12f, height: 5.4f,
            backOpeningWidth: 6.2f, frontOpeningWidth: 6.8f, frontOpeningHeight: 4.2f,
            windowCountLeft: 3, lightRows: 3);

        PlaceCheckpoint(root, "Checkpoint_01_Hallway", new Vector3(0f, 1.0f, 30.0f));

        // Left & right office dividers, desks, cabinets framing the sprint lane
        PlaceProp(root, DividerWood, "Hall_Div_R1", new Vector3(4.4f, 0f, 33.5f), 0f, true);
        PlaceProp(root, Desk2W, "Hall_Desk_L1", new Vector3(-4.2f, 0f, 34.5f), 90f, true);
        PlaceProp(root, Monitor, "Hall_Mon_L1", new Vector3(-4.2f, 0.89f, 34.3f), 80f, false);
        PlaceProp(root, ChairBlack, "Hall_Chair_L1", new Vector3(-3.0f, 0.17f, 36.2f), 40f, false);

        PlaceProp(root, CabLargeOpen, "Hall_Cab_R1", new Vector3(4.8f, 0f, 38.5f), -90f, true);
        PlaceTrashCluster(root, "Hall_Trash_1", new Vector3(-4.5f, 0f, 39.2f), 53);

        // Collapsed Low Beam / Fallen Duct at Z = 43.0 (1.38m clearance for clean slide-under!)
        Transform slideGroup = new GameObject("SlideObstacle").transform;
        slideGroup.SetParent(root, false);
        CreateBox(slideGroup, "CollapsedBeam", new Vector3(0f, 2.38f, 43.0f), new Vector3(11.6f, 2.0f, 2.4f), matTrimDark, 0, true);
        CreateBox(slideGroup, "BeamHazardStrip", new Vector3(0f, 1.44f, 41.78f), new Vector3(5.6f, 0.12f, 0.06f), matHazardTrim, 0, false);
        CreateBox(slideGroup, "SidePillar_L", new Vector3(-4.4f, 0.7f, 43.0f), new Vector3(2.8f, 1.4f, 2.4f), matWoodPanel, 0, true);
        CreateBox(slideGroup, "SidePillar_R", new Vector3(4.4f, 0.7f, 43.0f), new Vector3(2.8f, 1.4f, 2.4f), matWoodPanel, 0, true);
        PlaceTimeOrb(root, "Hall_Slide_TimeOrb", new Vector3(0f, 0.78f, 43.0f), 4f);

        // Post-slide skirmish space (Z = 47..60)
        PlaceProp(root, Desk1W, "Hall_Desk_L2", new Vector3(-4.1f, 0f, 50.5f), 82f, true);
        PlaceProp(root, Desk1AltW, "Hall_Desk_R2", new Vector3(4.1f, 0f, 52.5f), -85f, true);
        PlaceProp(root, Bookcase, "Hall_Book_R3", new Vector3(5.2f, 0f, 58.0f), -90f, true);
        PlaceProp(root, PaperStackLarge, "Hall_Paper_1", new Vector3(-3.9f, 0.89f, 50.4f), 15f, false);
        PlaceTrashCluster(root, "Hall_Trash_2", new Vector3(-4.3f, 0f, 57.2f), 61);
        PlaceTrashCluster(root, "Hall_Trash_3", new Vector3(4.2f, 0f, 47.8f), 71);
    }

    // =========================================================================
    // Zone 3: Sunlit Main Office Bullpen (Z = 62..106, W = 22, H = 6.2)
    // =========================================================================

    private static void BuildZone3_OfficeBullpen(Transform root)
    {
        BuildEnclosedRoom(root, "OfficeBullpen",
            zStart: 62f, zEnd: 106f, width: 22f, height: 6.2f,
            backOpeningWidth: 6.8f, frontOpeningWidth: 7.0f, frontOpeningHeight: 4.3f,
            windowCountLeft: 4, lightRows: 4);

        PlaceCheckpoint(root, "Checkpoint_02_Bullpen", new Vector3(0f, 1.0f, 64.5f));

        // Central conference table cover island (Z = 82)
        PlaceProp(root, ConfDesk, "Bullpen_ConfTable", new Vector3(0f, 0f, 82.0f), 90f, true);
        PlaceProp(root, Monitor, "Bullpen_ConfMon1", new Vector3(-0.6f, 0.89f, 81.2f), 25f, false);
        PlaceProp(root, PaperStackLarge, "Bullpen_ConfPap", new Vector3(0.5f, 0.89f, 82.8f), -12f, false);

        // Left & right cubicle clusters with generous 4.5m combat lanes
        Vector3[] deskPos =
        {
            new Vector3(-6.2f, 0f, 70.5f),
            new Vector3(-5.8f, 0f, 80.5f),
            new Vector3(-6.5f, 0f, 92.0f),
            new Vector3(6.2f, 0f, 71.5f),
            new Vector3(6.4f, 0f, 83.5f),
            new Vector3(5.8f, 0f, 94.0f),
        };
        float[] deskYaws = { 12f, -15f, 8f, -168f, 175f, -155f };
        for (int i = 0; i < deskPos.Length; i++)
        {
            string fbx = (i % 2 == 0) ? Desk1W : Desk2W;
            PlaceProp(root, fbx, $"Bullpen_Desk_{i}", deskPos[i], deskYaws[i], true);
            PlaceProp(root, Monitor, $"Bullpen_Mon_{i}", deskPos[i] + new Vector3(0.2f, 0.89f, 0.1f), deskYaws[i] + 15f, false);
            PlaceProp(root, (i % 2 == 0) ? ChairBlack : ChairGrey, $"Bullpen_Chair_{i}",
                deskPos[i] + new Vector3((i < 3 ? 1.3f : -1.3f), 0.17f, 0.6f), deskYaws[i] + 95f, false);
        }

        // Low cubicle dividers & cabinets for tactical cover
        PlaceProp(root, DividerWoodLow, "Bullpen_Div_L1", new Vector3(-3.4f, 0f, 75.5f), 90f, true);
        PlaceProp(root, DividerWoodLow, "Bullpen_Div_R1", new Vector3(3.6f, 0f, 88.5f), 90f, true);
        PlaceProp(root, CabLargest, "Bullpen_Cab_R1", new Vector3(9.8f, 0f, 76.0f), -90f, true);
        PlaceProp(root, CabLargeOpen, "Bullpen_Cab_R2", new Vector3(9.8f, 0f, 80.0f), -90f, true);
        PlaceProp(root, BookcaseBack, "Bullpen_Book_R1", new Vector3(10.1f, 0f, 68.0f), -90f, true);
        PlaceProp(root, Bookcase, "Bullpen_Book_R2", new Vector3(10.1f, 0f, 90.0f), -90f, true);
        PlaceProp(root, WaterCooler, "Bullpen_Cooler", new Vector3(9.6f, 0f, 97.5f), -110f, true);
        PlaceProp(root, CoffeeMachine, "Bullpen_Coffee", new Vector3(9.4f, 0f, 101.0f), -90f, true);

        // Rich floor clutter & cardboard piles near windows and corners
        PlaceTrashCluster(root, "Bullpen_Trash_L1", new Vector3(-8.8f, 0f, 67.5f), 83);
        PlaceTrashCluster(root, "Bullpen_Trash_L2", new Vector3(-8.6f, 0f, 77.0f), 89);
        PlaceTrashCluster(root, "Bullpen_Trash_L3", new Vector3(-8.9f, 0f, 88.5f), 97);
        PlaceTrashCluster(root, "Bullpen_Trash_L4", new Vector3(-8.4f, 0f, 100.0f), 101);
        PlaceTrashCluster(root, "Bullpen_Trash_R1", new Vector3(8.5f, 0f, 86.0f), 107);
        PlaceTrashCluster(root, "Bullpen_Trash_Center", new Vector3(-2.5f, 0f, 96.5f), 113);
    }

    // =========================================================================
    // Zone 4: Records & Archive Corridor + Pre-Chute Launch Deck (Z = 106..140, W = 14, H = 5.4)
    // =========================================================================

    private static void BuildZone4_RecordsCorridor(Transform root)
    {
        // Note: frontOpeningWidth = 10.5m opens cleanly into the Atrium Shaft!
        BuildEnclosedRoom(root, "RecordsCorridor",
            zStart: 106f, zEnd: 140f, width: 14f, height: 5.4f,
            backOpeningWidth: 7.0f, frontOpeningWidth: 10.5f, frontOpeningHeight: 5.0f,
            windowCountLeft: 3, lightRows: 3);

        // Dense archive shelves & cabinets along walls + staggered waist cover
        PlaceProp(root, CabLargest, "RecCor_Cab_R1", new Vector3(5.8f, 0f, 111.0f), -90f, true);
        PlaceProp(root, CabLargeOpen, "RecCor_Cab_R2", new Vector3(5.8f, 0f, 115.0f), -90f, true);
        PlaceProp(root, BookcaseBack, "RecCor_Book_R3", new Vector3(6.2f, 0f, 120.0f), -90f, true);
        PlaceProp(root, Bookcase, "RecCor_Book_R4", new Vector3(6.2f, 0f, 126.0f), -90f, true);

        PlaceProp(root, Desk2W, "RecCor_Desk_L1", new Vector3(-4.5f, 0f, 112.5f), 10f, true);
        PlaceProp(root, Desk1W, "RecCor_Desk_R1", new Vector3(3.8f, 0f, 118.5f), -170f, true);
        PlaceProp(root, CabLarge, "RecCor_Cover_L2", new Vector3(-3.8f, 0f, 124.5f), 20f, true);
        PlaceProp(root, PaperStackLarge, "RecCor_Paper_1", new Vector3(-4.2f, 0.89f, 112.5f), 5f, false);
        PlaceProp(root, Monitor, "RecCor_Mon_1", new Vector3(4.0f, 0.89f, 118.5f), 175f, false);

        PlaceTrashCluster(root, "RecCor_Trash_L1", new Vector3(-5.2f, 0f, 117.5f), 127);
        PlaceTrashCluster(root, "RecCor_Trash_L2", new Vector3(-5.0f, 0f, 129.0f), 131);
        PlaceTrashCluster(root, "RecCor_Trash_R1", new Vector3(5.0f, 0f, 130.0f), 137);

        // Pre-Chute Checkpoint & Launch Edge Trim at Z = 135..140
        PlaceCheckpoint(root, "Checkpoint_03_PreAtrium", new Vector3(0f, 1.0f, 135.0f));
        CreateBox(root, "LaunchLedgeTrim", new Vector3(0f, 0.02f, 139.85f), new Vector3(10.4f, 0.08f, 0.32f), matHazardTrim, GroundLayer, false);
    }

    // =========================================================================
    // Zone 5: Enclosed Collapsed Atrium Shaft — 2 Wall-Run Walls -> Portal Platform (Z = 140..180)
    // =========================================================================

    private static void BuildZone5_AtriumWallRunShaft(Transform root)
    {
        float zStart = 140f;
        float zEnd = 180f;
        float zLen = zEnd - zStart;
        float zMid = (zStart + zEnd) * 0.5f;
        float width = 15f;
        float halfW = width * 0.5f;
        float ceilingY = 10.5f;
        float pitY = -12f;
        float wallH = ceilingY - pitY;
        float wallMidY = (ceilingY + pitY) * 0.5f;

        // 1. Enclosed outer atrium shell (Layer 0 Default — NOT wall-runnable!)
        CreateBox(root, "Atrium_OuterWall_L", new Vector3(-halfW - 0.3f, wallMidY, zMid), new Vector3(0.6f, wallH, zLen + 0.8f), matAtriumConcrete, 0, true);
        CreateBox(root, "Atrium_OuterWall_R", new Vector3(halfW + 0.3f, wallMidY, zMid), new Vector3(0.6f, wallH, zLen + 0.8f), matAtriumConcrete, 0, true);
        CreateBox(root, "Atrium_EndWall", new Vector3(0f, wallMidY, zEnd + 0.3f), new Vector3(width + 1.2f, wallH, 0.6f), matAtriumConcrete, 0, true);
        // Back wall above the Zone 4 opening (from Y=5.0 to Y=10.5) and below launch floor (from Y=-12 to Y=-0.4)
        CreateBox(root, "Atrium_BackHeader", new Vector3(0f, 7.75f, zStart - 0.25f), new Vector3(width + 1.2f, 5.5f, 0.5f), matAtriumConcrete, 0, true);
        CreateBox(root, "Atrium_BackPitWall", new Vector3(0f, -6.2f, zStart - 0.25f), new Vector3(width + 1.2f, 11.6f, 0.5f), matAtriumConcrete, 0, true);

        // Pit floor + fallen office debris far below
        CreateBox(root, "Atrium_PitFloor", new Vector3(0f, pitY - 0.3f, zMid), new Vector3(width + 1.2f, 0.6f, zLen + 0.8f), matTrimDark, GroundLayer, true);
        PlaceProp(root, Desk1W, "Pit_DebrisDesk1", new Vector3(-2.5f, pitY, 150f), 32f, false, tiltX: 22f);
        PlaceProp(root, Desk2W, "Pit_DebrisDesk2", new Vector3(2.8f, pitY, 158f), -48f, false, tiltX: -18f);
        PlaceProp(root, CabLargeOpen, "Pit_DebrisCab", new Vector3(0.5f, pitY, 154f), 65f, false, tiltX: 74f);

        // Enclosed ceiling with bright overhead skylights
        CreateBox(root, "Atrium_Ceiling_L", new Vector3(-5.0f, ceilingY + 0.3f, zMid), new Vector3(5.6f, 0.6f, zLen + 0.8f), matCeiling, 0, true);
        CreateBox(root, "Atrium_Ceiling_R", new Vector3(5.0f, ceilingY + 0.3f, zMid), new Vector3(5.6f, 0.6f, zLen + 0.8f), matCeiling, 0, true);
        CreateBox(root, "Atrium_SkylightGlow", new Vector3(0f, ceilingY + 0.45f, zMid), new Vector3(4.8f, 0.3f, zLen - 2f), matWindowSky, 0, true);
        for (float z = zStart + 4f; z < zEnd; z += 6f)
            CreateBox(root, $"Atrium_SkylightBeam_{z:0}", new Vector3(0f, ceilingY - 0.1f, z), new Vector3(width, 0.45f, 0.45f), matTrimDark, 0, false);

        // 2. WALL-RUN WALL #1 (LEFT, Layer 6: Wall) — Inner face at X = -3.4, Z = 141.5..155.5 (14m long!)
        BuildWallRunPanel(root, "WallRun_01_Left",
            innerFaceX: -3.4f, isLeftWall: true, zStart: 141.5f, zEnd: 155.5f, yBottom: -0.5f, yTop: 5.5f);

        // 3. WALL-RUN WALL #2 (RIGHT, Layer 6: Wall) — Inner face at X = +3.4, Z = 152.0..166.5 (14.5m long, 3.5m overlap!)
        BuildWallRunPanel(root, "WallRun_02_Right",
            innerFaceX: 3.4f, isLeftWall: false, zStart: 152.0f, zEnd: 166.5f, yBottom: -0.5f, yTop: 5.5f);

        // 4. PORTAL LANDING PLATFORM (Z = 167.5..179.8, 12m wide, Y = 0.0)
        float platZStart = 167.5f;
        float platZEnd = 179.8f;
        float platLen = platZEnd - platZStart;
        float platMidZ = (platZStart + platZEnd) * 0.5f;
        CreateBox(root, "PortalPlatform_Floor", new Vector3(0f, -0.3f, platMidZ), new Vector3(12.0f, 0.6f, platLen), matWoodFloor, GroundLayer, true);
        CreateBox(root, "PortalPlatform_FrontTrim", new Vector3(0f, 0.02f, platZStart + 0.16f), new Vector3(12.0f, 0.08f, 0.32f), matHazardTrim, GroundLayer, false);
        // Support pillars down into pit so platform looks architecturally grounded
        CreateBox(root, "PortalPlatform_Pillar_L", new Vector3(-5.2f, -6.2f, platZStart + 1.0f), new Vector3(1.1f, 12.0f, 1.1f), matTrimDark, 0, true);
        CreateBox(root, "PortalPlatform_Pillar_R", new Vector3(5.2f, -6.2f, platZStart + 1.0f), new Vector3(1.1f, 12.0f, 1.1f), matTrimDark, 0, true);

        // Side framing props on the Portal Platform (clear center path to Portal)
        PlaceProp(root, CabLarge, "PortalPlat_Cab_L", new Vector3(-4.8f, 0f, 174.5f), 25f, true);
        PlaceProp(root, Bookcase, "PortalPlat_Book_R", new Vector3(5.1f, 0f, 174.0f), -90f, true);
        PlaceTrashCluster(root, "PortalPlat_Trash_L", new Vector3(-4.4f, 0f, 171.0f), 149);

        // 5. OPEN LEVEL 2 EXIT PORTAL (no lock, no sign!)
        GameObject exitGo = new GameObject("Level2 Exit");
        exitGo.transform.SetParent(root, false);
        exitGo.transform.SetPositionAndRotation(new Vector3(0f, 0.1f, 176.2f), Quaternion.identity);

        BoxCollider portalCol = exitGo.AddComponent<BoxCollider>();
        portalCol.isTrigger = true;
        portalCol.center = new Vector3(0f, 1.6f, 0f);
        portalCol.size = new Vector3(3.4f, 3.4f, 1.8f);

        PortalTrigger pt = exitGo.AddComponent<PortalTrigger>();
        SerializedObject soPt = new SerializedObject(pt);
        soPt.FindProperty("targetScene").stringValue = "Level2";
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
            visual.transform.localScale = Vector3.one * 1.15f;
        }

        // Dramatic lighting inside the Atrium Shaft
        AddPointLight(root, "Atrium_Wall1_Light", new Vector3(0f, 4.6f, 148f), new Color(0.72f, 0.90f, 1.0f), 24f, 24f);
        AddPointLight(root, "Atrium_Wall2_Light", new Vector3(0f, 4.6f, 160f), new Color(0.72f, 0.90f, 1.0f), 24f, 24f);
        AddPointLight(root, "Atrium_Portal_Rim", new Vector3(0f, 3.8f, 174.5f), new Color(0.35f, 0.85f, 1.0f), 28f, 22f);
    }

    private static void BuildWallRunPanel(
        Transform parent, string name, float innerFaceX, bool isLeftWall,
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

        // Main wall-runnable collider panel ON LAYER 6 (Wall)
        CreateBox(group, "RunnableSurface", new Vector3(centerX, midY, midZ), new Vector3(thickness, height, length), matWallRunPanel, WallLayer, true);

        // Support struts tying panel cleanly to the outer atrium wall
        float strutX = isLeftWall ? (-7.5f + centerX) * 0.5f : (7.5f + centerX) * 0.5f;
        float strutW = Mathf.Abs((isLeftWall ? -7.5f : 7.5f) - centerX);
        CreateBox(group, "SupportBeam_Top", new Vector3(strutX, yTop - 0.35f, midZ), new Vector3(strutW, 0.45f, length - 0.6f), matTrimDark, 0, false);
        CreateBox(group, "SupportBeam_Bot", new Vector3(strutX, yBottom + 0.35f, midZ), new Vector3(strutW, 0.45f, length - 0.6f), matTrimDark, 0, false);

        // Crisp glowing speed stripes on the inner face (purely visual cue, zero text!)
        float stripeX = isLeftWall ? (innerFaceX + 0.02f) : (innerFaceX - 0.02f);
        CreateBox(group, "SpeedStripe_Upper", new Vector3(stripeX, 2.85f, midZ), new Vector3(0.04f, 0.14f, length - 0.6f), matWallRunStripe, 0, false);
        CreateBox(group, "SpeedStripe_Lower", new Vector3(stripeX, 1.35f, midZ), new Vector3(0.04f, 0.14f, length - 0.6f), matWallRunStripe, 0, false);
        CreateBox(group, "FrameTop", new Vector3(stripeX, yTop - 0.12f, midZ), new Vector3(0.08f, 0.24f, length), matTrimDark, 0, false);
        CreateBox(group, "FrameBottom", new Vector3(stripeX, yBottom + 0.12f, midZ), new Vector3(0.08f, 0.24f, length), matTrimDark, 0, false);
    }

    // =========================================================================
    // Enemies (14 total: 6 RangedCrystal, 3 CrystalTurret, 5 ExplodingDrone)
    // =========================================================================

    private static void PlaceEnemies(Transform root, GameObject explodingDronePrefab)
    {
        GameObject rangedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RangedEnemyPath);
        GameObject turretPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurretEnemyPath);

        // Zone 1 — Abandoned Reception (2 enemies: first kill within ~2-3s!)
        SpawnHealthEnemy(root, rangedPrefab, "Z1_Ranged_1", new Vector3(-2.6f, 0f, 17.5f), 165f, 4f);
        SpawnDrone(root, explodingDronePrefab, "Z1_Drone_1", new Vector3(3.2f, 2.2f, 23.5f), 180f);

        // Zone 2 — Collapsed Cubicle Hallway (3 enemies)
        SpawnHealthEnemy(root, rangedPrefab, "Z2_Ranged_1", new Vector3(2.4f, 0f, 36.5f), 195f, 4f);
        SpawnDrone(root, explodingDronePrefab, "Z2_Drone_1", new Vector3(-2.0f, 2.1f, 51.5f), 170f);
        SpawnHealthEnemy(root, turretPrefab, "Z2_Turret_1", new Vector3(3.1f, 0f, 56.5f), 205f, 5f);

        // Zone 3 — Sunlit Main Office Bullpen (5 enemies)
        SpawnHealthEnemy(root, rangedPrefab, "Z3_Ranged_1", new Vector3(-4.5f, 0f, 74.0f), 150f, 4f);
        SpawnDrone(root, explodingDronePrefab, "Z3_Drone_1", new Vector3(4.8f, 2.3f, 79.0f), 195f);
        SpawnHealthEnemy(root, turretPrefab, "Z3_Turret_Center", new Vector3(0.0f, 0f, 86.5f), 180f, 5f);
        SpawnHealthEnemy(root, rangedPrefab, "Z3_Ranged_2", new Vector3(5.6f, 0f, 95.5f), 205f, 4f);
        SpawnDrone(root, explodingDronePrefab, "Z3_Drone_2", new Vector3(-4.6f, 2.3f, 99.5f), 160f);

        // Zone 4 — Records Corridor (3 enemies, last drone gives fresh 10s before wall-run!)
        SpawnHealthEnemy(root, rangedPrefab, "Z4_Ranged_1", new Vector3(-2.8f, 0f, 114.5f), 170f, 4f);
        SpawnHealthEnemy(root, turretPrefab, "Z4_Turret_1", new Vector3(3.2f, 0f, 122.0f), 200f, 5f);
        SpawnDrone(root, explodingDronePrefab, "Z4_Drone_PreShaft", new Vector3(0.0f, 2.2f, 130.5f), 180f);

        // Zone 5 — Atrium Portal Edge (1 hovering ExplodingDrone for clutch mid-wall-run kill!)
        SpawnDrone(root, explodingDronePrefab, "Z5_Drone_PortalGuard", new Vector3(0.0f, 2.6f, 169.0f), 180f, detectRange: 18f);
    }

    private static void SpawnHealthEnemy(Transform parent, GameObject prefab, string name, Vector3 pos, float yaw, float secondsReward)
    {
        if (prefab == null) return;
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

        HealthTimeReward reward = go.GetComponent<HealthTimeReward>();
        if (reward == null) reward = go.AddComponent<HealthTimeReward>();
        reward.secondsReward = secondsReward;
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
    // Enclosed Room Builder (Wood Wainscot, Cream Plaster, Sunlit Windows, Radiators, Ceiling)
    // =========================================================================

    private static void BuildEnclosedRoom(
        Transform root, string prefix,
        float zStart, float zEnd, float width, float height,
        float backOpeningWidth, float frontOpeningWidth, float frontOpeningHeight,
        int windowCountLeft, int lightRows)
    {
        Transform arch = new GameObject($"{prefix}_Architecture").transform;
        arch.SetParent(root, false);

        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;
        float halfW = width * 0.5f;
        float wallThick = 0.5f;
        float wainscotH = 1.35f;

        // 1. Floor (Ground layer)
        CreateBox(arch, "Floor", new Vector3(0f, -0.25f, midZ), new Vector3(width + 1f, 0.5f, length + 0.2f), matWoodFloor, GroundLayer, true);

        // 2. Ceiling + structural cross beams + warm fluorescent light panels
        CreateBox(arch, "Ceiling", new Vector3(0f, height + 0.25f, midZ), new Vector3(width + 1f, 0.5f, length + 0.2f), matCeiling, 0, true);
        int beamCount = Mathf.Max(2, Mathf.RoundToInt(length / 7f));
        for (int i = 1; i < beamCount; i++)
        {
            float bz = Mathf.Lerp(zStart, zEnd, (float)i / beamCount);
            CreateBox(arch, $"CeilingBeam_{i}", new Vector3(0f, height - 0.18f, bz), new Vector3(width, 0.36f, 0.35f), matTrimDark, 0, false);
        }
        for (int i = 0; i < lightRows; i++)
        {
            float lz = Mathf.Lerp(zStart + 4f, zEnd - 4f, lightRows == 1 ? 0.5f : (float)i / (lightRows - 1));
            CreateBox(arch, $"Fluorescent_{i}", new Vector3(0f, height - 0.04f, lz), new Vector3(Mathf.Min(3.4f, width * 0.3f), 0.08f, 1.4f), matCeilingLight, 0, false);
            AddPointLight(arch, $"RoomLight_{i}", new Vector3(0f, height - 0.65f, lz), new Color(1.0f, 0.94f, 0.84f), 20f, Mathf.Max(18f, width * 1.15f));
        }

        // 3. Right Wall (+X): Solid wood wainscot + aged cream plaster + wood pilasters
        CreateBox(arch, "RightWall_Wainscot", new Vector3(halfW + wallThick * 0.5f, wainscotH * 0.5f, midZ), new Vector3(wallThick, wainscotH, length), matWoodPanel, 0, true);
        CreateBox(arch, "RightWall_Upper", new Vector3(halfW + wallThick * 0.5f, wainscotH + (height - wainscotH) * 0.5f, midZ), new Vector3(wallThick, height - wainscotH, length), matWallPlaster, 0, true);
        CreateBox(arch, "RightWall_Rail", new Vector3(halfW - 0.04f, wainscotH, midZ), new Vector3(0.08f, 0.1f, length), matTrimDark, 0, false);
        for (float pz = zStart + 4f; pz < zEnd - 2f; pz += 7.5f)
            CreateBox(arch, $"RightPilaster_{pz:0}", new Vector3(halfW - 0.08f, height * 0.5f, pz), new Vector3(0.18f, height, 0.45f), matWoodPanel, 0, false);

        // 4. Left Wall (-X): Real Sunlit Window Cutouts + Wood Wainscot + Teal Radiators + Sill Boxes!
        BuildWindowedLeftWall(arch, zStart, zEnd, -halfW, height, wainscotH, wallThick, windowCountLeft);

        // 5. Back Wall (at zStart)
        if (backOpeningWidth <= 0.1f)
        {
            CreateBox(arch, "BackWall_Wainscot", new Vector3(0f, wainscotH * 0.5f, zStart - wallThick * 0.5f), new Vector3(width + 1f, wainscotH, wallThick), matWoodPanel, 0, true);
            CreateBox(arch, "BackWall_Upper", new Vector3(0f, wainscotH + (height - wainscotH) * 0.5f, zStart - wallThick * 0.5f), new Vector3(width + 1f, height - wainscotH, wallThick), matWallPlaster, 0, true);
        }
        else
        {
            BuildPartitionWallWithOpening(arch, "BackWall", zStart, width, height, backOpeningWidth, 4.2f, wallThick);
        }

        // 6. Front Wall (at zEnd) with framed doorway opening
        if (frontOpeningWidth > 0.1f)
            BuildPartitionWallWithOpening(arch, "FrontWall", zEnd, width, height, frontOpeningWidth, frontOpeningHeight, wallThick);
    }

    private static void BuildWindowedLeftWall(
        Transform parent, float zStart, float zEnd, float wallX, float height, float wainscotH, float wallThick, int windowCount)
    {
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;
        float sillY = 1.40f;
        float headY = Mathf.Min(height - 0.55f, 4.45f);
        float winH = headY - sillY;

        // Solid wood wainscot below windows (0..sillY) and plaster header above (headY..height)
        CreateBox(parent, "LeftWall_Wainscot", new Vector3(wallX - wallThick * 0.5f, sillY * 0.5f, midZ), new Vector3(wallThick, sillY, length), matWoodPanel, 0, true);
        CreateBox(parent, "LeftWall_Sill", new Vector3(wallX + 0.08f, sillY, midZ), new Vector3(0.32f, 0.10f, length), matWindowFrame, 0, true);
        CreateBox(parent, "LeftWall_Header", new Vector3(wallX - wallThick * 0.5f, headY + (height - headY) * 0.5f, midZ), new Vector3(wallThick, height - headY, length), matWallPlaster, 0, true);

        // Invisible window glass collider so player/enemies can never clip outside the building
        CreateBox(parent, "LeftWall_GlassCollider", new Vector3(wallX - wallThick * 0.5f, sillY + winH * 0.5f, midZ), new Vector3(0.15f, winH, length), null, 0, true, renderMesh: false);

        // Segment pillars between real sunlit window openings
        float bayLen = length / Mathf.Max(1, windowCount);
        float pillarZ = Mathf.Clamp(bayLen * 0.24f, 1.4f, 2.8f);

        for (int i = 0; i <= windowCount; i++)
        {
            float pz = zStart + i * bayLen;
            float pSize = (i == 0 || i == windowCount) ? pillarZ * 0.6f : pillarZ;
            float pCenter = (i == 0) ? (zStart + pSize * 0.5f) : (i == windowCount) ? (zEnd - pSize * 0.5f) : pz;
            CreateBox(parent, $"LeftWall_Pillar_{i}", new Vector3(wallX - wallThick * 0.5f, sillY + winH * 0.5f, pCenter), new Vector3(wallThick, winH, pSize), matWoodPanel, 0, true);
        }

        // Continuous bright sunlit sky backdrop outside the entire windowed wall (CastShadows = Off so sun shines right through!)
        GameObject sky = CreateBox(parent, "WinSkyBackdrop_Full", new Vector3(wallX - 2.2f, sillY + winH * 0.5f, midZ), new Vector3(0.1f, height + 3.0f, length + 4.0f), matWindowSky, 0, false);
        sky.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // For each window bay: white mullions + vintage teal radiator underneath + stacked cardboard boxes on sill
        for (int i = 0; i < windowCount; i++)
        {
            float wz = zStart + (i + 0.5f) * bayLen;
            float winW = bayLen - pillarZ;

            // Window mullions (vertical & horizontal dividers — real shadow casters!)
            CreateBox(parent, $"WinFrame_Bot_{i}", new Vector3(wallX - 0.12f, sillY + 0.07f, wz), new Vector3(0.16f, 0.12f, winW), matWindowFrame, 0, false);
            CreateBox(parent, $"WinFrame_Top_{i}", new Vector3(wallX - 0.12f, headY - 0.07f, wz), new Vector3(0.16f, 0.12f, winW), matWindowFrame, 0, false);
            CreateBox(parent, $"WinMullion_V1_{i}", new Vector3(wallX - 0.12f, sillY + winH * 0.5f, wz - winW * 0.18f), new Vector3(0.12f, winH, 0.10f), matWindowFrame, 0, false);
            CreateBox(parent, $"WinMullion_V2_{i}", new Vector3(wallX - 0.12f, sillY + winH * 0.5f, wz + winW * 0.18f), new Vector3(0.12f, winH, 0.10f), matWindowFrame, 0, false);
            CreateBox(parent, $"WinMullion_H_{i}", new Vector3(wallX - 0.12f, sillY + winH * 0.66f, wz), new Vector3(0.10f, 0.08f, winW), matWindowFrame, 0, false);

            // Cast-iron vintage radiator under every window (just like the reference photo!)
            BuildRadiator(parent, $"Radiator_{i}", new Vector3(wallX + 0.22f, 0.58f, wz));
        }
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

    private static void BuildPartitionWallWithOpening(
        Transform parent, string name, float zPos, float totalWidth, float height,
        float openW, float openH, float wallThick)
    {
        float sideW = Mathf.Max(0.4f, (totalWidth - openW) * 0.5f);
        float sideOffsetX = openW * 0.5f + sideW * 0.5f;

        CreateBox(parent, $"{name}_SideL", new Vector3(-sideOffsetX, height * 0.5f, zPos), new Vector3(sideW, height, wallThick), matWoodPanel, 0, true);
        CreateBox(parent, $"{name}_SideR", new Vector3(sideOffsetX, height * 0.5f, zPos), new Vector3(sideW, height, wallThick), matWoodPanel, 0, true);

        float headerH = Mathf.Max(0.2f, height - openH);
        CreateBox(parent, $"{name}_Header", new Vector3(0f, openH + headerH * 0.5f, zPos), new Vector3(openW + 0.4f, headerH, wallThick), matWallPlaster, 0, true);

        // Dark wood doorframe trim around opening
        CreateBox(parent, $"{name}_FrameL", new Vector3(-openW * 0.5f, openH * 0.5f, zPos), new Vector3(0.22f, openH, wallThick + 0.12f), matTrimDark, 0, false);
        CreateBox(parent, $"{name}_FrameR", new Vector3(openW * 0.5f, openH * 0.5f, zPos), new Vector3(0.22f, openH, wallThick + 0.12f), matTrimDark, 0, false);
        CreateBox(parent, $"{name}_FrameTop", new Vector3(0f, openH, zPos), new Vector3(openW + 0.44f, 0.22f, wallThick + 0.12f), matTrimDark, 0, false);
    }

    // =========================================================================
    // Props, Trash Clutter, Checkpoints, Time Orbs, Primitives
    // =========================================================================

    private static void PlaceProp(Transform parent, string fbxPath, string name, Vector3 pos, float yaw, bool addCollider, float tiltX = 0f)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (asset == null) return;

        // Unit-scale wrapper preserves FBX native localRotation (-90 X from Blender) and localScale (100)
        // while keeping BoxCollider sizes exact in world meters!
        GameObject wrapper = new GameObject(name);
        wrapper.transform.SetParent(parent, false);
        wrapper.transform.SetPositionAndRotation(pos, Quaternion.Euler(tiltX, yaw, 0f));

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.transform.SetParent(wrapper.transform, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = asset.transform.localRotation;
        go.transform.localScale = asset.transform.localScale;

        // Snap mesh bottom flush to pos.y so props never float or sink
        Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length > 0)
        {
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            float deltaY = pos.y - b.min.y;
            wrapper.transform.position += Vector3.up * deltaY;

            if (addCollider && wrapper.GetComponentInChildren<Collider>() == null)
            {
                // Compute axis-aligned bounds in wrapper local space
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
        string[] clutterNames = { "News_Stack", "Paper_1", "Paper_2", "TrashBag_1", "TrashBag_2", "Coffee_Cup", "Can_1", "Wooden_Plank_1" };

        // 2-3 cardboard boxes (stacked or scattered)
        int boxes = 2 + rng.Next(2);
        for (int i = 0; i < boxes; i++)
        {
            string meshName = boxNames[rng.Next(boxNames.Length)];
            if (!trashMeshes.TryGetValue(meshName, out Mesh m)) continue;
            Vector3 offset = new Vector3((float)(rng.NextDouble() * 1.4 - 0.7), i == 2 ? 0.42f : 0f, (float)(rng.NextDouble() * 1.4 - 0.7));
            SpawnTrashPiece(cluster, $"{meshName}_{i}", m, offset, (float)(rng.NextDouble() * 360.0), 1.15f);
        }

        // 3-4 small paper/trash debris pieces around the boxes
        int pieces = 3 + rng.Next(2);
        for (int i = 0; i < pieces; i++)
        {
            string meshName = clutterNames[rng.Next(clutterNames.Length)];
            if (!trashMeshes.TryGetValue(meshName, out Mesh m)) continue;
            Vector3 offset = new Vector3((float)(rng.NextDouble() * 2.2 - 1.1), 0.02f, (float)(rng.NextDouble() * 2.2 - 1.1));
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
        mr.sharedMaterial = trashSharedMat != null ? trashSharedMat : matWoodPanel;
    }

    private static void PlaceCheckpoint(Transform parent, string name, Vector3 pos)
    {
        GameObject cp = new GameObject(name);
        cp.transform.SetParent(parent, false);
        cp.transform.SetPositionAndRotation(pos, Quaternion.identity);
        BoxCollider col = cp.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(11f, 3.6f, 2.2f);
        cp.AddComponent<CheckpointTrigger>();
    }

    private static void PlaceTimeOrb(Transform parent, string name, Vector3 pos, float secondsBonus)
    {
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = name;
        orb.transform.SetParent(parent, false);
        orb.transform.position = pos;
        orb.transform.localScale = Vector3.one * 0.55f;
        orb.GetComponent<Renderer>().sharedMaterial = matTimeOrb;
        SphereCollider col = orb.GetComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 1.6f;

        TimeOrb comp = orb.AddComponent<TimeOrb>();
        SerializedObject so = new SerializedObject(comp);
        SerializedProperty bonusProp = so.FindProperty("secondsBonus");
        if (bonusProp != null) bonusProp.floatValue = secondsBonus;
        so.ApplyModifiedPropertiesWithoutUndo();

        AddPointLight(orb.transform, "OrbGlow", Vector3.zero, new Color(1f, 0.85f, 0.25f), 5f, 5f);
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

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        if (slash <= 0) return;
        EnsureFolder(path.Substring(0, slash));
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }
}
