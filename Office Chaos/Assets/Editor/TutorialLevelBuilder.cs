using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Builds the redesigned closed-space 10-step Tutorial Facility ("THE ONBOARDING FACILITY"):
/// - 100% enclosed bright daylight modern office training center (zero void islands, zero world-space signs)
/// - Keeps the dynamic InputAction keybinding HUD (TutorialStepController + TutorialLevelUI.uxml)
///   and forgiving TutorialKillZone (instant fade-respawn on pit falls or low HP)
/// - Saves to BOTH Assets/Scenes/TutorialLevel.unity AND Assets/Scenes/TutorialScene.unity
///   so Main Menu's Tutorial button and direct scene loads always run this redesigned tutorial.
/// Run via: Tools -> Tutorial Level -> Build Complete TutorialLevel (or Tools -> Build TutorialLevel)
/// </summary>
public static class TutorialLevelBuilder
{
    public const string ScenePath = "Assets/Scenes/TutorialLevel.unity";
    public const string MenuTutorialScenePath = "Assets/Scenes/TutorialScene.unity";
    private const string MaterialFolder = "Assets/Materials/TutorialLevel";

    private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    private const string InputActionsPath = "Assets/Input/PlayerControls.inputactions";
    private const string TutorialUxmlPath = "Assets/UI/TutorialLevelUI.uxml";
    private const string PanelSettingsPath = "Assets/UI/GameUIPanelSettings.asset";
    private const string VolumeProfilePath = "Assets/Settings/DefaultVolumeProfile.asset";
    private const string StartPortalPath = "Assets/Reversed Interactive/The Portal Collection/Prefabs/PortalOne.prefab";
    private const string ExitPortalPath = "Assets/Reversed Interactive/The Portal Collection/Prefabs/PortalTwo.prefab";

    private const string PistolPickupPath = "Assets/Baloglan/Weapons/Pickups/PistolPickup.prefab";
    private const string ShotgunPickupPath = "Assets/Baloglan/Weapons/Pickups/TripleShotgunPickup.prefab";
    private const string TurretEnemyPath = "Assets/Baloglan/Enemy/Turret/CrystalTurret.prefab";

    // Office FBX props
    private const string Desk1W = "Assets/OFFICE/desks/desk1_weathered.fbx";
    private const string ConfDesk = "Assets/OFFICE/desks/conference_desk.fbx";
    private const string ChairBlack = "Assets/OFFICE/chairs/office_chair_black.fbx";
    private const string CouchBlue = "Assets/OFFICE/couches/couch_large_blue.fbx";
    private const string MonitorFbx = "Assets/OFFICE/computers/computer_monitor.fbx";
    private const string DividerBlueLow = "Assets/OFFICE/dividers/divider_black_blue_low.fbx";

    private const int DefaultLayer = 0;
    private const int GroundLayer = 3;
    private const int WallLayer = 6;

    // Bright Daylight Training Facility Materials
    private static Material matFloor;
    private static Material matFloorLane;
    private static Material matOakPanel;
    private static Material matPlaster;
    private static Material matCeiling;
    private static Material matCeilingLight;
    private static Material matDaySky;
    private static Material matWindowFrame;
    private static Material matSteelDark;
    private static Material matWallRunPanel;
    private static Material matWallRunStripe;
    private static Material matBlastPad;
    private static Material matSlideBeam;
    private static Material matBarrier;
    private static Material matPitFloor;

    private static WeaponController sceneWeapons;
    private static Health scenePlayerHealth;
    private static UIDocument sceneTutorialUiDoc;
    private static TutorialStepController sceneStepController;
    private static readonly List<TutorialStepTrigger> pendingTriggers = new List<TutorialStepTrigger>();

