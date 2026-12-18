using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the redesigned closed-space Final Level — Level 4 ("THE PENTHOUSE CITADEL"):
/// - Fully enclosed Crimson Sunset Storm Penthouse (obsidian marble, brushed gold trim, fiery sunset storm sky, zero signs)
/// - Full 3-weapon arsenal equipped from spawn (M1911 + Auto Shotgun + AK-47)
/// - Zone 1: Crimson Penthouse Lobby (Z = -6..34, Y = 0)
/// - Zone 2: The Gauntlet Gallery — Slide Gate + 3-Wall Pinball Reactor Chasm + Blast-Jump Pillar (Z = 34..92, Y = 0)
/// - Zone 3: Golden Sky-Vault Ascension — 2-Tier Atrium Climb with Blast-Jump Pads, Wall-Runs, and Grand Stairs (Z = 92..148, Y = 0 -> 4.2 -> 8.4)
/// - Zone 4: THE MAINFRAME CATHEDRAL — 20.6m-tall Glass-Skylit Penthouse Arena (Z = 148..230, Y = 8.4)
///           with Wall-Run Flanks, Blast-Jump Side Balconies, the 15m Office Furniture Mech Boss (OfficeGiantBoss)
///           with Phase 2+ Shockwave Fist Slams, and the Grand Victory Extraction Portal.
/// Run via: Tools -> Level 4 -> Build Complete Level 4 (or Tools -> Build Level 4)
/// </summary>
public static partial class Level4Builder
{
    public const string ScenePath = "Assets/Scenes/Level4.unity";
    private const string Level3Path = "Assets/Scenes/Level3.unity";
    private const string MaterialFolder = "Assets/Materials/Level4";

    private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    private const string GameUIPrefabPath = "Assets/Prefabs/GameUI.prefab";
    private const string PistolDefPath = "Assets/Baloglan/Weapons/Pistol.asset";
    private const string ShotgunDefPath = "Assets/Baloglan/Weapons/TripleShotgun.asset";
    private const string AssaultDefPath = "Assets/Baloglan/Weapons/AssaultRifle.asset";

    private const string StartPortalPath = "Assets/Reversed Interactive/The Portal Collection/Prefabs/PortalOne.prefab";
    private const string ExitPortalPath = "Assets/Reversed Interactive/The Portal Collection/Prefabs/PortalTwo.prefab";
    private const string VolumeProfilePath = "Assets/Settings/DefaultVolumeProfile.asset";
    private const string TrashFbxPath = "Assets/Trash and Debris/Trash and Debris/TrashAndDebris.fbx";
    private const string OrbParticleMatPath = "Assets/Baloglan/Weapons/Materials/MuzzleFlashAdditive.mat";

    private const string RangedEnemyPath = "Assets/Baloglan/Enemy/Ranged/RangedCrystal.prefab";
    private const string TurretEnemyPath = "Assets/Baloglan/Enemy/Turret/CrystalTurret.prefab";
    private const string ExplodingDronePath = "Assets/Prefabs/ExplodingDrone.prefab";

    // Office FBX props
    private const string ConfDesk = "Assets/OFFICE/desks/conference_desk.fbx";
    private const string ConfDeskAlt = "Assets/OFFICE/desks/conference_desk_alt.fbx";
    private const string ConfDeskSq = "Assets/OFFICE/desks/conference_desk_squared.fbx";
    private const string Desk1W = "Assets/OFFICE/desks/desk1_weathered.fbx";
    private const string Desk2W = "Assets/OFFICE/desks/desk2_weathered.fbx";
    private const string FileCabLargest = "Assets/OFFICE/file_cabinets/file_cabinet_largest.fbx";
    private const string BookcaseBack = "Assets/OFFICE/book_things/book_case_with_back.fbx";
    private const string BookcaseSmall = "Assets/OFFICE/book_things/book_case_with_back_Small.fbx";
    private const string ChairBlack = "Assets/OFFICE/chairs/office_chair_black.fbx";
    private const string ChairFancy = "Assets/OFFICE/chairs/office_chair_fancy.fbx";
    private const string CouchRed = "Assets/OFFICE/couches/couch_large_red.fbx";
    private const string MonitorFbx = "Assets/OFFICE/computers/computer_monitor.fbx";
    private const string TowerFbx = "Assets/OFFICE/computers/computer_tower.fbx";
    private const string KeyboardFbx = "Assets/OFFICE/computers/computer_keyboard.fbx";
    private const string DividerRedLow = "Assets/OFFICE/dividers/divider_black_red_low.fbx";

    private const int DefaultLayer = 0;
    private const int GroundLayer = 3;
    private const int WallLayer = 6;

    // Crimson Sunset Storm Penthouse Materials
    private static Material matObsidianFloor;
    private static Material matCrimsonCarpet;
    private static Material matGoldTrim;
    private static Material matObsidianWall;
    private static Material matWarmCharcoal;
    private static Material matCeiling;
    private static Material matCeilingLight;
    private static Material matCrimsonSky;
    private static Material matWindowFrame;
    private static Material matSteelDark;
    private static Material matWallRunPanel;
    private static Material matWallRunStripe;
    private static Material matBlastPad;
    private static Material matSlideBeam;
    private static Material matTimeOrb;
    private static Material orbParticleMat;

    private static Health scenePlayerHealth;
    private static readonly Dictionary<string, Mesh> trashMeshes = new Dictionary<string, Mesh>();
    private static Material trashSharedMat;

    [MenuItem("Tools/Level 4/Build Complete Level 4")]
    [MenuItem("Tools/Build Level 4")]
    public static void BuildLevel4()
    {
        EnsureFolder("Assets/Materials");
        EnsureFolder(MaterialFolder);
        EnsureFolder("Assets/Scenes");

        GameObject dronePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExplodingDronePath);
        if (dronePrefab == null)
            dronePrefab = Level1Builder.BuildExplodingDronePrefab();

        InitMaterials();
        CacheTrashMeshes();
        scenePlayerHealth = null;

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 1. Fiery Crimson Sunset Storm lighting
        SetupLighting();

        // 2. Scene roots
        Transform gameplayRoot = new GameObject("Gameplay").transform;
        Transform z1Root = new GameObject("01_CrimsonPenthouseLobby").transform;
        Transform z2Root = new GameObject("02_GauntletPinballGallery").transform;
        Transform z3Root = new GameObject("03_GoldenSkyVaultAscension").transform;
        Transform z4Root = new GameObject("04_MainframeCathedralArena").transform;
        Transform enemiesRoot = new GameObject("Enemies").transform;

        // 3. Gameplay systems (Player with FULL 3-weapon arsenal!)
        SetupGameplay(gameplayRoot);

        // 4. Build all 4 monumental interconnected indoor zones (Z = -6..230)
        BuildZone1_CrimsonPenthouseLobby(z1Root);
        BuildZone2_GauntletPinballGallery(z2Root);
        BuildZone3_GoldenSkyVaultAscension(z3Root);
        BuildZone4_MainframeCathedral(z4Root, gameplayRoot);

        // 5. Place 16 regular enemies across Zones 1-3 (relentless finale pacing for 10s kill timer)
        PlaceRegularEnemies(enemiesRoot, dronePrefab);

        // 6. Bake Unity 6 NavMeshSurface across all walkable floors & Cathedral arena
        BakeNavMesh(z1Root.gameObject);

        // 7. Save scene & ensure Build Settings order
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        UpdateBuildSettingsOrder();
        AssetDatabase.SaveAssets();

        Debug.Log($"[Level4Builder] Built enclosed Crimson Sunset Storm Finale Level 4 at {ScenePath}");
    }

    // =========================================================================
    // Materials (Crimson Sunset Storm + Obsidian Marble + Brushed Gold)
    // =========================================================================

    private static void InitMaterials()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? lit;

        orbParticleMat = AssetDatabase.LoadAssetAtPath<Material>(OrbParticleMatPath);

        matObsidianFloor = MakeMat("L4_ObsidianFloor", lit, new Color(0.13f, 0.12f, 0.15f), 0.28f, 0.56f);
        matCrimsonCarpet = MakeMat("L4_CrimsonCarpet", lit, new Color(0.38f, 0.08f, 0.10f), 0.0f, 0.18f);
        matGoldTrim = MakeMat("L4_GoldTrim", lit, new Color(0.86f, 0.66f, 0.24f), 0.78f, 0.68f, new Color(0.95f, 0.64f, 0.16f) * 0.65f);
        matObsidianWall = MakeMat("L4_ObsidianWall", lit, new Color(0.16f, 0.14f, 0.17f), 0.26f, 0.42f);
        matWarmCharcoal = MakeMat("L4_WarmCharcoal", lit, new Color(0.28f, 0.24f, 0.25f), 0.08f, 0.22f);
        matCeiling = MakeMat("L4_Ceiling", lit, new Color(0.12f, 0.10f, 0.13f), 0.15f, 0.20f);
        matCeilingLight = MakeMat("L4_CeilingLight", unlit, new Color(1.0f, 0.88f, 0.70f), 0f, 0f, new Color(1.0f, 0.84f, 0.60f) * 2.1f);
        matCrimsonSky = MakeMat("L4_CrimsonStormSky", unlit, new Color(0.94f, 0.36f, 0.22f), 0f, 0f, new Color(1.0f, 0.40f, 0.22f) * 1.65f);
        matWindowFrame = MakeMat("L4_WindowFrame", lit, new Color(0.11f, 0.10f, 0.12f), 0.52f, 0.48f);
        matSteelDark = MakeMat("L4_SteelDark", lit, new Color(0.16f, 0.15f, 0.18f), 0.58f, 0.50f);
        matWallRunPanel = MakeMat("L4_WallRunPanel", lit, new Color(0.32f, 0.10f, 0.14f), 0.34f, 0.54f);
        matWallRunStripe = MakeMat("L4_WallRunStripe", unlit, new Color(1.0f, 0.76f, 0.20f), 0f, 0f, new Color(1.0f, 0.76f, 0.20f) * 2.8f);
        matBlastPad = MakeMat("L4_BlastPad", unlit, new Color(1.0f, 0.50f, 0.10f), 0f, 0f, new Color(1.0f, 0.50f, 0.10f) * 2.8f);
        matSlideBeam = MakeMat("L4_SlideBeam", lit, new Color(0.88f, 0.62f, 0.16f), 0.55f, 0.52f);
        matTimeOrb = MakeMat("L4_TimeOrb", unlit, new Color(1.0f, 0.84f, 0.24f), 0f, 0f, new Color(1.0f, 0.84f, 0.24f) * 2.5f);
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

    // =========================================================================
    // Lighting (Fiery Crimson-Amber Sunset Storm Key Light)
    // =========================================================================

    private static void SetupLighting()
    {
        Transform lightRoot = new GameObject("Lighting").transform;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.66f, 0.34f, 0.28f);
        RenderSettings.ambientEquatorColor = new Color(0.42f, 0.25f, 0.24f);
        RenderSettings.ambientGroundColor = new Color(0.18f, 0.12f, 0.14f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.32f, 0.15f, 0.14f);
        RenderSettings.fogStartDistance = 68f;
        RenderSettings.fogEndDistance = 210f;

        // Steep dramatic crimson-orange storm sunset light slicing across the penthouse windows
        GameObject sunGo = new GameObject("CrimsonSunset_DirectionalLight");
        sunGo.transform.SetParent(lightRoot, false);
        sunGo.transform.rotation = Quaternion.Euler(24f, 58f, 0f);
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.60f, 0.40f);
        sun.intensity = 2.25f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.72f;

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
    // Gameplay Systems (Player w/ FULL 3-Weapon Arsenal, GameUI, Checkpoints)
    // =========================================================================

    private static void SetupGameplay(Transform root)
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

            // Grand Finale: Start with ALL 3 WEAPONS (M1911 + Auto Shotgun + AK-47)!
            WeaponController wc = player.GetComponentInChildren<WeaponController>();
            WeaponDefinition pistolDef = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(PistolDefPath);
            WeaponDefinition shotgunDef = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(ShotgunDefPath);
            WeaponDefinition arDef = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssaultDefPath);
            if (wc != null && pistolDef != null)
            {
                SerializedObject soWc = new SerializedObject(wc);
                SerializedProperty loadoutProp = soWc.FindProperty("loadout");
                if (loadoutProp != null)
                {
                    var defs = new List<WeaponDefinition>();
                    if (pistolDef != null) defs.Add(pistolDef);
                    if (shotgunDef != null) defs.Add(shotgunDef);
                    if (arDef != null) defs.Add(arDef);
                    loadoutProp.arraySize = defs.Count;
                    for (int i = 0; i < defs.Count; i++)
                        loadoutProp.GetArrayElementAtIndex(i).objectReferenceValue = defs[i];
                }
                soWc.ApplyModifiedPropertiesWithoutUndo();
            }

            Camera cam = player.GetComponentInChildren<Camera>();
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.40f, 0.16f, 0.14f, 1f);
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
            tm.startTime = 95f;
            tm.maxTime = 130f;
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
    // ZONE 1: Crimson Penthouse Lobby (Z = -6..34, W = 18m, Floor Y = 0, Ceil Y = 6.5m)
    // =========================================================================

    private static void BuildZone1_CrimsonPenthouseLobby(Transform parent)
    {
        float zStart = -6f, zEnd = 34f, width = 18f, floorY = 0f, ceilY = 6.5f;
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;

        CreateBox(parent, "Z1_Floor", new Vector3(0f, floorY - 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matObsidianFloor, GroundLayer, true);
        CreateBox(parent, "Z1_CarpetRunner", new Vector3(0f, floorY + 0.01f, midZ + 1f), new Vector3(4.6f, 0.02f, length - 4f), matCrimsonCarpet, 0, false);
        CreateBox(parent, "Z1_GoldStripL", new Vector3(-2.35f, floorY + 0.018f, midZ + 1f), new Vector3(0.10f, 0.03f, length - 4f), matGoldTrim, 0, false);
        CreateBox(parent, "Z1_GoldStripR", new Vector3(2.35f, floorY + 0.018f, midZ + 1f), new Vector3(0.10f, 0.03f, length - 4f), matGoldTrim, 0, false);
        CreateBox(parent, "Z1_Ceiling", new Vector3(0f, ceilY + 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matCeiling, 0, true);
        CreateBox(parent, "Z1_BackWall", new Vector3(0f, ceilY * 0.5f, zStart - 0.35f), new Vector3(width + 1.2f, ceilY, 0.7f), matObsidianWall, 0, true);

        // Floor-to-ceiling crimson sunset storm windows on BOTH flanks
        BuildWindowedSideWall(parent, "Z1_LeftWindows", zStart, zEnd, -width * 0.5f, floorY, ceilY, 3, isLeft: true, sillOffset: 0.9f);
        BuildWindowedSideWall(parent, "Z1_RightWindows", zStart, zEnd, width * 0.5f, floorY, ceilY, 3, isLeft: false, sillOffset: 0.9f);

        // Gold-framed grand partition doorway into Zone 2 (Z = 34)
        BuildPartitionWallWithOpening(parent, "Z1_Z2_Partition", zEnd, width, ceilY, 7.2f, 4.6f, 0.7f, floorY);

        // Entry Portal at Z = -4.4 (rotated 90° Y so ring faces +Z)
        GameObject startPortal = AssetDatabase.LoadAssetAtPath<GameObject>(StartPortalPath);
        if (startPortal != null)
        {
            GameObject pInst = (GameObject)PrefabUtility.InstantiatePrefab(startPortal);
            pInst.name = "StartPortal_Visual";
            pInst.transform.SetParent(parent, false);
            pInst.transform.SetPositionAndRotation(new Vector3(0f, floorY, -4.4f), Quaternion.Euler(0f, 90f, 0f));
        }

        // Warm gold ceiling coffers & lights
        for (float lz = 0f; lz <= 30f; lz += 7.5f)
        {
            CreateBox(parent, $"Z1_CeilBeam_{lz:0}", new Vector3(0f, ceilY - 0.20f, lz), new Vector3(width, 0.40f, 0.38f), matSteelDark, 0, false);
            CreateBox(parent, $"Z1_CeilLight_{lz:0}", new Vector3(0f, ceilY - 0.05f, lz + 3.2f), new Vector3(4.2f, 0.10f, 0.85f), matCeilingLight, 0, false);
            AddPointLight(parent, $"Z1_Light_{lz:0}", new Vector3(0f, ceilY - 0.8f, lz + 3.2f), new Color(1.0f, 0.78f, 0.56f), 16f, 22f);
        }

        // Penthouse executive lobby furniture & tactical cover
        PlaceProp(parent, ConfDesk, "Z1_ReceptionDesk", new Vector3(0f, floorY, 8.0f), 0f, true);
        PlaceProp(parent, MonitorFbx, "Z1_RecMon", new Vector3(0f, floorY + 0.85f, 8.0f), 180f, false);
        PlaceProp(parent, CouchRed, "Z1_Lounge_L", new Vector3(-6.4f, floorY, 6.0f), 90f, true);
        PlaceProp(parent, CouchRed, "Z1_Lounge_R", new Vector3(6.4f, floorY, 6.0f), 270f, true);
        PlaceProp(parent, Desk1W, "Z1_Cover_L1", new Vector3(-4.8f, floorY, 17.5f), 20f, true);
        PlaceProp(parent, Desk2W, "Z1_Cover_R1", new Vector3(4.8f, floorY, 21.5f), 160f, true);
        PlaceProp(parent, DividerRedLow, "Z1_Cover_MidL", new Vector3(-2.6f, floorY, 27.0f), 0f, true);
        PlaceProp(parent, DividerRedLow, "Z1_Cover_MidR", new Vector3(2.6f, floorY, 27.0f), 0f, true);
        PlaceTrashCluster(parent, "Z1_Clutter_L", new Vector3(-7.0f, floorY, 14.0f), 401);
        PlaceTrashCluster(parent, "Z1_Clutter_R", new Vector3(7.0f, floorY, 28.0f), 402);
    }

    // =========================================================================
    // ZONE 2: The Gauntlet Gallery — Slide Gate + 3-Wall Pinball Reactor Chasm (Z = 34..92)
    // =========================================================================

    private static void BuildZone2_GauntletPinballGallery(Transform parent)
    {
        float zStart = 34f, zEnd = 92f, width = 20f, floorY = 0f, pitY = -8.0f, ceilY = 8.4f;
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;

        // Outer enclosure: pit floor, ceiling with skylight, tall crimson windowed side walls
        CreateBox(parent, "Z2_PitFloor", new Vector3(0f, pitY - 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matCeiling, 0, true);
        CreateBox(parent, "Z2_CeilingL", new Vector3(-6.8f, ceilY + 0.25f, midZ), new Vector3(7.4f, 0.5f, length + 0.5f), matCeiling, 0, true);
        CreateBox(parent, "Z2_CeilingR", new Vector3(6.8f, ceilY + 0.25f, midZ), new Vector3(7.4f, 0.5f, length + 0.5f), matCeiling, 0, true);

        GameObject sky2 = CreateBox(parent, "Z2_SkylightBackdrop", new Vector3(0f, ceilY + 1.2f, midZ), new Vector3(6.4f, 0.1f, length), matCrimsonSky, 0, false);
        sky2.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        for (float bz = zStart + 4f; bz < zEnd; bz += 8.0f)
            CreateBox(parent, $"Z2_SkyTruss_{bz:0}", new Vector3(0f, ceilY, bz), new Vector3(6.6f, 0.36f, 0.4f), matWindowFrame, 0, false);

        BuildWindowedSideWall(parent, "Z2_LeftWall", zStart, zEnd, -width * 0.5f, pitY, ceilY, 5, isLeft: true, sillOffset: 9.2f);
        BuildWindowedSideWall(parent, "Z2_RightWall", zStart, zEnd, width * 0.5f, pitY, ceilY, 5, isLeft: false, sillOffset: 9.2f);

        // Entry Deck (Z = 34..52, Y = 0) + Checkpoint 1
        CreateBox(parent, "Z2_EntryDeck", new Vector3(0f, floorY - 0.25f, 43.0f), new Vector3(width + 0.4f, 0.5f, 18.0f), matObsidianFloor, GroundLayer, true);
        CreateBox(parent, "Z2_EntryEdgeGlow", new Vector3(0f, floorY + 0.02f, 51.8f), new Vector3(11.0f, 0.05f, 0.25f), matWallRunStripe, 0, false);
        CreateCheckpoint(parent, "Checkpoint_1_Gauntlet", new Vector3(0f, floorY, 36.5f), 6f);

        // Obsidian & Gold Collapsed Vault Door Slide Gate at Z = 46.0 (1.38m bottom clearance + TimeOrb)
        BuildSlideObstacle(parent, "Z2_SlideVaultGate", 46.0f, 8.6f, floorY);
        PlaceTimeOrb(parent, "Z2_Orb_Slide", new Vector3(0f, floorY + 0.78f, 46.0f), 2.5f);

        // 3-WALL PINBALL CHASM (Right -> Left -> Right, Layer 6: Wall, X = ±3.5, 3.5m Z-overlap!)
        BuildWallRunPanel(parent, "Z2_PinballWall1_Right", 3.5f, isLeftWall: false, outerAnchorX: width * 0.5f, zStart: 51.5f, zEnd: 64.0f, yBottom: 0.0f, yTop: 5.2f);
        BuildWallRunPanel(parent, "Z2_PinballWall2_Left", -3.5f, isLeftWall: true, outerAnchorX: -width * 0.5f, zStart: 60.5f, zEnd: 73.0f, yBottom: 0.4f, yTop: 5.6f);
        BuildWallRunPanel(parent, "Z2_PinballWall3_Right", 3.5f, isLeftWall: false, outerAnchorX: width * 0.5f, zStart: 69.5f, zEnd: 82.5f, yBottom: 0.8f, yTop: 6.0f);

        // Center Blast-Jump Safety Pillar mid-chasm (X = -1.7..+1.7, clear of X = ±3.5 walls!)
        CreateBox(parent, "Z2_CenterPillarDeck", new Vector3(0f, -0.05f, 67.0f), new Vector3(3.4f, 0.36f, 3.6f), matObsidianFloor, GroundLayer, true);
        CreateBox(parent, "Z2_CenterPillarShaft", new Vector3(0f, (-0.2f + pitY) * 0.5f, 67.0f), new Vector3(1.1f, -0.2f - pitY, 1.1f), matSteelDark, 0, true);
        CreateBox(parent, "Z2_CenterBlastPad", new Vector3(0f, 0.16f, 67.0f), new Vector3(2.4f, 0.08f, 2.4f), matBlastPad, GroundLayer, true);

        // Golden Time Orbs guiding the pinball wall-runs
        PlaceTimeOrb(parent, "Z2_Orb_Pin1", new Vector3(2.1f, 2.1f, 57.5f), 2.5f);
        PlaceTimeOrb(parent, "Z2_Orb_Pin2", new Vector3(-2.1f, 2.4f, 66.5f), 2.5f);
        PlaceTimeOrb(parent, "Z2_Orb_Pin3", new Vector3(2.1f, 2.7f, 76.0f), 2.5f);

        // Landing Deck (Z = 82..92, Y = 0) + partition doorway into Zone 3
        CreateBox(parent, "Z2_LandingDeck", new Vector3(0f, floorY - 0.25f, 87.0f), new Vector3(width + 0.4f, 0.5f, 10.0f), matObsidianFloor, GroundLayer, true);
        CreateBox(parent, "Z2_LandingEdgeGlow", new Vector3(0f, floorY + 0.02f, 82.2f), new Vector3(11.0f, 0.05f, 0.25f), matWallRunStripe, 0, false);
        CreateBox(parent, "Z2_LandingColL", new Vector3(-7.0f, (floorY + pitY) * 0.5f, 83.2f), new Vector3(0.9f, floorY - pitY, 0.9f), matSteelDark, 0, true);
        CreateBox(parent, "Z2_LandingColR", new Vector3(7.0f, (floorY + pitY) * 0.5f, 83.2f), new Vector3(0.9f, floorY - pitY, 0.9f), matSteelDark, 0, true);
        BuildPartitionWallWithOpening(parent, "Z2_Z3_Partition", zEnd, width, ceilY, 7.6f, 4.8f, 0.7f, floorY);

        // Pit KillZone -> fades & respawns at Checkpoint 1 without resetting timer
        CreatePitKillZone(parent, "Z2_ChasmKillZone", new Vector3(0f, -5.5f, 67.0f), new Vector3(width, 3.0f, 34f));

        // Dramatic warm amber & fiery crimson pit uplighting
        AddPointLight(parent, "Z2_Light_Entry", new Vector3(0f, 6.4f, 42.0f), new Color(1.0f, 0.80f, 0.60f), 18f, 24f);
        AddPointLight(parent, "Z2_Light_Chasm1", new Vector3(0f, 6.8f, 59.0f), new Color(1.0f, 0.62f, 0.42f), 20f, 28f);
        AddPointLight(parent, "Z2_Light_Chasm2", new Vector3(0f, 6.8f, 75.0f), new Color(1.0f, 0.62f, 0.42f), 20f, 28f);
        AddPointLight(parent, "Z2_Light_Land", new Vector3(0f, 6.4f, 87.0f), new Color(1.0f, 0.80f, 0.60f), 18f, 24f);
        AddPointLight(parent, "Z2_PitCrimsonGlow", new Vector3(0f, -4.5f, 67.0f), new Color(1.0f, 0.22f, 0.10f), 24f, 32f);

        PlaceProp(parent, DividerRedLow, "Z2_Cover_EntryL", new Vector3(-3.2f, floorY, 40.5f), 0f, true);
        PlaceProp(parent, DividerRedLow, "Z2_Cover_Land", new Vector3(0f, floorY, 85.0f), 0f, true);
    }

    // =========================================================================
    // ZONE 3: Golden Sky-Vault Ascension (Z = 92..148, Y = 0 -> 4.2 -> 8.4, Ceil Y = 18.0)
    // =========================================================================

    private static void BuildZone3_GoldenSkyVaultAscension(Transform parent)
    {
        float zStart = 92f, zEnd = 148f, width = 22f, y0 = 0f, y1 = 4.2f, y2 = 8.4f, ceilY = 18.0f;
        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;

        // Outer Monumental Atrium Shell (solid ground floor, skylit ceiling, towering sunset windows)
        CreateBox(parent, "Z3_BaseFloor", new Vector3(0f, y0 - 0.25f, midZ), new Vector3(width + 1.2f, 0.5f, length + 0.5f), matObsidianFloor, GroundLayer, true);
        CreateBox(parent, "Z3_CeilingL", new Vector3(-7.4f, ceilY + 0.25f, midZ), new Vector3(8.2f, 0.5f, length + 0.5f), matCeiling, 0, true);
        CreateBox(parent, "Z3_CeilingR", new Vector3(7.4f, ceilY + 0.25f, midZ), new Vector3(8.2f, 0.5f, length + 0.5f), matCeiling, 0, true);

        GameObject sky3 = CreateBox(parent, "Z3_SkylightBackdrop", new Vector3(0f, ceilY + 1.2f, midZ), new Vector3(7.2f, 0.1f, length), matCrimsonSky, 0, false);
        sky3.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        for (float bz = zStart + 5f; bz < zEnd; bz += 8.0f)
            CreateBox(parent, $"Z3_SkyTruss_{bz:0}", new Vector3(0f, ceilY, bz), new Vector3(7.4f, 0.40f, 0.42f), matWindowFrame, 0, false);

        BuildWindowedSideWall(parent, "Z3_LeftWindows", zStart, zEnd, -width * 0.5f, y0, ceilY, 5, isLeft: true, sillOffset: 2.0f);
        BuildWindowedSideWall(parent, "Z3_RightWindows", zStart, zEnd, width * 0.5f, y0, ceilY, 5, isLeft: false, sillOffset: 2.0f);

        // Checkpoint 2 at Lower Arrival Hall
        CreateCheckpoint(parent, "Checkpoint_2_SkyVault", new Vector3(0f, y0, 95.5f), 6f);

        // TIER 1 -> TIER 2 ASCENT (Y = 0 -> Y = 4.2m): Blast-Jump Pad + Left Wall-Run + Right Grand Ramp!
        CreateBox(parent, "Z3_BlastPad_T1", new Vector3(0f, y0 + 0.04f, 108.5f), new Vector3(3.2f, 0.08f, 2.8f), matBlastPad, GroundLayer, true);
        AddPointLight(parent, "Z3_BlastLight_T1", new Vector3(0f, y0 + 1.0f, 108.5f), new Color(1.0f, 0.52f, 0.12f), 10f, 8f);
        BuildWallRunPanel(parent, "Z3_WallRun_T1_Left", -4.6f, isLeftWall: true, outerAnchorX: -width * 0.5f, zStart: 100.5f, zEnd: 113.5f, yBottom: 0.2f, yTop: 6.0f);
        BuildRamp(parent, "Z3_GrandRamp_Right", new Vector3(7.6f, 0f, 99.5f), new Vector3(7.6f, y1, 113.0f), 4.6f);

        // MID-TIER BALCONY (Z = 113..127, Y = 4.2m)
        CreateBox(parent, "Z3_MidBalconyDeck", new Vector3(0f, y1 - 0.22f, 120.0f), new Vector3(width + 0.4f, 0.44f, 14.0f), matObsidianFloor, GroundLayer, true);
        CreateBox(parent, "Z3_MidEdgeGold", new Vector3(0f, y1 + 0.02f, 113.2f), new Vector3(width - 1f, 0.06f, 0.24f), matGoldTrim, 0, false);
        CreateBox(parent, "Z3_MidSupportL", new Vector3(-6.2f, y1 * 0.5f, 114.2f), new Vector3(0.8f, y1, 0.8f), matSteelDark, 0, true);
        CreateBox(parent, "Z3_MidSupportR", new Vector3(6.2f, y1 * 0.5f, 114.2f), new Vector3(0.8f, y1, 0.8f), matSteelDark, 0, true);
        PlaceTimeOrb(parent, "Z3_Orb_Mid", new Vector3(0f, y1 + 1.15f, 115.5f), 2.5f);

        // TIER 2 -> TIER 3 ASCENT (Y = 4.2 -> Y = 8.4m): Blast-Jump Pad + Right->Left Wall-Run + Left Grand Ramp!
        CreateBox(parent, "Z3_BlastPad_T2", new Vector3(0f, y1 + 0.04f, 125.0f), new Vector3(3.2f, 0.08f, 2.8f), matBlastPad, GroundLayer, true);
        AddPointLight(parent, "Z3_BlastLight_T2", new Vector3(0f, y1 + 1.0f, 125.0f), new Color(1.0f, 0.52f, 0.12f), 10f, 8f);
        BuildWallRunPanel(parent, "Z3_WallRun_T2_Right", 4.2f, isLeftWall: false, outerAnchorX: width * 0.5f, zStart: 125.5f, zEnd: 138.5f, yBottom: 4.4f, yTop: 10.4f);
        BuildRamp(parent, "Z3_GrandRamp_Left", new Vector3(-7.6f, y1, 126.5f), new Vector3(-7.6f, y2, 138.5f), 4.6f);

        // CATHEDRAL THRESHOLD DECK (Z = 138..148, Y = 8.4m)
        CreateBox(parent, "Z3_UpperThresholdDeck", new Vector3(0f, y2 - 0.25f, 143.0f), new Vector3(width + 0.4f, 0.5f, 10.0f), matObsidianFloor, GroundLayer, true);
        CreateBox(parent, "Z3_UpperCarpet", new Vector3(0f, y2 + 0.01f, 143.5f), new Vector3(5.6f, 0.02f, 9.0f), matCrimsonCarpet, 0, false);
        CreateBox(parent, "Z3_UpperEdgeGold", new Vector3(0f, y2 + 0.02f, 138.2f), new Vector3(width - 1f, 0.06f, 0.24f), matGoldTrim, 0, false);
        CreateBox(parent, "Z3_UpperSupportL", new Vector3(-6.2f, y2 * 0.5f, 139.2f), new Vector3(0.9f, y2, 0.9f), matSteelDark, 0, true);
        CreateBox(parent, "Z3_UpperSupportR", new Vector3(6.2f, y2 * 0.5f, 139.2f), new Vector3(0.9f, y2, 0.9f), matSteelDark, 0, true);

        // Monumental Gold-Framed Cathedral Archway Partition into Zone 4 (Z = 148)
        BuildElevatedPartitionWall(parent, "Z3_Z4_CathedralGate", zEnd, width, y0, ceilY, y2, 10.0f, 6.8f, 0.85f);

        // Executive atrium cover & warm architectural lighting
        PlaceProp(parent, Desk1W, "Z3_LowCover_L", new Vector3(-3.8f, y0, 102.5f), 15f, true);
        PlaceProp(parent, Desk2W, "Z3_MidCover_L", new Vector3(-3.6f, y1, 119.0f), 10f, true);
        PlaceProp(parent, Desk2W, "Z3_MidCover_R", new Vector3(3.6f, y1, 119.0f), 170f, true);
        PlaceProp(parent, DividerRedLow, "Z3_TopCover_L", new Vector3(-3.2f, y2, 142.5f), 0f, true);
        PlaceProp(parent, DividerRedLow, "Z3_TopCover_R", new Vector3(3.2f, y2, 142.5f), 0f, true);

        AddPointLight(parent, "Z3_Light_Low", new Vector3(0f, 6.8f, 101.0f), new Color(1.0f, 0.76f, 0.54f), 22f, 28f);
        AddPointLight(parent, "Z3_Light_Mid", new Vector3(0f, 11.2f, 120.0f), new Color(1.0f, 0.72f, 0.50f), 24f, 30f);
        AddPointLight(parent, "Z3_Light_Top", new Vector3(0f, 15.2f, 141.0f), new Color(1.0f, 0.78f, 0.56f), 24f, 30f);
    }

    // =========================================================================
    // Regular Enemies (16 Enemies across Zones 1-3, Paced for 10s Kill Timer)
    // =========================================================================

    private static void PlaceRegularEnemies(Transform enemiesRoot, GameObject dronePrefab)
    {
        GameObject rangedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RangedEnemyPath);
        GameObject turretPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurretEnemyPath);

        // Zone 1: Crimson Penthouse Lobby (4 enemies)
        SpawnEnemy(rangedPrefab, enemiesRoot, "Z1_Ranged_1", new Vector3(-4.2f, 0.05f, 13.5f), 170f, 3.0f);
        SpawnDrone(dronePrefab, enemiesRoot, "Z1_Drone_1", new Vector3(3.6f, 2.5f, 19.0f), 180f);
        SpawnEnemy(rangedPrefab, enemiesRoot, "Z1_Ranged_2", new Vector3(4.2f, 0.05f, 25.5f), 195f, 3.0f);
        SpawnEnemy(turretPrefab, enemiesRoot, "Z1_Turret_1", new Vector3(0.0f, 0.05f, 31.0f), 180f, 4.0f);

        // Zone 2: Gauntlet Slide + Pinball Chasm (6 enemies)
        SpawnEnemy(rangedPrefab, enemiesRoot, "Z2_Ranged_1", new Vector3(-3.5f, 0.05f, 42.0f), 175f, 3.0f);
        SpawnDrone(dronePrefab, enemiesRoot, "Z2_Drone_1", new Vector3(2.0f, 2.3f, 49.5f), 180f);
        SpawnDrone(dronePrefab, enemiesRoot, "Z2_Drone_2", new Vector3(0.0f, 3.0f, 60.0f), 180f);
        SpawnDrone(dronePrefab, enemiesRoot, "Z2_Drone_3", new Vector3(0.0f, 3.4f, 73.5f), 180f);
        SpawnEnemy(turretPrefab, enemiesRoot, "Z2_Turret_1", new Vector3(-3.0f, 0.05f, 86.0f), 170f, 4.0f);
        SpawnEnemy(rangedPrefab, enemiesRoot, "Z2_Ranged_2", new Vector3(3.2f, 0.05f, 88.5f), 190f, 3.0f);

        // Zone 3: Golden Sky-Vault Ascension (6 enemies across all 3 elevations!)
        SpawnEnemy(rangedPrefab, enemiesRoot, "Z3_Ranged_1", new Vector3(-4.0f, 0.05f, 105.0f), 170f, 3.0f);
        SpawnEnemy(rangedPrefab, enemiesRoot, "Z3_Ranged_2", new Vector3(-4.5f, 4.25f, 118.0f), 175f, 3.0f);
        SpawnDrone(dronePrefab, enemiesRoot, "Z3_Drone_1", new Vector3(0.0f, 6.8f, 121.5f), 180f);
        SpawnEnemy(turretPrefab, enemiesRoot, "Z3_Turret_1", new Vector3(4.5f, 4.25f, 122.5f), 195f, 4.0f);
        SpawnDrone(dronePrefab, enemiesRoot, "Z3_Drone_2", new Vector3(0.0f, 10.6f, 134.0f), 180f);
        SpawnEnemy(rangedPrefab, enemiesRoot, "Z3_Ranged_3", new Vector3(0.0f, 8.45f, 144.5f), 180f, 3.0f);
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
    // Architectural Helpers (Penthouse Windows, Ramps, Slides, Wall-Runs)
    // =========================================================================

    private static void BuildRamp(Transform parent, string name, Vector3 bottomCenter, Vector3 topCenter, float width)
    {
        Vector3 delta = topCenter - bottomCenter;
        float horizLen = new Vector2(delta.x, delta.z).magnitude;
        float rise = delta.y;
        float slopeLen = Mathf.Sqrt(horizLen * horizLen + rise * rise);
        float pitchDeg = -Mathf.Atan2(rise, horizLen) * Mathf.Rad2Deg;

        GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ramp.name = name;
        ramp.layer = GroundLayer;
        ramp.transform.SetParent(parent, false);
        ramp.transform.position = (bottomCenter + topCenter) * 0.5f + Vector3.down * 0.18f;
        ramp.transform.rotation = Quaternion.Euler(pitchDeg, 0f, 0f);
        ramp.transform.localScale = new Vector3(width, 0.36f, slopeLen + 0.4f);
        ramp.GetComponent<Renderer>().sharedMaterial = matObsidianFloor;

        // Gold edge guide rails on the ramp
        for (int s = -1; s <= 1; s += 2)
        {
            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = $"{name}_GoldRail_{s}";
            rail.transform.SetParent(ramp.transform, false);
            rail.transform.localPosition = new Vector3(s * 0.48f, 0.60f, 0f);
            rail.transform.localScale = new Vector3(0.03f, 0.22f, 1.0f);
            rail.GetComponent<Renderer>().sharedMaterial = matGoldTrim;
            Object.DestroyImmediate(rail.GetComponent<Collider>());
        }
    }

    private static void BuildSlideObstacle(Transform parent, string name, float zPos, float width, float floorY)
    {
        Transform obs = new GameObject(name).transform;
        obs.SetParent(parent, false);

        float bottomY = floorY + 1.38f;
        float beamH = 2.2f;
        CreateBox(obs, "VaultDoorBody", new Vector3(0f, bottomY + beamH * 0.5f, zPos), new Vector3(width, beamH, 1.3f), matObsidianWall, 0, true);
        CreateBox(obs, "GoldHazardLip", new Vector3(0f, bottomY + 0.09f, zPos), new Vector3(width + 0.06f, 0.18f, 1.36f), matSlideBeam, 0, false);
        CreateBox(obs, "SidePillarL", new Vector3(-width * 0.5f - 0.35f, floorY + 1.8f, zPos), new Vector3(0.7f, 3.6f, 1.3f), matSteelDark, 0, true);
        CreateBox(obs, "SidePillarR", new Vector3(width * 0.5f + 0.35f, floorY + 1.8f, zPos), new Vector3(0.7f, 3.6f, 1.3f), matSteelDark, 0, true);
    }

    private static void BuildWindowedSideWall(
        Transform parent, string name, float zStart, float zEnd, float wallX,
        float floorY, float ceilY, int windowCount, bool isLeft, float sillOffset = 1.4f)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);

        float length = zEnd - zStart;
        float midZ = (zStart + zEnd) * 0.5f;
        float wallThick = 0.60f;
        float sillY = floorY + sillOffset;
        float headY = ceilY - 0.75f;
        float winH = Mathf.Max(2.0f, headY - sillY);
        float sign = isLeft ? -1f : 1f;
        float wallCenterX = wallX + sign * wallThick * 0.5f;

        CreateBox(group, "LowerWall", new Vector3(wallCenterX, floorY + (sillY - floorY) * 0.5f, midZ), new Vector3(wallThick, sillY - floorY, length), matObsidianWall, 0, true);
        CreateBox(group, "GoldSill", new Vector3(wallX - sign * 0.08f, sillY, midZ), new Vector3(0.32f, 0.12f, length), matGoldTrim, 0, true);
        CreateBox(group, "Header", new Vector3(wallCenterX, headY + (ceilY - headY) * 0.5f, midZ), new Vector3(wallThick, ceilY - headY, length), matWarmCharcoal, 0, true);
        CreateBox(group, "GlassCollider", new Vector3(wallCenterX, sillY + winH * 0.5f, midZ), new Vector3(0.16f, winH, length), null, 0, true, renderMesh: false);

        // Exact room-length Crimson Storm sky backdrop (shadowless so sunset streams through!)
        GameObject sky = CreateBox(group, "SkyBackdrop", new Vector3(wallX + sign * 2.2f, sillY + winH * 0.5f, midZ), new Vector3(0.1f, winH + 2.5f, length), matCrimsonSky, 0, false);
        sky.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        float bayLen = length / Mathf.Max(1, windowCount);
        float pillarZ = Mathf.Clamp(bayLen * 0.20f, 1.4f, 2.8f);
        for (int i = 0; i <= windowCount; i++)
        {
            float pSize = (i == 0 || i == windowCount) ? pillarZ * 0.6f : pillarZ;
            float pCenter = (i == 0) ? (zStart + pSize * 0.5f) : (i == windowCount) ? (zEnd - pSize * 0.5f) : (zStart + i * bayLen);
            CreateBox(group, $"Pillar_{i}", new Vector3(wallCenterX, sillY + winH * 0.5f, pCenter), new Vector3(wallThick, winH, pSize), matObsidianWall, 0, true);
        }

        for (int i = 0; i < windowCount; i++)
        {
            float wz = zStart + (i + 0.5f) * bayLen;
            float winW = bayLen - pillarZ;
            float frameX = wallX + sign * 0.10f;
            CreateBox(group, $"Mullion_V1_{i}", new Vector3(frameX, sillY + winH * 0.5f, wz - winW * 0.22f), new Vector3(0.12f, winH, 0.11f), matWindowFrame, 0, false);
            CreateBox(group, $"Mullion_V2_{i}", new Vector3(frameX, sillY + winH * 0.5f, wz + winW * 0.22f), new Vector3(0.12f, winH, 0.11f), matWindowFrame, 0, false);
            CreateBox(group, $"Mullion_H1_{i}", new Vector3(frameX, sillY + winH * 0.36f, wz), new Vector3(0.10f, 0.10f, winW), matWindowFrame, 0, false);
            CreateBox(group, $"Mullion_H2_{i}", new Vector3(frameX, sillY + winH * 0.72f, wz), new Vector3(0.10f, 0.10f, winW), matWindowFrame, 0, false);
        }
    }

    private static void BuildPartitionWallWithOpening(
        Transform parent, string name, float zPos, float totalWidth, float height,
        float openW, float openH, float wallThick, float floorY)
    {
        float sideW = Mathf.Max(0.4f, (totalWidth - openW) * 0.5f);
        float sideOffsetX = openW * 0.5f + sideW * 0.5f;

        CreateBox(parent, $"{name}_SideL", new Vector3(-sideOffsetX, floorY + height * 0.5f, zPos), new Vector3(sideW, height, wallThick), matObsidianWall, 0, true);
        CreateBox(parent, $"{name}_SideR", new Vector3(sideOffsetX, floorY + height * 0.5f, zPos), new Vector3(sideW, height, wallThick), matObsidianWall, 0, true);

        float headerH = Mathf.Max(0.2f, height - openH);
        CreateBox(parent, $"{name}_Header", new Vector3(0f, floorY + openH + headerH * 0.5f, zPos), new Vector3(openW + 0.4f, headerH, wallThick), matWarmCharcoal, 0, true);

        CreateBox(parent, $"{name}_FrameL", new Vector3(-openW * 0.5f, floorY + openH * 0.5f, zPos), new Vector3(0.28f, openH, wallThick + 0.16f), matGoldTrim, 0, false);
        CreateBox(parent, $"{name}_FrameR", new Vector3(openW * 0.5f, floorY + openH * 0.5f, zPos), new Vector3(0.28f, openH, wallThick + 0.16f), matGoldTrim, 0, false);
        CreateBox(parent, $"{name}_FrameTop", new Vector3(0f, floorY + openH, zPos), new Vector3(openW + 0.56f, 0.28f, wallThick + 0.16f), matGoldTrim, 0, false);
    }

    private static void BuildElevatedPartitionWall(
        Transform parent, string name, float zPos, float totalWidth, float baseY, float ceilY,
        float openBottomY, float openW, float openH, float wallThick)
    {
        float lowerH = openBottomY - baseY;
        CreateBox(parent, $"{name}_LowerSolid", new Vector3(0f, baseY + lowerH * 0.5f, zPos), new Vector3(totalWidth + 1.2f, lowerH, wallThick), matObsidianWall, 0, true);
        BuildPartitionWallWithOpening(parent, name, zPos, totalWidth, ceilY - openBottomY, openW, openH, wallThick, openBottomY);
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
            CreateBox(group, "SupportArm_FTop", new Vector3(strutX, yTop - 0.55f, midZ - armOffsetZ), new Vector3(strutW, 0.34f, 0.40f), matSteelDark, 0, false);
            CreateBox(group, "SupportArm_FBot", new Vector3(strutX, yBottom + 0.55f, midZ - armOffsetZ), new Vector3(strutW, 0.34f, 0.40f), matSteelDark, 0, false);
            CreateBox(group, "SupportArm_BTop", new Vector3(strutX, yTop - 0.55f, midZ + armOffsetZ), new Vector3(strutW, 0.34f, 0.40f), matSteelDark, 0, false);
            CreateBox(group, "SupportArm_BBot", new Vector3(strutX, yBottom + 0.55f, midZ + armOffsetZ), new Vector3(strutW, 0.34f, 0.40f), matSteelDark, 0, false);
        }

        float stripeX = isLeftWall ? (innerFaceX + 0.02f) : (innerFaceX - 0.02f);
        CreateBox(group, "SpeedStripe_Up", new Vector3(stripeX, yBottom + height * 0.62f, midZ), new Vector3(0.04f, 0.14f, length - 0.5f), matWallRunStripe, 0, false);
        CreateBox(group, "SpeedStripe_Lo", new Vector3(stripeX, yBottom + height * 0.34f, midZ), new Vector3(0.04f, 0.14f, length - 0.5f), matWallRunStripe, 0, false);
    }

    // =========================================================================
    // Props, Checkpoints, Time Orbs, KillZone, Utilities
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
        string[] clutterNames = { "News_Stack", "Paper_1", "TrashBag_1", "Coffee_Cup" };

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
        mr.sharedMaterial = trashSharedMat != null ? trashSharedMat : matObsidianWall;
    }

    private static void CreateCheckpoint(Transform parent, string name, Vector3 pos, float bonusSeconds)
    {
        GameObject cp = new GameObject(name);
        cp.transform.SetParent(parent, false);
        cp.transform.position = pos;

        BoxCollider trig = cp.AddComponent<BoxCollider>();
        trig.isTrigger = true;
        trig.size = new Vector3(16f, 5.0f, 3.2f);
        trig.center = new Vector3(0f, 2.4f, 0f);

        GameObject respawn = new GameObject("RespawnPoint");
        respawn.transform.SetParent(cp.transform, false);
        respawn.transform.localPosition = new Vector3(0f, 1.1f, 0f);

        Light ind = new GameObject("CheckpointLight").AddComponent<Light>();
        ind.transform.SetParent(cp.transform, false);
        ind.transform.localPosition = new Vector3(0f, 2.4f, 0f);
        ind.type = LightType.Point;
        ind.color = new Color(1.0f, 0.76f, 0.25f);
        ind.intensity = 5.5f;
        ind.range = 8.5f;
        ind.shadows = LightShadows.None;

        Level3CheckpointTrigger trigger = cp.AddComponent<Level3CheckpointTrigger>();
        SerializedObject so = new SerializedObject(trigger);
        so.FindProperty("respawnPoint").objectReferenceValue = respawn.transform;
        so.FindProperty("indicatorLight").objectReferenceValue = ind;
        so.FindProperty("checkpointTimeBonus").floatValue = bonusSeconds;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreatePitKillZone(Transform parent, string name, Vector3 pos, Vector3 size)
    {
        GameObject kz = new GameObject(name);
        kz.transform.SetParent(parent, false);
        kz.transform.position = pos;
        BoxCollider kzCol = kz.AddComponent<BoxCollider>();
        kzCol.isTrigger = true;
        kzCol.size = size;
        kz.AddComponent<Level3KillZone>();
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

        AddPointLight(orb.transform, "OrbGlow", Vector3.zero, new Color(1f, 0.82f, 0.22f), 6f, 6f);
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

    private static void UpdateBuildSettingsOrder()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(s => s.path == ScenePath);
        int l3 = scenes.FindIndex(s => s.path == Level3Path);
        if (l3 >= 0) scenes.Insert(l3 + 1, new EditorBuildSettingsScene(ScenePath, true));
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