    [MenuItem("Tools/Tutorial Level/Phase 2 - Build Complete TutorialLevel")]
    [MenuItem("Tools/Build TutorialLevel")]
    public static void BuildTutorialLevel()
    {
        EnsureFolder("Assets/Materials");
        EnsureFolder(MaterialFolder);
        EnsureFolder("Assets/Scenes");

        InitMaterials();
        sceneWeapons = null;
        scenePlayerHealth = null;
        sceneTutorialUiDoc = null;
        sceneStepController = null;
        pendingTriggers.Clear();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        SetupLighting();

        Transform gameplayRoot = new GameObject("Gameplay").transform;
        Transform baysRoot = new GameObject("TrainingBays").transform;
        Transform flowRoot = new GameObject("TutorialFlow").transform;

        SetupPlayerAndSafety(gameplayRoot);
        BuildTutorialUI(flowRoot);

        // Build all 10 interconnected enclosed training bays (Z = -6..216)
        BuildBay1To3_WalkJumpDoubleJump(baysRoot, gameplayRoot);
        BuildBay4To6_SprintDashSlide(baysRoot, gameplayRoot);
        BuildBay7_WallRunChamber(baysRoot, gameplayRoot);
        Health[] rangeTargets = BuildBay8_PistolRange(baysRoot, gameplayRoot, out Transform rangeBarrier, out Collider rangeBarrierCol);
        BuildBay9_ShotgunBlastJump(baysRoot, gameplayRoot);
        Health[] finaleTargets = BuildBay10_MiniLevelFinale(baysRoot, gameplayRoot, out Transform finaleBarrier, out Collider finaleBarrierCol);

        // Wire step controller onto every trigger & target gate
        foreach (TutorialStepTrigger tr in pendingTriggers)
        {
            SerializedObject soTr = new SerializedObject(tr);
            soTr.FindProperty("controller").objectReferenceValue = sceneStepController;
            soTr.ApplyModifiedPropertiesWithoutUndo();
        }

        CreateTargetGate(flowRoot, "Gate_Bay8_PistolRange", rangeTargets, rangeBarrier, rangeBarrierCol, stepIndex: 7, completeOnClear: true);
        CreateTargetGate(flowRoot, "Gate_Bay10_MiniFinale", finaleTargets, finaleBarrier, finaleBarrierCol, stepIndex: 9, completeOnClear: true);

        // Save to BOTH TutorialLevel.unity and TutorialScene.unity so Main Menu always opens this redesigned tutorial
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        File.Copy(ScenePath, MenuTutorialScenePath, overwrite: true);
        AssetDatabase.ImportAsset(MenuTutorialScenePath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.SaveAssets();

        Debug.Log($"[TutorialLevelBuilder] Built enclosed 10-step Training Facility at {ScenePath} and synced {MenuTutorialScenePath}");
    }

    // =========================================================================
    // Materials & Bright Morning Training Lighting
    // =========================================================================

    private static void InitMaterials()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? lit;

        matFloor = MakeMat("Tut_Floor", lit, new Color(0.76f, 0.78f, 0.80f), 0.08f, 0.42f);
        matFloorLane = MakeMat("Tut_FloorLane", lit, new Color(0.18f, 0.62f, 0.86f), 0.10f, 0.50f, new Color(0.14f, 0.55f, 0.85f) * 0.65f);
        matOakPanel = MakeMat("Tut_OakPanel", lit, new Color(0.56f, 0.39f, 0.25f), 0.04f, 0.34f);
        matPlaster = MakeMat("Tut_Plaster", lit, new Color(0.90f, 0.91f, 0.93f), 0.0f, 0.14f);
        matCeiling = MakeMat("Tut_Ceiling", lit, new Color(0.84f, 0.86f, 0.88f), 0.0f, 0.12f);
        matCeilingLight = MakeMat("Tut_CeilingLight", unlit, new Color(1.0f, 0.99f, 0.95f), 0f, 0f, new Color(1.0f, 0.98f, 0.92f) * 1.8f);
        matDaySky = MakeMat("Tut_DaySky", unlit, new Color(0.74f, 0.88f, 1.0f), 0f, 0f, new Color(0.78f, 0.91f, 1.0f) * 1.35f);
        matWindowFrame = MakeMat("Tut_WindowFrame", lit, new Color(0.22f, 0.25f, 0.29f), 0.42f, 0.44f);
        matSteelDark = MakeMat("Tut_SteelDark", lit, new Color(0.24f, 0.27f, 0.31f), 0.50f, 0.48f);
        matWallRunPanel = MakeMat("Tut_WallRunPanel", lit, new Color(0.14f, 0.42f, 0.66f), 0.24f, 0.48f);
        matWallRunStripe = MakeMat("Tut_WallRunStripe", unlit, new Color(0.18f, 0.92f, 1.0f), 0f, 0f, new Color(0.18f, 0.92f, 1.0f) * 2.4f);
        matBlastPad = MakeMat("Tut_BlastPad", unlit, new Color(1.0f, 0.56f, 0.12f), 0f, 0f, new Color(1.0f, 0.56f, 0.12f) * 2.4f);
        matSlideBeam = MakeMat("Tut_SlideBeam", lit, new Color(0.92f, 0.66f, 0.14f), 0.25f, 0.42f);
        matBarrier = MakeMat("Tut_Barrier", unlit, new Color(0.95f, 0.26f, 0.22f), 0f, 0f, new Color(0.95f, 0.26f, 0.22f) * 1.6f);
        matPitFloor = MakeMat("Tut_PitFloor", lit, new Color(0.24f, 0.28f, 0.34f), 0.15f, 0.25f);
    }

    private static Material MakeMat(string name, Shader shader, Color baseCol, float metallic, float smoothness, Color? emission = null)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        else m.shader = shader;

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
        if (m.HasProperty("_Color")) m.SetColor("_Color", baseCol);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (emission.HasValue && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
        }
        else if (m.HasProperty("_EmissionColor"))
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    private static void SetupLighting()
    {
        Transform lightRoot = new GameObject("Lighting").transform;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.72f, 0.80f, 0.90f);
        RenderSettings.ambientEquatorColor = new Color(0.62f, 0.64f, 0.66f);
        RenderSettings.ambientGroundColor = new Color(0.42f, 0.40f, 0.38f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.78f, 0.84f, 0.92f);
        RenderSettings.fogStartDistance = 85f;
        RenderSettings.fogEndDistance = 240f;

        GameObject sunGo = new GameObject("MorningSun_DirectionalLight");
        sunGo.transform.SetParent(lightRoot, false);
        sunGo.transform.rotation = Quaternion.Euler(36f, 52f, 0f);
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.97f, 0.92f);
        sun.intensity = 1.95f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.55f;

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
    // Player, Checkpoints, Safety KillZone & Dynamic Keybinding HUD
    // =========================================================================

    private static void SetupPlayerAndSafety(Transform root)
    {
        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (playerPrefab != null)
        {
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.name = "Player";
            player.transform.SetParent(root, false);
            player.transform.SetPositionAndRotation(new Vector3(0f, 1.05f, -2.0f), Quaternion.identity);
            player.tag = "Player";

            scenePlayerHealth = player.GetComponent<Health>() ?? player.AddComponent<Health>();
            if (player.GetComponent<PlayerSlow>() == null) player.AddComponent<PlayerSlow>();
            if (player.GetComponent<PlayerHitReceiver>() == null) player.AddComponent<PlayerHitReceiver>();

            // Start unarmed in Tutorial so picking up M1911 (Bay 8) & Auto Shotgun (Bay 9) teaches weapons cleanly!
            sceneWeapons = player.GetComponentInChildren<WeaponController>();
            if (sceneWeapons != null)
            {
                SerializedObject soWc = new SerializedObject(sceneWeapons);
                SerializedProperty loadoutProp = soWc.FindProperty("loadout");
                if (loadoutProp != null) loadoutProp.arraySize = 0;
                soWc.ApplyModifiedPropertiesWithoutUndo();
            }

            Camera cam = player.GetComponentInChildren<Camera>();
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.74f, 0.88f, 1.0f, 1f);
            }
        }

        GameObject cpMgr = new GameObject("CheckpointManager");
        cpMgr.transform.SetParent(root, false);
        cpMgr.AddComponent<CheckpointManager>();
    }

    private static void BuildTutorialUI(Transform flowRoot)
    {
        GameObject uiGo = new GameObject("Tutorial_UI");
        uiGo.transform.SetParent(flowRoot, false);
        sceneTutorialUiDoc = uiGo.AddComponent<UIDocument>();
        sceneTutorialUiDoc.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        sceneTutorialUiDoc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(TutorialUxmlPath);
        sceneTutorialUiDoc.sortingOrder = 10;

        sceneStepController = uiGo.AddComponent<TutorialStepController>();
        SerializedObject soCtrl = new SerializedObject(sceneStepController);
        soCtrl.FindProperty("inputActions").objectReferenceValue = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        soCtrl.FindProperty("weaponController").objectReferenceValue = sceneWeapons;
        soCtrl.ApplyModifiedPropertiesWithoutUndo();
    }

    // =========================================================================
    // BAYS 1–3: Walk -> Jump -> Double Jump (Z = -6..48, Y = 0 -> 2.2m)
    // =========================================================================

    private static void BuildBay1To3_WalkJumpDoubleJump(Transform parent, Transform gameplay)
    {
        float zStart = -6f, zEnd = 48f, width = 14f, floorY = 0f, pitY = -5.0f, ceilY = 7.4f;
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;

        // Outer Bright Hall Shell
        CreateBox(parent, "B13_PitFloor", new Vector3(0f, pitY - 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matPitFloor, 0, true);
        CreateBox(parent, "B13_Ceiling", new Vector3(0f, ceilY + 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matCeiling, 0, true);
        CreateBox(parent, "B13_BackWall", new Vector3(0f, (ceilY + pitY) * 0.5f, zStart - 0.35f), new Vector3(width + 1.2f, ceilY - pitY, 0.7f), matPlaster, 0, true);
        BuildWindowedSideWall(parent, "B13_LeftWindows", zStart, zEnd, -width * 0.5f, pitY, ceilY, 5, isLeft: true, sillOffset: 6.2f);
        BuildWindowedSideWall(parent, "B13_RightWindows", zStart, zEnd, width * 0.5f, pitY, ceilY, 5, isLeft: false, sillOffset: 6.2f);

        // Bay 1: Walk Deck (Z = -6..19, Y = 0)
        CreateBox(parent, "Bay1_WalkDeck", new Vector3(0f, floorY - 0.25f, 6.5f), new Vector3(width + 0.4f, 0.5f, 25.0f), matFloor, GroundLayer, true);
        CreateBox(parent, "Bay1_LaneGuide", new Vector3(0f, floorY + 0.015f, 6.5f), new Vector3(0.32f, 0.03f, 22.0f), matFloorLane, 0, false);
        PlacePortalVisual(StartPortalPath, parent, "StartPortal", new Vector3(0f, floorY, -4.4f));
        CreateCheckpoint(gameplay, "CP_1_Start", new Vector3(0f, floorY, -1.0f));
        CreateStepTrigger(gameplay, "Trigger_Step0_Walk", new Vector3(0f, floorY + 2.0f, 11.5f), new Vector3(width, 4.5f, 2.5f), 0);

        // Bay 2: Jump Gap (Z = 19..22, 3.0m) -> Landing Deck (Z = 22..35, Y = 0)
        CreateBox(parent, "Bay2_JumpEdge", new Vector3(0f, floorY + 0.02f, 18.85f), new Vector3(8.0f, 0.05f, 0.25f), matWallRunStripe, 0, false);
        CreateBox(parent, "Bay2_LandDeck", new Vector3(0f, floorY - 0.25f, 28.5f), new Vector3(width + 0.4f, 0.5f, 13.0f), matFloor, GroundLayer, true);
        CreateStepTrigger(gameplay, "Trigger_Step1_Jump", new Vector3(0f, floorY + 2.0f, 26.5f), new Vector3(width, 4.5f, 2.5f), 1);

        // Bay 3: Double Jump Gap (Z = 35..38.2, 3.2m + 2.2m rise!) -> Elevated Deck (Z = 38.2..48, Y = 2.2m)
        CreateBox(parent, "Bay3_LaunchEdge", new Vector3(0f, floorY + 0.02f, 34.85f), new Vector3(8.0f, 0.05f, 0.25f), matWallRunStripe, 0, false);
        CreateBox(parent, "Bay3_HighDeck", new Vector3(0f, 2.2f - 0.25f, 43.1f), new Vector3(width + 0.4f, 0.5f, 9.8f), matFloor, GroundLayer, true);
        CreateBox(parent, "Bay3_HighFrontWall", new Vector3(0f, (2.2f + pitY) * 0.5f, 38.3f), new Vector3(width + 0.4f, 2.2f - pitY, 0.4f), matOakPanel, 0, true);
        CreateStepTrigger(gameplay, "Trigger_Step2_DoubleJump", new Vector3(0f, 2.2f + 2.0f, 42.5f), new Vector3(width, 4.5f, 2.5f), 2);
        CreateCheckpoint(gameplay, "CP_2_HighDeck", new Vector3(0f, 2.2f, 45.0f));

        // Partition into Bays 4-6 at Z = 48
        BuildElevatedPartitionWall(parent, "B13_B46_Partition", zEnd, width, pitY, ceilY, 2.2f, 7.6f, 4.2f, 0.65f);

        // Safety Pit KillZone
        CreateTutorialKillZone(gameplay, "KZ_Bays1To3", new Vector3(0f, -3.2f, 27.0f), new Vector3(width, 2.5f, 28f));

        // Warm office props & overhead lights
        PlaceProp(parent, CouchBlue, "B1_CouchL", new Vector3(-5.2f, floorY, 4.0f), 90f, true);
        PlaceProp(parent, Desk1W, "B1_DeskR", new Vector3(5.0f, floorY, 6.0f), 270f, true);
        PlaceProp(parent, MonitorFbx, "B1_MonR", new Vector3(5.0f, floorY + 0.78f, 6.0f), 270f, false);
        for (float lz = 0f; lz <= 44f; lz += 11f)
        {
            CreateBox(parent, $"B13_LightBar_{lz:0}", new Vector3(0f, ceilY - 0.06f, lz), new Vector3(4.0f, 0.12f, 0.5f), matCeilingLight, 0, false);
            AddPointLight(parent, $"B13_Light_{lz:0}", new Vector3(0f, ceilY - 0.8f, lz), new Color(1f, 0.98f, 0.94f), 14f, 22f);
        }
    }

    // =========================================================================
    // BAYS 4–6: Sprint+Jump -> Sprint+Jump+Dash -> Slide (Z = 48..114, Y = 2.2m)
    // =========================================================================

    private static void BuildBay4To6_SprintDashSlide(Transform parent, Transform gameplay)
    {
        float zStart = 48f, zEnd = 114f, width = 14f, floorY = 2.2f, pitY = -5.0f, ceilY = 9.0f;
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;

        CreateBox(parent, "B46_PitFloor", new Vector3(0f, pitY - 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matPitFloor, 0, true);
        CreateBox(parent, "B46_Ceiling", new Vector3(0f, ceilY + 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matCeiling, 0, true);
        BuildWindowedSideWall(parent, "B46_LeftWindows", zStart, zEnd, -width * 0.5f, pitY, ceilY, 6, isLeft: true, sillOffset: 8.4f);
        BuildWindowedSideWall(parent, "B46_RightWindows", zStart, zEnd, width * 0.5f, pitY, ceilY, 6, isLeft: false, sillOffset: 8.4f);

        // Bay 4: Sprint + Jump Runway (Z = 48..55.5) -> 7.2m gap (Z = 55.5..62.7) -> Land Deck (Z = 62.7..75.5)
        CreateBox(parent, "Bay4_Runway", new Vector3(0f, floorY - 0.25f, 51.75f), new Vector3(width + 0.4f, 0.5f, 7.5f), matFloor, GroundLayer, true);
        CreateBox(parent, "Bay4_Edge", new Vector3(0f, floorY + 0.02f, 55.35f), new Vector3(8.5f, 0.05f, 0.25f), matWallRunStripe, 0, false);
        CreateBox(parent, "Bay4_LandDeck", new Vector3(0f, floorY - 0.25f, 69.1f), new Vector3(width + 0.4f, 0.5f, 12.8f), matFloor, GroundLayer, true);
        CreateStepTrigger(gameplay, "Trigger_Step3_SprintJump", new Vector3(0f, floorY + 2.0f, 66.5f), new Vector3(width, 4.5f, 2.5f), 3);
        CreateCheckpoint(gameplay, "CP_3_DashLaunch", new Vector3(0f, floorY, 70.0f));

        // Bay 5: Sprint + Jump + Dash (12.5m gap Z = 75.5..88.0) -> Land Deck (Z = 88.0..114.0)
        CreateBox(parent, "Bay5_Edge", new Vector3(0f, floorY + 0.02f, 75.35f), new Vector3(8.5f, 0.05f, 0.25f), matWallRunStripe, 0, false);
        CreateBox(parent, "Bay56_Deck", new Vector3(0f, floorY - 0.25f, 101.0f), new Vector3(width + 0.4f, 0.5f, 26.0f), matFloor, GroundLayer, true);
        CreateStepTrigger(gameplay, "Trigger_Step4_Dash", new Vector3(0f, floorY + 2.0f, 92.0f), new Vector3(width, 4.5f, 2.5f), 4);
        CreateCheckpoint(gameplay, "CP_4_SlideApproach", new Vector3(0f, floorY, 95.5f));

        // Bay 6: Slide Gate (Z = 104.0, 1.42m bottom clearance)
        BuildSlideGate(parent, "Bay6_SlideGate", 104.0f, width, floorY, ceilY);
        CreateStepTrigger(gameplay, "Trigger_Step5_Slide", new Vector3(0f, floorY + 2.0f, 109.5f), new Vector3(width, 4.5f, 2.5f), 5);

        BuildElevatedPartitionWall(parent, "B46_B7_Partition", zEnd, width, pitY, ceilY, floorY, 7.6f, 4.4f, 0.65f);
        CreateTutorialKillZone(gameplay, "KZ_Bays4To5", new Vector3(0f, -3.0f, 72.0f), new Vector3(width, 2.5f, 40f));

        for (float lz = 52f; lz <= 110f; lz += 12f)
        {
            CreateBox(parent, $"B46_LightBar_{lz:0}", new Vector3(0f, ceilY - 0.06f, lz), new Vector3(4.2f, 0.12f, 0.5f), matCeilingLight, 0, false);
            AddPointLight(parent, $"B46_Light_{lz:0}", new Vector3(0f, ceilY - 0.8f, lz), new Color(1f, 0.98f, 0.94f), 16f, 24f);
        }
    }

    // =========================================================================
    // BAY 7: Wall-Run Chamber (Z = 114..142, Y = 2.2m)
    // =========================================================================

    private static void BuildBay7_WallRunChamber(Transform parent, Transform gameplay)
    {
        float zStart = 114f, zEnd = 142f, width = 16f, floorY = 2.2f, pitY = -5.0f, ceilY = 9.4f;
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;

        CreateBox(parent, "B7_PitFloor", new Vector3(0f, pitY - 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matPitFloor, 0, true);
        CreateBox(parent, "B7_CeilingL", new Vector3(-5.2f, ceilY + 0.25f, midZ), new Vector3(6.4f, 0.5f, length + 0.5f), matCeiling, 0, true);
        CreateBox(parent, "B7_CeilingR", new Vector3(5.2f, ceilY + 0.25f, midZ), new Vector3(6.4f, 0.5f, length + 0.5f), matCeiling, 0, true);
        GameObject sky7 = CreateBox(parent, "B7_Skylight", new Vector3(0f, ceilY + 1.0f, midZ), new Vector3(4.8f, 0.1f, length), matDaySky, 0, false);
        sky7.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        BuildWindowedSideWall(parent, "B7_LeftWindows", zStart, zEnd, -width * 0.5f, pitY, ceilY, 3, isLeft: true, sillOffset: 8.4f);
        BuildWindowedSideWall(parent, "B7_RightWindows", zStart, zEnd, width * 0.5f, pitY, ceilY, 3, isLeft: false, sillOffset: 8.4f);

        // Launch Deck (Z = 114..120) -> 14.5m Wall-Run Gap -> Land Deck (Z = 134.5..142)
        CreateBox(parent, "B7_LaunchDeck", new Vector3(0f, floorY - 0.25f, 117.0f), new Vector3(width + 0.4f, 0.5f, 6.0f), matFloor, GroundLayer, true);
        CreateCheckpoint(gameplay, "CP_5_WallRun", new Vector3(0f, floorY, 116.5f));
        CreateBox(parent, "B7_LaunchEdge", new Vector3(0f, floorY + 0.02f, 119.85f), new Vector3(8.5f, 0.05f, 0.25f), matWallRunStripe, 0, false);

        // Sleek Runnable Wall Panel on Left (Layer 6: Wall!)
        BuildWallRunPanel(parent, "B7_WallRun_Left", -3.4f, isLeftWall: true, outerAnchorX: -width * 0.5f, zStart: 119.5f, zEnd: 135.0f, yBottom: floorY, yTop: floorY + 4.6f);

        CreateBox(parent, "B7_LandDeck", new Vector3(0f, floorY - 0.25f, 138.25f), new Vector3(width + 0.4f, 0.5f, 7.5f), matFloor, GroundLayer, true);
        CreateStepTrigger(gameplay, "Trigger_Step6_WallRun", new Vector3(0f, floorY + 2.0f, 138.0f), new Vector3(width, 4.5f, 2.5f), 6);

        BuildElevatedPartitionWall(parent, "B7_B8_Partition", zEnd, width, pitY, ceilY, floorY, 7.6f, 4.4f, 0.65f);
        CreateTutorialKillZone(gameplay, "KZ_Bay7_WallRun", new Vector3(0f, -3.0f, 127.0f), new Vector3(width, 2.5f, 20f));

        AddPointLight(parent, "B7_Light1", new Vector3(0f, ceilY - 1.0f, 121f), new Color(1f, 0.98f, 0.94f), 18f, 26f);
        AddPointLight(parent, "B7_Light2", new Vector3(0f, ceilY - 1.0f, 135f), new Color(1f, 0.98f, 0.94f), 18f, 26f);
    }

    // =========================================================================
    // BAY 8: Pistol Firing Range (Z = 142..164, Y = 2.2m)
    // =========================================================================

    private static Health[] BuildBay8_PistolRange(Transform parent, Transform gameplay, out Transform barrier, out Collider barrierCol)
    {
        float zStart = 142f, zEnd = 164f, width = 16f, floorY = 2.2f, ceilY = 8.4f;
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;

        CreateBox(parent, "B8_Floor", new Vector3(0f, floorY - 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matFloor, GroundLayer, true);
        CreateBox(parent, "B8_Ceiling", new Vector3(0f, ceilY + 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matCeiling, 0, true);
        BuildWindowedSideWall(parent, "B8_LeftWindows", zStart, zEnd, -width * 0.5f, floorY, ceilY, 2, isLeft: true, sillOffset: 1.4f);
        BuildWindowedSideWall(parent, "B8_RightWindows", zStart, zEnd, width * 0.5f, floorY, ceilY, 2, isLeft: false, sillOffset: 1.4f);

        CreateCheckpoint(gameplay, "CP_6_PistolRange", new Vector3(0f, floorY, 144.0f));

        // Spotlighted M1911 Pistol Pickup Pedestal
        CreateBox(parent, "B8_PistolPedestal", new Vector3(0f, floorY + 0.42f, 146.5f), new Vector3(2.0f, 0.84f, 1.2f), matSteelDark, 0, true);
        CreateBox(parent, "B8_PistolTrim", new Vector3(0f, floorY + 0.86f, 146.5f), new Vector3(2.06f, 0.05f, 1.26f), matWallRunStripe, 0, false);
        PlacePickup(PistolPickupPath, parent, "Tutorial_PistolPickup", new Vector3(0f, floorY + 1.15f, 146.5f));
        AddPointLight(parent, "B8_PistolSpot", new Vector3(0f, floorY + 2.4f, 146.5f), new Color(0.45f, 0.90f, 1.0f), 10f, 8f);

        // Low shooting range counter + 3 easy CrystalTurret targets
        CreateBox(parent, "B8_RangeCounter", new Vector3(0f, floorY + 0.48f, 150.5f), new Vector3(11.0f, 0.96f, 0.7f), matOakPanel, 0, true);

        Health[] targets =
        {
            SpawnTutorialTarget(parent, "B8_Target_L", new Vector3(-4.2f, floorY + 0.05f, 158.0f), 180f),
            SpawnTutorialTarget(parent, "B8_Target_C", new Vector3(0.0f, floorY + 0.05f, 159.5f), 180f),
            SpawnTutorialTarget(parent, "B8_Target_R", new Vector3(4.2f, floorY + 0.05f, 158.0f), 180f)
        };

        // Partition wall + dropping crimson security barrier blocking Bay 9 until all 3 targets are cleared
        BuildPartitionWallWithOpening(parent, "B8_B9_Partition", zEnd, width, ceilY - floorY, 6.8f, 4.2f, 0.65f, floorY);
        GameObject barGo = CreateBox(parent, "B8_SecurityBarrier", new Vector3(0f, floorY + 2.1f, zEnd), new Vector3(6.6f, 4.2f, 0.25f), matBarrier, 0, true);
        barrier = barGo.transform;
        barrierCol = barGo.GetComponent<Collider>();

        AddPointLight(parent, "B8_Light1", new Vector3(0f, ceilY - 0.8f, 148f), new Color(1f, 0.98f, 0.94f), 16f, 22f);
        AddPointLight(parent, "B8_Light2", new Vector3(0f, ceilY - 0.8f, 159f), new Color(1f, 0.98f, 0.94f), 16f, 22f);
        return targets;
    }

    // =========================================================================
    // BAY 9: Shotgun Blast Jump (Z = 164..180, Y = 2.2m -> 5.25m)
    // =========================================================================

    private static void BuildBay9_ShotgunBlastJump(Transform parent, Transform gameplay)
    {
        float zStart = 164f, zEnd = 180f, width = 16f, lowY = 2.2f, highY = 5.25f, ceilY = 11.4f;
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;

        CreateBox(parent, "B9_LowFloor", new Vector3(0f, lowY - 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matFloor, GroundLayer, true);
        CreateBox(parent, "B9_Ceiling", new Vector3(0f, ceilY + 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matCeiling, 0, true);
        BuildWindowedSideWall(parent, "B9_LeftWindows", zStart, zEnd, -width * 0.5f, lowY, ceilY, 2, isLeft: true, sillOffset: 3.4f);
        BuildWindowedSideWall(parent, "B9_RightWindows", zStart, zEnd, width * 0.5f, lowY, ceilY, 2, isLeft: false, sillOffset: 3.4f);

        // Auto Shotgun Pickup Pedestal + Glowing Amber Blast-Jump Pad
        CreateBox(parent, "B9_ShotgunPedestal", new Vector3(0f, lowY + 0.42f, 167.2f), new Vector3(2.2f, 0.84f, 1.2f), matSteelDark, 0, true);
        CreateBox(parent, "B9_ShotgunTrim", new Vector3(0f, lowY + 0.86f, 167.2f), new Vector3(2.26f, 0.05f, 1.26f), matBlastPad, 0, false);
        PlacePickup(ShotgunPickupPath, parent, "Tutorial_ShotgunPickup", new Vector3(0f, lowY + 1.15f, 167.2f));
        AddPointLight(parent, "B9_ShotgunSpot", new Vector3(0f, lowY + 2.4f, 167.2f), new Color(1.0f, 0.68f, 0.24f), 10f, 8f);

        CreateBox(parent, "B9_BlastPad", new Vector3(0f, lowY + 0.04f, 171.5f), new Vector3(3.6f, 0.08f, 3.0f), matBlastPad, GroundLayer, true);
        AddPointLight(parent, "B9_BlastGlow", new Vector3(0f, lowY + 1.0f, 171.5f), new Color(1.0f, 0.56f, 0.14f), 10f, 8f);

        // Elevated Upper Deck (Z = 173.5..180, Y = 5.25m, +3.05m rise!)
        CreateBox(parent, "B9_UpperDeck", new Vector3(0f, highY - 0.25f, 176.75f), new Vector3(width + 0.4f, 0.5f, 6.5f), matFloor, GroundLayer, true);
        CreateBox(parent, "B9_UpperFrontWall", new Vector3(0f, (highY + lowY) * 0.5f, 173.65f), new Vector3(width + 0.4f, highY - lowY, 0.4f), matOakPanel, 0, true);
        CreateBox(parent, "B9_UpperEdge", new Vector3(0f, highY + 0.02f, 173.65f), new Vector3(9.0f, 0.06f, 0.25f), matBlastPad, 0, false);

        CreateStepTrigger(gameplay, "Trigger_Step8_BlastJump", new Vector3(0f, highY + 2.0f, 176.5f), new Vector3(width, 4.5f, 2.5f), 8);
        CreateCheckpoint(gameplay, "CP_7_MiniFinale", new Vector3(0f, highY, 178.0f));

        BuildElevatedPartitionWall(parent, "B9_B10_Partition", zEnd, width, lowY, ceilY, highY, 7.6f, 4.4f, 0.65f);
        AddPointLight(parent, "B9_Light", new Vector3(0f, ceilY - 1.0f, midZ), new Color(1f, 0.98f, 0.94f), 18f, 24f);
    }

    // =========================================================================
    // BAY 10: Mini-Level Finale & Level 1 Exit Portal (Z = 180..216, Y = 5.25m)
    // =========================================================================

    private static Health[] BuildBay10_MiniLevelFinale(Transform parent, Transform gameplay, out Transform barrier, out Collider barrierCol)
    {
        float zStart = 180f, zEnd = 216f, width = 18f, floorY = 5.25f, ceilY = 12.2f;
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;

        CreateBox(parent, "B10_Floor", new Vector3(0f, floorY - 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matFloor, GroundLayer, true);
        CreateBox(parent, "B10_LaneGuide", new Vector3(0f, floorY + 0.015f, midZ), new Vector3(0.36f, 0.03f, length - 4f), matFloorLane, 0, false);
        CreateBox(parent, "B10_Ceiling", new Vector3(0f, ceilY + 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matCeiling, 0, true);
        CreateBox(parent, "B10_BackWall", new Vector3(0f, floorY + (ceilY - floorY) * 0.5f, zEnd + 0.35f), new Vector3(width + 1.2f, ceilY - floorY, 0.7f), matPlaster, 0, true);
        BuildWindowedSideWall(parent, "B10_LeftWindows", zStart, zEnd, -width * 0.5f, floorY, ceilY, 3, isLeft: true, sillOffset: 1.4f);
        BuildWindowedSideWall(parent, "B10_RightWindows", zStart, zEnd, width * 0.5f, floorY, ceilY, 3, isLeft: false, sillOffset: 1.4f);

        // Quick Slide Gate -> 3 Easy Graduation Targets -> Security Barrier -> Level 1 Exit Portal!
        BuildSlideGate(parent, "B10_FinaleSlide", 187.0f, width, floorY, ceilY);
        PlaceProp(parent, DividerBlueLow, "B10_CoverL", new Vector3(-3.6f, floorY, 193.5f), 0f, true);
        PlaceProp(parent, DividerBlueLow, "B10_CoverR", new Vector3(3.6f, floorY, 193.5f), 0f, true);

        Health[] targets =
        {
            SpawnTutorialTarget(parent, "B10_Target_1", new Vector3(-4.8f, floorY + 0.05f, 199.5f), 170f),
            SpawnTutorialTarget(parent, "B10_Target_2", new Vector3(0.0f, floorY + 0.05f, 202.5f), 180f),
            SpawnTutorialTarget(parent, "B10_Target_3", new Vector3(4.8f, floorY + 0.05f, 199.5f), 190f)
        };

        // Security Barrier right in front of the Exit Portal (drops when all 3 targets are cleared!)
        GameObject barGo = CreateBox(parent, "B10_PortalBarrier", new Vector3(0f, floorY + 2.2f, 206.5f), new Vector3(7.5f, 4.4f, 0.25f), matBarrier, 0, true);
        barrier = barGo.transform;
        barrierCol = barGo.GetComponent<Collider>();

        // Exit Portal -> Level1 via Loading (rotated 90° Y so ring faces -Z!)
        GameObject exitGo = new GameObject("Tutorial_ExitPortal_Level1");
        exitGo.transform.SetParent(parent, false);
        exitGo.transform.position = new Vector3(0f, floorY, 211.5f);
        PlacePortalVisual(ExitPortalPath, exitGo.transform, "ExitPortal_Visual", Vector3.zero, local: true);

        BoxCollider pCol = exitGo.AddComponent<BoxCollider>();
        pCol.isTrigger = true;
        pCol.center = new Vector3(0f, 2.0f, 0f);
        pCol.size = new Vector3(3.8f, 4.2f, 2.4f);

        PortalTrigger pt = exitGo.AddComponent<PortalTrigger>();
        SerializedObject soPt = new SerializedObject(pt);
        soPt.FindProperty("targetScene").stringValue = "Level1";
        soPt.FindProperty("loadingSceneName").stringValue = "Loading";
        soPt.FindProperty("playerTag").stringValue = "Player";
        soPt.ApplyModifiedPropertiesWithoutUndo();
        AddPointLight(exitGo.transform, "ExitGlow", new Vector3(0f, 2.6f, -1.2f), new Color(0.35f, 0.85f, 1.0f), 18f, 14f);

        AddPointLight(parent, "B10_Light1", new Vector3(0f, ceilY - 0.8f, 192f), new Color(1f, 0.98f, 0.94f), 18f, 24f);
        AddPointLight(parent, "B10_Light2", new Vector3(0f, ceilY - 0.8f, 206f), new Color(1f, 0.98f, 0.94f), 18f, 24f);
        return targets;
    }

    // =========================================================================
    // Helpers (Targets, Gates, Architecture, Props, Checkpoints)
    // =========================================================================

    private static Health SpawnTutorialTarget(Transform parent, string name, Vector3 pos, float yaw)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurretEnemyPath);
        if (prefab == null) return null;
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.name = name;
        inst.transform.SetParent(parent, false);
        inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

        // Gentle tutorial tuning (low HP, relaxed fire rate so beginners learn aiming smoothly)
        Health h = inst.GetComponent<Health>();
        if (h != null)
        {
            SerializedObject soH = new SerializedObject(h);
            SerializedProperty maxProp = soH.FindProperty("maxHealth");
            if (maxProp != null) maxProp.floatValue = 40f;
            soH.ApplyModifiedPropertiesWithoutUndo();
        }
        CrystalTurret ct = inst.GetComponent<CrystalTurret>();
        if (ct != null)
        {
            SerializedObject soCt = new SerializedObject(ct);
            SerializedProperty cdProp = soCt.FindProperty("attackCooldown");
            if (cdProp != null) cdProp.floatValue = 2.4f;
            soCt.ApplyModifiedPropertiesWithoutUndo();
        }
        return h;
    }

    private static void CreateTargetGate(
        Transform parent, string name, Health[] targets, Transform barrier, Collider barrierCol,
        int stepIndex, bool completeOnClear)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        TutorialTargetGate gate = go.AddComponent<TutorialTargetGate>();
        SerializedObject so = new SerializedObject(gate);
        SerializedProperty arr = so.FindProperty("targets");
        arr.arraySize = targets.Length;
        for (int i = 0; i < targets.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = targets[i];
        so.FindProperty("barrierTransform").objectReferenceValue = barrier;
        so.FindProperty("barrierCollider").objectReferenceValue = barrierCol;
        so.FindProperty("stepController").objectReferenceValue = sceneStepController;
        so.FindProperty("stepIndex").intValue = stepIndex;
        so.FindProperty("completeStepWhenCleared").boolValue = completeOnClear;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateStepTrigger(Transform parent, string name, Vector3 pos, Vector3 size, int stepIndex)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        BoxCollider col = go.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = size;
        TutorialStepTrigger tr = go.AddComponent<TutorialStepTrigger>();
        SerializedObject so = new SerializedObject(tr);
        so.FindProperty("stepIndex").intValue = stepIndex;
        so.ApplyModifiedPropertiesWithoutUndo();
        pendingTriggers.Add(tr);
    }

    private static void CreateCheckpoint(Transform parent, string name, Vector3 pos)
    {
        GameObject cp = new GameObject(name);
        cp.transform.SetParent(parent, false);
        cp.transform.position = pos;
        BoxCollider col = cp.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.center = new Vector3(0f, 2.0f, 0f);
        col.size = new Vector3(14f, 4.5f, 2.5f);
        cp.AddComponent<CheckpointTrigger>();
    }

    private static void CreateTutorialKillZone(Transform parent, string name, Vector3 pos, Vector3 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        BoxCollider col = go.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = size;
        TutorialKillZone kz = go.AddComponent<TutorialKillZone>();
        SerializedObject so = new SerializedObject(kz);
        so.FindProperty("tutorialUiDoc").objectReferenceValue = sceneTutorialUiDoc;
        so.FindProperty("playerHealth").objectReferenceValue = scenePlayerHealth;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildSlideGate(Transform parent, string name, float zPos, float width, float floorY, float ceilY)
    {
        Transform gate = new GameObject(name).transform;
        gate.SetParent(parent, false);
        float bottomY = floorY + 1.42f;
        float topH = Mathf.Max(1.0f, ceilY - bottomY);
        CreateBox(gate, "UpperBlocker", new Vector3(0f, bottomY + topH * 0.5f, zPos), new Vector3(width, topH, 1.4f), matPlaster, 0, true);
        CreateBox(gate, "HazardLip", new Vector3(0f, bottomY + 0.10f, zPos), new Vector3(width, 0.20f, 1.48f), matSlideBeam, 0, false);
    }

    private static void BuildWallRunPanel(
        Transform parent, string name, float innerFaceX, bool isLeftWall, float outerAnchorX,
        float zStart, float zEnd, float yBottom, float yTop)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);

        float thickness = 0.55f;
        float length = zEnd - zStart;
        float height = yTop - yBottom;
        float midZ = (zStart + zEnd) * 0.5f;
        float midY = (yBottom + yTop) * 0.5f;
        float centerX = isLeftWall ? (innerFaceX - thickness * 0.5f) : (innerFaceX + thickness * 0.5f);

        CreateBox(group, "RunnableSurface", new Vector3(centerX, midY, midZ), new Vector3(thickness, height, length), matWallRunPanel, WallLayer, true);

        float strutW = Mathf.Abs(outerAnchorX - centerX);
        if (strutW > 0.25f)
        {
            float strutX = (outerAnchorX + centerX) * 0.5f;
            float armOffsetZ = length * 0.34f;
            CreateBox(group, "SupportArm_FT", new Vector3(strutX, yTop - 0.5f, midZ - armOffsetZ), new Vector3(strutW, 0.32f, 0.38f), matSteelDark, 0, false);
            CreateBox(group, "SupportArm_FB", new Vector3(strutX, yBottom + 0.5f, midZ - armOffsetZ), new Vector3(strutW, 0.32f, 0.38f), matSteelDark, 0, false);
            CreateBox(group, "SupportArm_BT", new Vector3(strutX, yTop - 0.5f, midZ + armOffsetZ), new Vector3(strutW, 0.32f, 0.38f), matSteelDark, 0, false);
            CreateBox(group, "SupportArm_BB", new Vector3(strutX, yBottom + 0.5f, midZ + armOffsetZ), new Vector3(strutW, 0.32f, 0.38f), matSteelDark, 0, false);
        }

        float stripeX = isLeftWall ? (innerFaceX + 0.02f) : (innerFaceX - 0.02f);
        CreateBox(group, "SpeedStripe_Up", new Vector3(stripeX, yBottom + height * 0.62f, midZ), new Vector3(0.04f, 0.14f, length - 0.5f), matWallRunStripe, 0, false);
        CreateBox(group, "SpeedStripe_Lo", new Vector3(stripeX, yBottom + height * 0.34f, midZ), new Vector3(0.04f, 0.14f, length - 0.5f), matWallRunStripe, 0, false);
    }

    private static void BuildWindowedSideWall(
        Transform parent, string name, float zStart, float zEnd, float wallX,
        float floorY, float ceilY, int windowCount, bool isLeft, float sillOffset)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);

        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;
        float wallThick = 0.55f;
        float sillY = floorY + sillOffset;
        float headY = ceilY - 0.65f;
        float winH = Mathf.Max(1.8f, headY - sillY);
        float sign = isLeft ? -1f : 1f;
        float wallCenterX = wallX + sign * wallThick * 0.5f;

        CreateBox(group, "LowerWall", new Vector3(wallCenterX, floorY + (sillY - floorY) * 0.5f, midZ), new Vector3(wallThick, sillY - floorY, length), matOakPanel, 0, true);
        CreateBox(group, "Sill", new Vector3(wallX - sign * 0.08f, sillY, midZ), new Vector3(0.28f, 0.10f, length), matWindowFrame, 0, true);
        CreateBox(group, "Header", new Vector3(wallCenterX, headY + (ceilY - headY) * 0.5f, midZ), new Vector3(wallThick, ceilY - headY, length), matPlaster, 0, true);
        CreateBox(group, "GlassCollider", new Vector3(wallCenterX, sillY + winH * 0.5f, midZ), new Vector3(0.15f, winH, length), null, 0, true, renderMesh: false);

        GameObject sky = CreateBox(group, "SkyBackdrop", new Vector3(wallX + sign * 2.0f, sillY + winH * 0.5f, midZ), new Vector3(0.1f, winH + 2.0f, length), matDaySky, 0, false);
        sky.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        float bayLen = length / Mathf.Max(1, windowCount);
        float pillarZ = Mathf.Clamp(bayLen * 0.22f, 1.2f, 2.4f);
        for (int i = 0; i <= windowCount; i++)
        {
            float pSize = (i == 0 || i == windowCount) ? pillarZ * 0.6f : pillarZ;
            float pCenter = (i == 0) ? (zStart + pSize * 0.5f) : (i == windowCount) ? (zEnd - pSize * 0.5f) : (zStart + i * bayLen);
            CreateBox(group, $"Pillar_{i}", new Vector3(wallCenterX, sillY + winH * 0.5f, pCenter), new Vector3(wallThick, winH, pSize), matPlaster, 0, true);
        }

        for (int i = 0; i < windowCount; i++)
        {
            float wz = zStart + (i + 0.5f) * bayLen;
            float winW = bayLen - pillarZ;
            float frameX = wallX + sign * 0.10f;
            CreateBox(group, $"Mullion_V1_{i}", new Vector3(frameX, sillY + winH * 0.5f, wz - winW * 0.2f), new Vector3(0.10f, winH, 0.09f), matWindowFrame, 0, false);
            CreateBox(group, $"Mullion_V2_{i}", new Vector3(frameX, sillY + winH * 0.5f, wz + winW * 0.2f), new Vector3(0.10f, winH, 0.09f), matWindowFrame, 0, false);
            CreateBox(group, $"Mullion_H_{i}", new Vector3(frameX, sillY + winH * 0.52f, wz), new Vector3(0.09f, 0.08f, winW), matWindowFrame, 0, false);
        }
    }

    private static void BuildPartitionWallWithOpening(
        Transform parent, string name, float zPos, float totalWidth, float height,
        float openW, float openH, float wallThick, float floorY)
    {
        float sideW = Mathf.Max(0.4f, (totalWidth - openW) * 0.5f);
        float sideOffsetX = openW * 0.5f + sideW * 0.5f;

        CreateBox(parent, $"{name}_SideL", new Vector3(-sideOffsetX, floorY + height * 0.5f, zPos), new Vector3(sideW, height, wallThick), matPlaster, 0, true);
        CreateBox(parent, $"{name}_SideR", new Vector3(sideOffsetX, floorY + height * 0.5f, zPos), new Vector3(sideW, height, wallThick), matPlaster, 0, true);

        float headerH = Mathf.Max(0.2f, height - openH);
        CreateBox(parent, $"{name}_Header", new Vector3(0f, floorY + openH + headerH * 0.5f, zPos), new Vector3(openW + 0.4f, headerH, wallThick), matPlaster, 0, true);

        CreateBox(parent, $"{name}_FrameL", new Vector3(-openW * 0.5f, floorY + openH * 0.5f, zPos), new Vector3(0.22f, openH, wallThick + 0.12f), matSteelDark, 0, false);
        CreateBox(parent, $"{name}_FrameR", new Vector3(openW * 0.5f, floorY + openH * 0.5f, zPos), new Vector3(0.22f, openH, wallThick + 0.12f), matSteelDark, 0, false);
        CreateBox(parent, $"{name}_FrameTop", new Vector3(0f, floorY + openH, zPos), new Vector3(openW + 0.44f, 0.22f, wallThick + 0.12f), matWallRunStripe, 0, false);
    }

    private static void BuildElevatedPartitionWall(
        Transform parent, string name, float zPos, float totalWidth, float baseY, float ceilY,
        float openBottomY, float openW, float openH, float wallThick)
    {
        float lowerH = openBottomY - baseY;
        CreateBox(parent, $"{name}_LowerSolid", new Vector3(0f, baseY + lowerH * 0.5f, zPos), new Vector3(totalWidth + 1.2f, lowerH, wallThick), matOakPanel, 0, true);
        BuildPartitionWallWithOpening(parent, name, zPos, totalWidth, ceilY - openBottomY, openW, openH, wallThick, openBottomY);
    }

    private static void PlacePortalVisual(string prefabPath, Transform parent, string name, Vector3 pos, bool local = false)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return;
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.name = name;
        inst.transform.SetParent(parent, false);
        if (local)
        {
            inst.transform.localPosition = pos;
            inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        }
        else
        {
            inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 90f, 0f));
        }
    }

    private static void PlacePickup(string prefabPath, Transform parent, string name, Vector3 pos)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return;
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.name = name;
        inst.transform.SetParent(parent, false);
        inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 90f, 0f));
    }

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
