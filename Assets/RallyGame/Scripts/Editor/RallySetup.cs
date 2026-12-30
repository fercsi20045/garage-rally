using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Menü: Rally → Pályák és menü felépítése
// Felépíti a RallyCar prefabot, a jármű előképeket, a Garázst és mind a 10 élethű pályát
// (beleértve a tatai Kossuth tér másolatát), ACES tónusleképezéssel, acélrácsos hidakkal, alagutakkal és tó-ugratókkal.
public static class RallySetup
{
    const string Root = "Assets/RallyGame";
    const string MatDir = Root + "/Materials";
    const string GenDir = Root + "/Generated";
    const string TexDir = GenDir + "/Textures";
    const string PreviewDir = Root + "/Resources/CarModels/Kenney/Previews";
    const string PrefabPath = Root + "/Prefabs/RallyCar.prefab";
    const string SceneDir = "Assets/Scenes";

    static Material mAsphalt, mGravel, mCobble, mBridgeDeck, mGarageFloor, mLakeBed;
    static Material mTerrainForest, mTerrainQuarry, mTerrainLakeside, mTerrainSnow, mTerrainStadium;
    static Material mTerrainAutumn, mTerrainVineyard, mTerrainHarbour, mTerrainDesert, mTerrainTata;
    static Material mKerb, mGuardrail, mWall, mLine, mTrunk, mBirchBark, mRock, mSunkenRock, mSpikeRock, mChromeRust, mTunnelWall, mGantry, mTireStack;
    static Material mLeavesOak, mLeavesOlive, mLeavesDeep, mLeavesBirch, mPineMat, mSnowCap, mAutumnRed, mAutumnAmber, mCypressMat, mVineLeaf, mDesertShrub, mDesertRock;
    static Material mBannerFinish, mBannerCheckpoint, mFlagFinish, mFlagStage, mPitBuilding, mSteelTruss, mWoodPier, mQuarryOchre;
    static Material mContRed, mContBlue, mContYellow, mContTeal, mLightGlow, mCloud, mSkyUnderDeck;
    static Material mBarRed, mBarWhite, mChevron, mWater, mSkybox;
    static Material mTownCream, mTownOchre, mTownPeach, mTownSage, mRoofTile, mCopperDome, mLimestone;
    static VolumeProfile postProfile;
    static PhysicsMaterial slippery;
    static Mesh armcoMesh, leafCrownMesh, pineTierMesh, wavingFlagMesh, boulderMesh, crystalSpikeMesh;

    [MenuItem("Rally/Pályák és menü felépítése")]
    public static void BuildAll()
    {
        PlayerSettings.runInBackground = true;
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EnsureFolder(MatDir);
        EnsureFolder(GenDir);
        EnsureFolder(TexDir);
        EnsureFolder(PreviewDir);
        EnsureFolder(Root + "/Prefabs");
        EnsureFolder(SceneDir);

        CarModelImport.ReimportModels();
        MakeMaterials();
        armcoMesh = BuildArmcoSegmentMesh();
        leafCrownMesh = BuildOrganicCrownMesh();
        pineTierMesh = BuildOrganicPineMesh();
        boulderMesh = BuildBoulderMesh();
        crystalSpikeMesh = BuildCrystalSpikeMesh();
        wavingFlagMesh = BuildWavingFlagMesh();

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var prefab = BuildCarPrefab();
        GenerateMissingCarPreviews(prefab);

        var scenes = new List<EditorBuildSettingsScene>();
        string menuPath = BuildMenuScene(prefab);
        scenes.Add(new EditorBuildSettingsScene(menuPath, true));

        for (int i = 0; i < TrackLayouts.All.Length; i++)
        {
            if (!Application.isBatchMode)
                EditorUtility.DisplayProgressBar("Rally", "Pálya építése: " + TrackLayouts.All[i].name, (i + 1f) / (TrackLayouts.All.Length + 1));
            string p = BuildTrackScene(TrackLayouts.All[i], prefab);
            scenes.Add(new EditorBuildSettingsScene(p, true));
        }
        if (!Application.isBatchMode) EditorUtility.ClearProgressBar();

        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorSceneManager.OpenScene(menuPath);
        Debug.Log($"RallySetup kész! Menü + {TrackLayouts.All.Length} élethű pálya felépítve.");
    }

    public static void BuildTrack11OnlyAndSave()
    {
        EnsureFolder(MatDir); EnsureFolder(GenDir); EnsureFolder(TexDir); EnsureFolder(SceneDir);
        MakeMaterials();
        armcoMesh = BuildArmcoSegmentMesh();
        leafCrownMesh = BuildOrganicCrownMesh();
        pineTierMesh = BuildOrganicPineMesh();
        boulderMesh = BuildBoulderMesh();
        crystalSpikeMesh = BuildCrystalSpikeMesh();
        wavingFlagMesh = BuildWavingFlagMesh();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) prefab = BuildCarPrefab();
        string p = BuildTrackScene(TrackLayouts.All[11], prefab);
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == p))
        {
            list.Add(new EditorBuildSettingsScene(p, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Track_11 (Tata Öreg-tó) felépítve és hozzáadva a buildhez: " + p);
    }

    // ---------------- Jármű Előkép Generálás ----------------

    static void GenerateMissingCarPreviews(GameObject carPrefab)
    {
        EnsureFolder(PreviewDir);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo = new GameObject("PreviewCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0, 0, 0, 0);
        cam.fieldOfView = 30f;

        var lightGo = new GameObject("PreviewLight");
        var l = lightGo.AddComponent<Light>();
        l.type = LightType.Directional;
        l.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
        l.intensity = 1.7f;
        RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.64f);

        var rt = new RenderTexture(256, 192, 24, RenderTextureFormat.ARGB32);
        var prevTex = new Texture2D(256, 192, TextureFormat.RGBA32, false);

        foreach (var entry in CarModels.All)
        {
            int idx = System.Array.IndexOf(CarModels.All, entry);
            string outPath = $"{PreviewDir}/{entry.file}.png";

            var car = (GameObject)PrefabUtility.InstantiatePrefab(carPrefab);
            car.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 145f, 0f));
            Color defaultBody = entry.file == "bathtub" ? new Color(0.95f, 0.96f, 0.98f)
                              : entry.file == "lowrider" ? new Color(0.96f, 0.74f, 0.16f)
                              : (entry.file == "hearse" ? new Color(0.11f, 0.11f, 0.13f)
                              : (entry.file == "batmobile" ? new Color(0.04f, 0.04f, 0.05f)
                              : (entry.file == "hunter-car" ? new Color(0.24f, 0.34f, 0.18f)
                              : (entry.file == "battle-bus" ? new Color(0.12f, 0.42f, 0.86f)
                              : (entry.tier == "DRIFT" ? new Color(0.10f, 0.36f, 0.92f)
                              : (entry.tier == "VERSENY" ? new Color(0.95f, 0.45f, 0.05f)
                              : (entry.file == "baby-walker" ? new Color(0.20f, 0.68f, 0.96f) : new Color(0.88f, 0.12f, 0.10f))))))));
            var st = new CarStyle
            {
                carModel = idx,
                bodyColor = defaultBody,
                paintFinish = entry.file == "lowrider" ? 1 : (entry.file == "batmobile" ? 0 : 1),
                pattern = (entry.file == "bathtub" || entry.file == "shopping-cart" || entry.file == "baby-walker" || entry.file == "lowrider" || entry.file == "hunter-car" || entry.file == "hearse" || entry.file == "batmobile" || entry.file == "battle-bus") ? 0 : 1,
                patternColor = Color.white,
                accentColor = new Color(1f, 0.80f, 0.10f),
                spoilerStyle = (entry.file == "bathtub" || entry.file == "shopping-cart" || entry.file == "baby-walker" || entry.file == "race-formula" || entry.file == "lowrider" || entry.file == "hunter-car" || entry.file == "hearse" || entry.file == "batmobile" || entry.file == "battle-bus") ? 0 : 3,
                helmet = false,
            };
            CarPaint.Apply(car, st, true);

            cam.transform.position = new Vector3(0f, 1.85f, -5.2f);
            cam.transform.LookAt(new Vector3(0f, 0.55f, 0f));
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            prevTex.ReadPixels(new Rect(0, 0, 256, 192), 0, 0);
            prevTex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;

            File.WriteAllBytes(outPath, prevTex.EncodeToPNG());
            Object.DestroyImmediate(car);
        }

        Object.DestroyImmediate(prevTex);
        Object.DestroyImmediate(rt);
        AssetDatabase.Refresh();
    }

    // ---------------- Anyagok, Textúrák & Utófeldolgozás ----------------

    static Texture2D SaveTexAsset(string name, Texture2D tex, bool isNormal = false, bool isLinearData = false)
    {
        string path = $"{TexDir}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            if (isNormal)
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.convertToNormalmap = false;
            }
            if (isLinearData || isNormal) ti.sRGBTexture = false;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.filterMode = FilterMode.Bilinear;
            ti.anisoLevel = 8;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void MakeMaterials()
    {
        var tAsphalt = SaveTexAsset("Tex_Asphalt", ProceduralTextures.Asphalt());
        var tAsphaltN = SaveTexAsset("Tex_Asphalt_N", ProceduralTextures.AsphaltNormal(), isNormal: true);
        var tGravel = SaveTexAsset("Tex_Gravel", ProceduralTextures.Gravel());
        var tCobble = SaveTexAsset("Tex_Cobble", ProceduralTextures.Cobblestone());
        var tCobbleN = SaveTexAsset("Tex_Cobble_N", ProceduralTextures.CobbleNormal(), isNormal: true);
        var tCobbleAO = SaveTexAsset("Tex_Cobble_AO", ProceduralTextures.CobbleAO(), isLinearData: true);
        var tBridge = SaveTexAsset("Tex_BridgeDeck", ProceduralTextures.BridgeDeck());
        var tGrass = SaveTexAsset("Tex_Grass", ProceduralTextures.Grass());
        var tKerb = SaveTexAsset("Tex_Kerb", ProceduralTextures.Kerb());
        var tGuard = SaveTexAsset("Tex_Guardrail", ProceduralTextures.Guardrail());
        var tRock = SaveTexAsset("Tex_Rock", ProceduralTextures.Rock());
        var tRockN = SaveTexAsset("Tex_Rock_N", ProceduralTextures.RockCracksNormal(), isNormal: true);
        var tRockAO = SaveTexAsset("Tex_Rock_AO", ProceduralTextures.RockCracksAO(), isLinearData: true);
        var tRustChromeA = SaveTexAsset("Tex_RustChrome_A", ProceduralTextures.RustChromeAlbedo());
        var tRustChromeR = SaveTexAsset("Tex_RustChrome_R", ProceduralTextures.RustChromeRoughness(), isLinearData: true);
        var tRustChromeM = SaveTexAsset("Tex_RustChrome_M", ProceduralTextures.RustChromeMetallic(), isLinearData: true);
        var tRustChromeN = SaveTexAsset("Tex_RustChrome_N", ProceduralTextures.RustChromeNormal(), isNormal: true);
        var tRustChromeAO = SaveTexAsset("Tex_RustChrome_AO", ProceduralTextures.RustChromeAO(), isLinearData: true);
        var tBark = SaveTexAsset("Tex_Bark", ProceduralTextures.Bark());
        var tFoliage = SaveTexAsset("Tex_Foliage", ProceduralTextures.Foliage());
        var tFin = SaveTexAsset("Tex_BannerFinish", ProceduralTextures.CheckeredBanner("FINISH"));
        var tChk = SaveTexAsset("Tex_BannerCheckpoint", ProceduralTextures.CheckeredBanner("CHECKPOINT"));
        var tRallyFlag = SaveTexAsset("Tex_RallyFlag", ProceduralTextures.RallyFlagBanner());
        var tPit = SaveTexAsset("Tex_PitBuilding", ProceduralTextures.PitBuilding());
        var tGar = SaveTexAsset("Tex_GarageFloor", ProceduralTextures.GarageFloor());
        var tGarAO = SaveTexAsset("Tex_GarageFloor_AO", ProceduralTextures.GarageFloorAO(), isLinearData: true);

        var tTownCream = SaveTexAsset("Tex_TownCream", ProceduralTextures.HistoricBuilding(new Color(0.86f, 0.80f, 0.66f)));
        var tTownOchre = SaveTexAsset("Tex_TownOchre", ProceduralTextures.HistoricBuilding(new Color(0.85f, 0.68f, 0.36f)));
        var tTownPeach = SaveTexAsset("Tex_TownPeach", ProceduralTextures.HistoricBuilding(new Color(0.82f, 0.58f, 0.44f)));
        var tTownSage = SaveTexAsset("Tex_TownSage", ProceduralTextures.HistoricBuilding(new Color(0.66f, 0.72f, 0.58f)));

        Shader trackShader = Shader.Find("RallyGame/RallyTrackSurface") ?? Shader.Find("Universal Render Pipeline/Lit");
        Shader propShader = Shader.Find("RallyGame/RallyStylizedProp") ?? Shader.Find("Universal Render Pipeline/Lit");
        Shader flagShader = Shader.Find("RallyGame/RallyFlag") ?? propShader;
        Shader skyShader = Shader.Find("RallyGame/RallySkybox");
        Shader waterShader = Shader.Find("RallyGame/RallyWater") ?? Shader.Find("Universal Render Pipeline/Lit");

        mAsphalt = MakeTrackMat("Asphalt", trackShader, tAsphalt, Color.white, new Vector2(1f, 0.75f), 0.34f, 0.16f, 0f, tAsphaltN, null, 0.24f);
        mGravel = MakeTrackMat("Gravel", trackShader, tGravel, Color.white, new Vector2(1f, 0.75f), 0.12f, 0.24f, 0f, tRockN, tRockAO, 0.05f);
        mLakeBed = MakeTrackMat("LakeBed", trackShader, tGravel, new Color(0.86f, 0.92f, 0.94f), new Vector2(1f, 0.75f), 0.22f, 0.20f, 0f, tRockN, tRockAO, 0.04f);
        if (mLakeBed.HasProperty("_UnderwaterCaustics")) mLakeBed.SetFloat("_UnderwaterCaustics", 1f);
        EditorUtility.SetDirty(mLakeBed);

        mCobble = MakeTrackMat("Cobblestone", trackShader, tCobble, Color.white, new Vector2(1.4f, 1.0f), 0.38f, 0.14f, 0f, tCobbleN, tCobbleAO, 0.26f);
        mBridgeDeck = MakeTrackMat("BridgeDeck", trackShader, tBridge, Color.white, new Vector2(1f, 0.5f), 0.32f, 0.14f, 0f, tAsphaltN, null, 0.22f);

        mTerrainForest = MakeTerrainMat("TerrainForest", trackShader, tGrass, new Color(0.14f, 0.28f, 0.08f), new Color(0.24f, 0.33f, 0.12f), new Color(0.30f, 0.29f, 0.28f), 0.08f, 0f, 0f, tRockN, tRockAO);
        mTerrainQuarry = MakeTerrainMat("TerrainQuarry", trackShader, tRock, new Color(0.38f, 0.36f, 0.33f), new Color(0.46f, 0.38f, 0.27f), new Color(0.26f, 0.25f, 0.24f), 0.07f, 0f, 0f, tRockN, tRockAO);
        mTerrainLakeside = MakeTerrainMat("TerrainLakeside", trackShader, tRock, new Color(0.58f, 0.50f, 0.32f), new Color(0.26f, 0.40f, 0.16f), new Color(0.40f, 0.36f, 0.28f), 0.10f, 0f, 0f, tRockN, tRockAO, -0.12f);
        mTerrainSnow = MakeTerrainMat("TerrainSnow", trackShader, tRock, new Color(0.74f, 0.80f, 0.88f), new Color(0.62f, 0.70f, 0.80f), new Color(0.25f, 0.29f, 0.35f), 0.22f, 1.0f, 0f, tRockN, tRockAO);
        mTerrainStadium = MakeTerrainMat("TerrainStadium", trackShader, tGrass, new Color(0.15f, 0.36f, 0.11f), new Color(0.22f, 0.43f, 0.15f), new Color(0.34f, 0.36f, 0.38f), 0.14f, 0f, 1f, tAsphaltN, null);
        mTerrainAutumn = MakeTerrainMat("TerrainAutumn", trackShader, tGrass, new Color(0.25f, 0.20f, 0.11f), new Color(0.36f, 0.23f, 0.11f), new Color(0.23f, 0.23f, 0.24f), 0.10f, 0f, 0f, tRockN, tRockAO);
        mTerrainVineyard = MakeTerrainMat("TerrainVineyard", trackShader, tRock, new Color(0.45f, 0.34f, 0.19f), new Color(0.48f, 0.43f, 0.19f), new Color(0.38f, 0.29f, 0.22f), 0.09f, 0f, 0f, tRockN, tRockAO);
        mTerrainHarbour = MakeTerrainMat("TerrainHarbour", trackShader, tRock, new Color(0.38f, 0.40f, 0.42f), new Color(0.31f, 0.33f, 0.36f), new Color(0.24f, 0.26f, 0.28f), 0.24f, 0f, 2f, tAsphaltN, tRockAO, -1.45f);
        mTerrainDesert = MakeTerrainMat("TerrainDesert", trackShader, tRock, new Color(0.68f, 0.45f, 0.26f), new Color(0.55f, 0.33f, 0.18f), new Color(0.44f, 0.21f, 0.14f), 0.06f, 0f, 0f, tRockN, tRockAO);
        mTerrainTata = MakeTerrainMat("TerrainTata", trackShader, tGrass, new Color(0.19f, 0.35f, 0.12f), new Color(0.25f, 0.39f, 0.15f), new Color(0.34f, 0.33f, 0.32f), 0.12f, 0f, 0f, tCobbleN, tCobbleAO);
        mKerb = MakeTrackMat("Kerb", trackShader, tKerb, Color.white, new Vector2(1f, 0.35f), 0.26f, 0.08f, 0f, tAsphaltN, null, 0.12f);
        mGarageFloor = MakeTrackMat("GarageFloor", trackShader, tGar, Color.white, new Vector2(16f, 16f), 0.86f, 0.06f, 0f, null, tGarAO, 0.62f);

        mGuardrail = MakePropMat("Guardrail", propShader, tGuard, new Color(0.88f, 0.90f, 0.94f), 0.72f, 0.74f, tRustChromeN, tRustChromeR, tRustChromeM, tRustChromeAO, 0.50f);
        mSteelTruss = MakePropMat("SteelTruss", propShader, tRustChromeA, new Color(0.85f, 0.87f, 0.90f), 0.75f, 0.85f, tRustChromeN, tRustChromeR, tRustChromeM, tRustChromeAO, 0.45f);
        mChromeRust = MakePropMat("ChromeRust", propShader, tRustChromeA, Color.white, 0.92f, 0.95f, tRustChromeN, tRustChromeR, tRustChromeM, tRustChromeAO, 0.55f);
        mBannerFinish = MakePropMat("BannerFinish", propShader, tFin, Color.white, 0.25f, 0f);
        mBannerCheckpoint = MakePropMat("BannerCheckpoint", propShader, tChk, Color.white, 0.25f, 0f);
        mPitBuilding = MakePropMat("PitBuilding", propShader, tPit, Color.white, 0.28f, 0f);

        mFlagFinish = MakeFlagMat("FlagFinish", flagShader, tFin);
        mFlagStage = MakeFlagMat("FlagStage", flagShader, tRallyFlag);

        mWall = MakePropMat("Barrier", propShader, tRock, new Color(0.75f, 0.75f, 0.76f), 0.22f, 0f, tRockN, null, null, tRockAO);
        mLine = MakePropMat("StartLine", propShader, null, Color.white, 0.24f, 0f);
        mTrunk = MakePropMat("TreeTrunk", propShader, tBark, new Color(0.92f, 0.85f, 0.78f), 0.08f, 0f);
        mBirchBark = MakePropMat("BirchBark", propShader, tRock, new Color(0.92f, 0.92f, 0.89f), 0.12f, 0f, tRockN, null, null, tRockAO);
        mLeavesOak = MakePropMat("TreeOak", propShader, tFoliage, new Color(0.32f, 0.56f, 0.18f), 0.16f, 0f, null, null, null, null, 0.55f);
        mLeavesOlive = MakePropMat("TreeOlive", propShader, tFoliage, new Color(0.42f, 0.56f, 0.22f), 0.14f, 0f, null, null, null, null, 0.50f);
        mLeavesDeep = MakePropMat("TreeDeep", propShader, tFoliage, new Color(0.24f, 0.44f, 0.16f), 0.16f, 0f, null, null, null, null, 0.55f);
        mLeavesBirch = MakePropMat("TreeBirch", propShader, tFoliage, new Color(0.56f, 0.68f, 0.24f), 0.16f, 0f, null, null, null, null, 0.55f);
        mPineMat = MakePropMat("TreePine", propShader, tFoliage, new Color(0.18f, 0.38f, 0.18f), 0.14f, 0f, null, null, null, null, 1.05f, 2.3f);
        mSnowCap = MakePropMat("SnowCap", propShader, tRock, new Color(0.94f, 0.96f, 0.99f), 0.28f, 0f, tRockN, null, null, tRockAO, 0.85f, 2.6f);
        mAutumnRed = MakePropMat("AutumnRed", propShader, tFoliage, new Color(0.76f, 0.24f, 0.12f), 0.14f, 0f, null, null, null, null, 0.55f);
        mAutumnAmber = MakePropMat("AutumnAmber", propShader, tFoliage, new Color(0.86f, 0.52f, 0.14f), 0.14f, 0f, null, null, null, null, 0.55f);
        mCypressMat = MakePropMat("CypressLeaf", propShader, tFoliage, new Color(0.18f, 0.35f, 0.16f), 0.14f, 0f, null, null, null, null, 0.72f);
        mVineLeaf = MakePropMat("VineLeaf", propShader, tFoliage, new Color(0.36f, 0.58f, 0.18f), 0.16f, 0f);
        mWoodPier = MakePropMat("WoodPier", propShader, tBark, new Color(0.68f, 0.54f, 0.38f), 0.12f, 0f);
        mQuarryOchre = MakePropMat("QuarryOchre", propShader, tRock, new Color(0.86f, 0.68f, 0.24f), 0.30f, 0.3f, tRustChromeN, tRustChromeR, null, tRustChromeAO);
        mContRed = MakePropMat("ContainerRed", propShader, tGuard, new Color(0.80f, 0.18f, 0.15f), 0.38f, 0.35f);
        mContBlue = MakePropMat("ContainerBlue", propShader, tGuard, new Color(0.16f, 0.42f, 0.78f), 0.38f, 0.35f);
        mContYellow = MakePropMat("ContainerYellow", propShader, tGuard, new Color(0.90f, 0.70f, 0.14f), 0.38f, 0.35f);
        mContTeal = MakePropMat("ContainerTeal", propShader, tGuard, new Color(0.14f, 0.60f, 0.58f), 0.38f, 0.35f);
        mLightGlow = MakePropMat("FloodLightGlow", propShader, null, new Color(1.0f, 0.98f, 0.88f), 0.90f, 0f);
        mCloud = MakePropMat("CloudWhite", propShader, null, new Color(0.95f, 0.97f, 1.0f), 0.08f, 0f);
        mSkyUnderDeck = MakePropMat("SkyUnderDeck", propShader, null, new Color(0.24f, 0.30f, 0.42f), 0.52f, 0.65f);
        mDesertShrub = MakePropMat("DesertShrub", propShader, tFoliage, new Color(0.48f, 0.52f, 0.28f), 0.10f, 0f, null, null, null, null, 0.80f);
        mDesertRock = MakePropMat("DesertRock", propShader, tRock, new Color(0.86f, 0.54f, 0.34f), 0.08f, 0f, tRockN, null, null, tRockAO, 0.32f, 3.0f);
        mRock = MakePropMat("Rock", propShader, tRock, new Color(0.86f, 0.84f, 0.80f), 0.08f, 0f, tRockN, null, null, tRockAO, 0.30f, 3.0f);
        if (mRock.HasProperty("_BumpScale")) mRock.SetFloat("_BumpScale", 2.15f);
        EditorUtility.SetDirty(mRock);
        mSunkenRock = MakePropMat("SunkenRock", propShader, tRock, new Color(0.72f, 0.82f, 0.84f), 0.12f, 0f, tRockN, null, null, tRockAO, 0.35f, 3.0f);
        if (mSunkenRock.HasProperty("_UnderwaterCaustics")) mSunkenRock.SetFloat("_UnderwaterCaustics", 1f);
        if (mSunkenRock.HasProperty("_BumpScale")) mSunkenRock.SetFloat("_BumpScale", 2.2f);
        EditorUtility.SetDirty(mSunkenRock);

        mSpikeRock = MakePropMat("SpikeRock", propShader, tRock, new Color(0.22f, 0.26f, 0.30f), 0.52f, 0.30f, tRockN, null, null, tRockAO, 1.75f, 2.0f);
        if (mSpikeRock.HasProperty("_RimColor")) mSpikeRock.SetColor("_RimColor", new Color(0.84f, 0.96f, 1.0f));
        EditorUtility.SetDirty(mSpikeRock);

        mTunnelWall = MakePropMat("TunnelWall", propShader, tRock, new Color(0.50f, 0.51f, 0.53f), 0.22f, 0f, tRockN, null, null, tRockAO);
        mGantry = MakePropMat("Gantry", propShader, null, new Color(0.24f, 0.27f, 0.31f), 0.60f, 0.55f);
        mTireStack = MakePropMat("TireStack", propShader, null, new Color(0.14f, 0.14f, 0.16f), 0.16f, 0f);
        mBarRed = MakePropMat("BarrierRed", propShader, null, new Color(0.78f, 0.16f, 0.14f), 0.32f, 0f);
        mBarWhite = MakePropMat("BarrierWhite", propShader, null, new Color(0.88f, 0.88f, 0.88f), 0.32f, 0f);
        mChevron = MakePropMat("ChevronSign", propShader, tKerb, Color.white, 0.30f, 0f);

        mTownCream = MakePropMat("TownCream", propShader, tTownCream, Color.white, 0.22f, 0f);
        mTownOchre = MakePropMat("TownOchre", propShader, tTownOchre, Color.white, 0.22f, 0f);
        mTownPeach = MakePropMat("TownPeach", propShader, tTownPeach, Color.white, 0.22f, 0f);
        mTownSage = MakePropMat("TownSage", propShader, tTownSage, Color.white, 0.22f, 0f);
        mRoofTile = MakePropMat("RoofTile", propShader, tRock, new Color(0.76f, 0.34f, 0.21f), 0.24f, 0f, tRockN, null, null, tRockAO);
        mCopperDome = MakePropMat("CopperDome", propShader, null, new Color(0.28f, 0.62f, 0.52f), 0.58f, 0.62f);
        mLimestone = MakePropMat("Limestone", propShader, tRock, new Color(0.92f, 0.89f, 0.82f), 0.24f, 0f, tRockN, null, null, tRockAO);

        {
            string wPath = $"{MatDir}/LakeWater.mat";
            mWater = AssetDatabase.LoadAssetAtPath<Material>(wPath);
            if (mWater == null) { mWater = new Material(waterShader); AssetDatabase.CreateAsset(mWater, wPath); }
            else mWater.shader = waterShader;
            EditorUtility.SetDirty(mWater);
        }

        if (skyShader != null)
        {
            string skyPath = $"{MatDir}/RallySkybox.mat";
            mSkybox = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (mSkybox == null) { mSkybox = new Material(skyShader); AssetDatabase.CreateAsset(mSkybox, skyPath); }
            else mSkybox.shader = skyShader;
            mSkybox.SetFloat("_RainFactor", 0f);
            EditorUtility.SetDirty(mSkybox);
        }

        // Utófeldolgozás (ACES Tonemapping + Bloom + Vignette + Színjavítás) — tiszta asset-újraépítéssel!
        string vpPath = $"{MatDir}/RallyPostProfile.asset";
        AssetDatabase.DeleteAsset(vpPath);
        postProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(postProfile, vpPath);
        var tone = postProfile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.ACES);
        AssetDatabase.AddObjectToAsset(tone, postProfile);
        var bloom = postProfile.Add<Bloom>(true);
        bloom.threshold.Override(1.05f);
        bloom.intensity.Override(0.24f);
        bloom.scatter.Override(0.50f);
        AssetDatabase.AddObjectToAsset(bloom, postProfile);
        var colorAdj = postProfile.Add<ColorAdjustments>(true);
        colorAdj.contrast.Override(5f);
        colorAdj.saturation.Override(7f);
        colorAdj.postExposure.Override(0.0f);
        AssetDatabase.AddObjectToAsset(colorAdj, postProfile);
        var vig = postProfile.Add<Vignette>(true);
        vig.intensity.Override(0.14f);
        vig.smoothness.Override(0.35f);
        AssetDatabase.AddObjectToAsset(vig, postProfile);
        EditorUtility.SetDirty(postProfile);

        EnsureFolder(Root + "/Resources/ShaderRefs");
        SaveShaderRef("CarLiveryMat", Shader.Find("RallyGame/RallyCarLivery"));
        SaveShaderRef("TrackSurfaceMat", trackShader);
        SaveShaderRef("StylizedPropMat", propShader);
        SaveShaderRef("FlagMat", Shader.Find("RallyGame/RallyFlag"));
        SaveShaderRef("SkyboxMat", skyShader);
        SaveShaderRef("WaterMat", waterShader);
        SaveShaderRef("FaceOvalMat", Shader.Find("RallyGame/RallyFaceOval"));
        SaveShaderRef("UnlitMat", Shader.Find("Universal Render Pipeline/Unlit"));
        SaveShaderRef("LitMat", Shader.Find("Universal Render Pipeline/Lit"));
        SaveShaderRef("ParticlesUnlitMat", Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        SaveShaderRef("SpritesDefaultMat", Shader.Find("Sprites/Default"));

        var cpMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/CarPaint.mat");
        if (cpMat != null && Shader.Find("RallyGame/RallyCarLivery") != null)
        {
            cpMat.shader = Shader.Find("RallyGame/RallyCarLivery");
            EditorUtility.SetDirty(cpMat);
        }

        string pmPath = MatDir + "/Slippery.asset";
        slippery = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(pmPath);
        if (slippery == null)
        {
            slippery = new PhysicsMaterial("Slippery");
            AssetDatabase.CreateAsset(slippery, pmPath);
        }
        slippery.dynamicFriction = 0.05f;
        slippery.staticFriction = 0.05f;
        slippery.bounciness = 0.15f;
        slippery.frictionCombine = PhysicsMaterialCombine.Minimum;
        slippery.bounceCombine = PhysicsMaterialCombine.Average;
        EditorUtility.SetDirty(slippery);
    }

    static Mesh BuildArmcoSegmentMesh()
    {
        string path = $"{GenDir}/ArmcoSegment.asset";
        var mb = new MeshBuilder();
        mb.AddBox(new Vector3(0f, 0.61f, 0f), new Vector3(0.16f, 0.54f, 5.8f));
        mb.AddBox(new Vector3(0.06f, 0.40f, -1.9f), new Vector3(0.14f, 0.90f, 0.16f));
        mb.AddBox(new Vector3(0.06f, 0.40f, 1.9f), new Vector3(0.14f, 0.90f, 0.16f));
        var mesh = mb.ToMesh("ArmcoSegment");
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // Valósághűbb hullámos lombkorona-mesh (egyszerű műanyag gömbök helyett!)
    static Mesh BuildOrganicCrownMesh()
    {
        string path = $"{GenDir}/OrganicLeafCrown.asset";
        var src = GameObject.CreatePrimitive(PrimitiveType.Sphere).GetComponent<MeshFilter>().sharedMesh;
        var mesh = Object.Instantiate(src);
        mesh.name = "OrganicLeafCrown";
        var v = mesh.vertices;
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = v[i].normalized;
            float n = 0.86f
                    + 0.16f * Mathf.Sin(p.x * 5.2f + p.z * 3.1f)
                    + 0.11f * Mathf.Cos(p.y * 6.4f - p.x * 4.3f)
                    + 0.08f * Mathf.Sin(p.z * 7.8f + p.y * 2.7f);
            v[i] = p * (0.5f * n);
        }
        mesh.vertices = v;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // Valósághűbb fenyő-ág réteg hullámos szegéllyel
    static Mesh BuildOrganicPineMesh()
    {
        string path = $"{GenDir}/OrganicPineTier.asset";
        var mb = new MeshBuilder();
        const int sides = 18;
        Vector3 apex = new Vector3(0f, 1.0f, 0f);
        for (int i = 0; i < sides; i++)
        {
            float a0 = i / (float)sides * Mathf.PI * 2f;
            float a1 = (i + 1) / (float)sides * Mathf.PI * 2f;
            float r0 = 0.50f * (1f + 0.16f * Mathf.Sin(i * 3.0f));
            float r1 = 0.50f * (1f + 0.16f * Mathf.Sin((i + 1) * 3.0f));
            float y0 = -0.08f * (i % 2);
            float y1 = -0.08f * ((i + 1) % 2);
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0);
            Vector3 p1 = new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
            mb.AddTri(p1, apex, p0);
            mb.AddTri(Vector3.zero, p0, p1);
        }
        var mesh = mb.ToMesh("OrganicPineTier");
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // Laposra csiszolt, szögletes szikla-mesh tiszta triplanáris UV-val (a normal-mappolt repedések tökéletesen élesek rajta!)
    static Mesh BuildBoulderMesh()
    {
        string path = $"{GenDir}/CrackedBoulder.asset";
        var src = GameObject.CreatePrimitive(PrimitiveType.Sphere).GetComponent<MeshFilter>().sharedMesh;
        var srcV = src.vertices;
        var srcT = src.triangles;
        var v = new Vector3[srcV.Length];
        for (int i = 0; i < srcV.Length; i++)
        {
            Vector3 p = srcV[i].normalized;
            float n = 0.88f + 0.14f * Mathf.Sin(p.x * 3.8f + p.z * 2.5f) + 0.09f * Mathf.Cos(p.y * 4.5f - p.x * 3.2f);
            p *= 0.5f * n;
            if (p.y < -0.26f) p.y = -0.26f;
            v[i] = p;
        }
        var mb = new MeshBuilder();
        for (int t = 0; t < srcT.Length; t += 3)
        {
            Vector3 a = v[srcT[t]], b = v[srcT[t + 1]], c = v[srcT[t + 2]];
            Vector3 fn = Vector3.Cross(b - a, c - a).normalized;
            Vector2 ProjectTriplanar(Vector3 p)
            {
                float ax = Mathf.Abs(fn.x), ay = Mathf.Abs(fn.y), az = Mathf.Abs(fn.z);
                if (ay >= ax && ay >= az) return new Vector2(p.x, p.z) * 1.45f + Vector2.one * 0.5f;
                if (ax >= az) return new Vector2(p.z, p.y) * 1.45f + Vector2.one * 0.5f;
                return new Vector2(p.x, p.y) * 1.45f + Vector2.one * 0.5f;
            }
            mb.AddTriUV(a, b, c, ProjectTriplanar(a), ProjectTriplanar(b), ProjectTriplanar(c));
        }
        var mesh = mb.ToMesh("CrackedBoulder");
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // Tiszta 6-oldalú kristály / bazalt tüske-piramis éles élekkel a Fresnel rim light számára!
    static Mesh BuildCrystalSpikeMesh()
    {
        string path = $"{GenDir}/CrystalSpike.asset";
        var mb = new MeshBuilder();
        const int sides = 6;
        Vector3 apex = new Vector3(0f, 1.0f, 0f);
        Vector3 baseCenter = new Vector3(0f, -0.08f, 0f);
        for (int i = 0; i < sides; i++)
        {
            float a0 = i / (float)sides * Mathf.PI * 2f;
            float a1 = (i + 1) / (float)sides * Mathf.PI * 2f;
            float r = 0.28f;
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * r, -0.08f, Mathf.Sin(a0) * r);
            Vector3 p1 = new Vector3(Mathf.Cos(a1) * r, -0.08f, Mathf.Sin(a1) * r);
            mb.AddTriUV(p0, apex, p1, new Vector2(0, 0), new Vector2(0.5f, 1), new Vector2(1, 0));
            mb.AddTriUV(baseCenter, p0, p1, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1, 0));
        }
        var mesh = mb.ToMesh("CrystalSpike");
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // Finoman felosztott lobogó zászló mesh szél-animációhoz és hátulról átvilágított lágy árnyékhoz!
    static Mesh BuildWavingFlagMesh()
    {
        string path = $"{GenDir}/WavingFlag.asset";
        const int nx = 18, ny = 8;
        var v = new Vector3[(nx + 1) * (ny + 1)];
        var uv = new Vector2[(nx + 1) * (ny + 1)];
        var tri = new List<int>(nx * ny * 6);
        for (int y = 0; y <= ny; y++)
        {
            float ty = y / (float)ny;
            for (int x = 0; x <= nx; x++)
            {
                float tx = x / (float)nx;
                int i = y * (nx + 1) + x;
                v[i] = new Vector3(tx * 2.4f, (ty - 0.5f) * 1.35f, 0f);
                uv[i] = new Vector2(tx, ty);
            }
        }
        for (int y = 0; y < ny; y++)
        {
            for (int x = 0; x < nx; x++)
            {
                int i0 = y * (nx + 1) + x, i1 = i0 + 1, i2 = i0 + (nx + 1), i3 = i2 + 1;
                tri.Add(i0); tri.Add(i2); tri.Add(i1);
                tri.Add(i1); tri.Add(i2); tri.Add(i3);
            }
        }
        var mesh = new Mesh { name = "WavingFlag" };
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static GameObject BuildCarPrefab()
    {
        var car = new GameObject("RallyCar");
        var rb = car.AddComponent<Rigidbody>();
        rb.mass = 1200f;
        rb.linearDamping = 0f;
        rb.angularDamping = 0.8f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        var box = car.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.86f, 0f);
        box.size = new Vector3(1.84f, 0.68f, 3.95f);
        box.sharedMaterial = slippery;

        var chassis = new GameObject("ChassisPivot");
        chassis.transform.SetParent(car.transform, false);

        string[] names = { "FL", "FR", "RL", "RR" };
        Vector3[] pos =
        {
            new Vector3(-0.92f, 0.55f, 1.35f), new Vector3(0.92f, 0.55f, 1.35f),
            new Vector3(-0.92f, 0.55f, -1.32f), new Vector3(0.92f, 0.55f, -1.32f),
        };
        var points = new Transform[4];
        var visuals = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            var wp = new GameObject("WheelPoint_" + names[i]).transform;
            wp.SetParent(car.transform, false);
            wp.localPosition = pos[i];
            points[i] = wp;

            var vis = new GameObject("Wheel_" + names[i]).transform;
            vis.SetParent(car.transform, false);
            vis.localPosition = pos[i] - new Vector3(0, 0.4f, 0);
            visuals[i] = vis;
        }

        var cc = car.AddComponent<CarController>();
        cc.wheelPoints = points;
        cc.wheelVisuals = visuals;
        car.AddComponent<RaceCar>();
        car.AddComponent<CarEffects>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(car, PrefabPath);
        Object.DestroyImmediate(car);
        return prefab;
    }

    // ---------------- Garázs & Főmenü ----------------

    static string BuildMenuScene(GameObject carPrefab)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "GarageFloor";
        floor.transform.position = Vector3.zero;
        floor.transform.localScale = new Vector3(14f, 1f, 14f);
        floor.GetComponent<MeshRenderer>().sharedMaterial = mGarageFloor;

        var bay = new GameObject("ParkingBay");
        Prim(PrimitiveType.Cube, "BayFront", bay.transform, new Vector3(-1.1f, 0.01f, 2.95f), new Vector3(6.6f, 0.02f, 0.14f), mLine, false);
        Prim(PrimitiveType.Cube, "BayBack", bay.transform, new Vector3(-1.1f, 0.01f, -2.95f), new Vector3(6.6f, 0.02f, 0.14f), mLine, false);
        Prim(PrimitiveType.Cube, "BayLeft", bay.transform, new Vector3(-4.35f, 0.01f, 0f), new Vector3(0.14f, 0.02f, 6.0f), mLine, false);
        Prim(PrimitiveType.Cube, "BayRight", bay.transform, new Vector3(2.15f, 0.01f, 0f), new Vector3(0.14f, 0.02f, 6.0f), mLine, false);

        var backWall = Prim(PrimitiveType.Cube, "GarageBackWall", null, new Vector3(0f, 4.2f, 10f), new Vector3(64f, 8.4f, 0.6f), mPitBuilding, false);
        backWall.GetComponent<MeshRenderer>().sharedMaterial = mPitBuilding;
        Prim(PrimitiveType.Cube, "GarageWallR", null, new Vector3(20f, 4.2f, 0f), new Vector3(0.6f, 8.4f, 44f), mPitBuilding, false);
        Prim(PrimitiveType.Cube, "GarageWallL", null, new Vector3(-20f, 4.2f, 0f), new Vector3(0.6f, 8.4f, 44f), mPitBuilding, false);
        Prim(PrimitiveType.Cube, "GarageRoof", null, new Vector3(0f, 8.6f, 0f), new Vector3(44f, 0.5f, 44f), mGantry, false);

        // Stúdió mennyezeti rácsos gerendák, világító LED-panelek és gumitornyok a valósághű garázs-hangulatért
        for (int tx = -12; tx <= 12; tx += 8)
        {
            Prim(PrimitiveType.Cube, $"CeilingTruss_{tx}", null, new Vector3(tx, 7.9f, 0f), new Vector3(0.35f, 0.7f, 38f), mSteelTruss, false);
            Prim(PrimitiveType.Cube, $"LedPanel_{tx}", null, new Vector3(tx + 2.5f, 8.15f, -1.0f), new Vector3(1.1f, 0.10f, 8.5f), mLightGlow, false);
        }
        foreach (float sideX in new[] { -6.5f, 5.2f })
        {
            for (int t = 0; t < 4; t++)
                Prim(PrimitiveType.Cylinder, $"BayTires_{sideX}_{t}", null, new Vector3(sideX, 0.22f + t * 0.42f, 3.6f), new Vector3(0.95f, 0.21f, 0.95f), (t % 2 == 0) ? mTireStack : mBarRed, false);
            Prim(PrimitiveType.Cube, $"ToolCabinet_{sideX}", null, new Vector3(sideX * 1.15f, 0.72f, 7.2f), new Vector3(1.8f, 1.44f, 0.85f), mBarRed, false);
            Prim(PrimitiveType.Cylinder, $"ChromeRustDrum_{sideX}", null, new Vector3(sideX * 0.78f, 0.56f, 2.5f), new Vector3(0.68f, 0.56f, 0.68f), mChromeRust, false);
        }

        // Valós idejű ReflectionProbe a garázsban (tiszta tükörképek az autó fényezésén és ablakán!)
        var probeGo = new GameObject("GarageReflectionProbe");
        probeGo.transform.position = new Vector3(-0.25f, 2.2f, 0f);
        var rp = probeGo.AddComponent<ReflectionProbe>();
        rp.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        rp.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.EveryFrame;
        rp.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        rp.size = new Vector3(48f, 16f, 48f);
        rp.resolution = 256;
        rp.intensity = 1.1f;

        var car = (GameObject)PrefabUtility.InstantiatePrefab(carPrefab);
        car.name = "ShowCar";
        car.transform.position = new Vector3(-0.25f, 0.27f, 0f);
        car.transform.rotation = Quaternion.Euler(0, 208, 0);
        car.GetComponent<Rigidbody>().isKinematic = true;
        car.GetComponent<CarController>().enabled = false;
        var fx = car.GetComponent<CarEffects>();
        if (fx) fx.enabled = false;

        var driverAnchor = new GameObject("DriverStandAnchor").transform;
        driverAnchor.position = new Vector3(-2.75f, 0.0f, -1.55f);
        driverAnchor.rotation = Quaternion.Euler(0f, 180f, 0f);

        var cam = Camera.main;
        cam.transform.position = new Vector3(-3.0f, 2.3f, -7.8f);
        cam.transform.LookAt(new Vector3(-1.8f, 0.85f, 0f));
        cam.fieldOfView = 45f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.19f, 0.24f);
        EnablePostProcessingOnCam(cam);
        var garRefl = cam.GetComponent<PlanarReflection>() ?? cam.gameObject.AddComponent<PlanarReflection>();
        garRefl.useFixedPlane = true;
        garRefl.fixedPlaneY = 0f;
        SetupLightAndPostFx(true, BiomeType.Forest);

        var spotGo = new GameObject("GarageSpotLight");
        var spot = spotGo.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.transform.position = new Vector3(1.5f, 6.2f, -4.8f);
        spot.transform.LookAt(new Vector3(0.0f, 0.6f, 0f));
        spot.spotAngle = 72f;
        spot.range = 28f;
        spot.intensity = 18f;
        spot.color = new Color(1f, 0.96f, 0.90f);

        var fillGo = new GameObject("GarageFillLight");
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Point;
        fill.transform.position = new Vector3(-4.5f, 4.2f, -3.5f);
        fill.range = 26f;
        fill.intensity = 8.5f;
        fill.color = new Color(0.84f, 0.90f, 1.0f);

        var menu = new GameObject("MainMenu").AddComponent<MainMenu>();
        menu.showCar = car.transform;
        menu.driverStandAnchor = driverAnchor;

        string path = SceneDir + "/Menu.unity";
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    // ---------------- Pálya Építő ----------------

    static string BuildTrackScene(TrackLayouts.Layout layout, GameObject carPrefab)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        string key = layout.sceneName;

        var ctrl = new Vector3[layout.points.Length];
        for (int i = 0; i < ctrl.Length; i++) ctrl[i] = new Vector3(layout.points[i].x, 0, layout.points[i].y);
        var s = SampleLoop(ctrl, 2f);
        int n = s.Count;
        {
            int best = 0; float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float d = (s[i] - layout.startPoint).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            var rot = new List<Vector3>(n);
            for (int i = 0; i < n; i++) rot.Add(s[(best + i) % n]);
            s = rot;
        }
        var pts = s.ToArray();
        ComputeFrames(pts, out var tan, out var right, out var curv);
        float half = layout.width * 0.5f;

        bool[] reserved = new bool[n];
        for (int i = 0; i < 42; i++) { reserved[i] = true; reserved[n - 1 - i] = true; }
        // Tata belvárosi Kossuth tér északi tengelyét is tartjuk épen speciális elemektől
        if (layout.biome == BiomeType.TataCity)
            MarkRange(reserved, 0, Mathf.RoundToInt(n * 0.22f));

        int bStart = -1, bEnd = -1, bMid = -1;
        if (layout.hasBridge)
        {
            float minF = layout.biome == BiomeType.TataCity ? 0.24f : 0.14f;
            float maxF = layout.biome == BiomeType.TataCity ? 0.42f : 0.34f;
            bMid = FindStraightCenter(curv, n, minF, maxF, 12, reserved);
            bStart = bMid - 12; bEnd = bMid + 12;
            StraightenSegmentXZ(pts, bStart, bEnd);
            MarkRange(reserved, bStart - 16, bEnd + 16);
        }

        int tStart = -1, tEnd = -1, tMid = -1;
        if (layout.hasTunnel)
        {
            tMid = FindStraightCenter(curv, n, 0.44f, 0.65f, 12, reserved);
            tStart = tMid - 12; tEnd = tMid + 12;
            StraightenSegmentXZ(pts, tStart, tEnd);
            MarkRange(reserved, tStart - 16, tEnd + 16);
        }

        int lStart = -1, lEnd = -1, lMid = -1, rampLip = -1, landStart = -1;
        if (layout.hasLakeJump)
        {
            lMid = FindStraightCenter(curv, n, 0.66f, 0.86f, 22, reserved);
            lStart = lMid - 20; lEnd = lMid + 20;
            rampLip = lStart + 14;
            landStart = lStart + 26;
            StraightenSegmentXZ(pts, lStart, lEnd);
            MarkRange(reserved, lStart - 20, lEnd + 20);
        }

        bool[] bridgeMask = new bool[n];
        bool[] tunnelMask = new bool[n];
        bool[] lakeAreaMask = new bool[n];

        if (bMid >= 0) for (int i = bStart; i <= bEnd; i++) bridgeMask[i] = true;
        if (tMid >= 0) for (int i = tStart; i <= tEnd; i++) tunnelMask[i] = true;
        if (lMid >= 0) for (int i = lStart; i <= lEnd; i++) lakeAreaMask[i] = true;

        ComputeFrames(pts, out tan, out right, out curv);

        // 3. Domborzat magasságok + Híd + Alagút + Tó-ugrató profil
        float ph = layout.seed * 0.37f;
        for (int i = 0; i < n; i++)
        {
            float f = (float)i / n;
            float w = (layout.biome == BiomeType.TataCity && (f < 0.22f || f > 0.92f))
                ? 0f // Kossuth tér történelmi piactere szép sík terepen fekszik!
                : Mathf.Clamp01((Mathf.Min(f, 1f - f) - 0.03f) / 0.05f);
            float h = 0.6f * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * (2f * f + ph)))
                    + 0.4f * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * (3f * f + ph * 1.7f)));
            pts[i].y = layout.hillHeight * h * w;
        }

        if (bMid >= 0)
        {
            float baseB = (pts[bStart].y + pts[bEnd].y) * 0.5f;
            for (int i = bStart; i <= bEnd; i++)
            {
                float t = (i - bStart) / (float)(bEnd - bStart);
                float blend = Mathf.Max(0f, Mathf.Sin(t * Mathf.PI));
                pts[i].y = Mathf.Lerp(pts[i].y, baseB, 0.7f) + 3.6f * Mathf.Pow(blend, 0.65f);
            }
        }

        if (tMid >= 0)
        {
            float baseT = (pts[tStart].y + pts[tEnd].y) * 0.5f;
            for (int i = tStart; i <= tEnd; i++)
                pts[i].y = Mathf.Lerp(pts[i].y, baseT, Smooth(Mathf.Sin(Mathf.Max(0f, (i - tStart) / (float)(tEnd - tStart)) * Mathf.PI)));
        }

        float lakeBaseY = 0f, waterSurfaceY = 0f;
        if (lMid >= 0)
        {
            lakeBaseY = Mathf.Max(0.4f, (pts[lStart].y + pts[lEnd].y) * 0.5f);
            waterSurfaceY = lakeBaseY - 0.10f;
            for (int i = lStart - 5; i <= lEnd + 5; i++)
            {
                int wi = (i + n) % n;
                if (i <= lStart) pts[wi].y = Mathf.Lerp(pts[wi].y, lakeBaseY, Smooth((i - (lStart - 5)) / 5f));
                else if (i <= rampLip)
                {
                    // Hosszabb, laposabb (kb. 5.5°-os) rámpa, hogy nagy sebességnél is előre ugrasson át a tó felett!
                    float u = (i - lStart) / (float)(rampLip - lStart);
                    pts[wi].y = lakeBaseY + 1.75f * Smooth(u);
                }
                else if (i < landStart)
                {
                    float u = (i - rampLip) / (float)(landStart - rampLip);
                    pts[wi].y = Mathf.Lerp(lakeBaseY - 1.2f, lakeBaseY + 0.35f, u);
                }
                else if (i <= lEnd)
                {
                    float u = (i - landStart) / (float)(lEnd - landStart);
                    pts[wi].y = Mathf.Lerp(lakeBaseY + 0.35f, lakeBaseY, Smooth(u));
                }
                else pts[wi].y = Mathf.Lerp(lakeBaseY, pts[wi].y, Smooth((i - lEnd) / 5f));
            }
        }

        var jumps = new List<int>();
        for (int count = 0; count < layout.jumpCount; count++)
        {
            int best = -1; float bestScore = float.MaxValue;
            for (int c = 45; c < n - 45; c++)
            {
                if (reserved[c]) continue;
                bool ok = true;
                for (int k = -20; k <= 12; k++) if (reserved[(c + k + n) % n]) { ok = false; break; }
                foreach (int o in jumps)
                {
                    int d = Mathf.Abs(o - c); d = Mathf.Min(d, n - d);
                    if (d < 60) ok = false;
                }
                if (!ok) continue;
                float score = 0f;
                for (int k = -18; k <= 10; k++) score += curv[(c + k + n) % n];
                if (score < bestScore) { bestScore = score; best = c; }
            }
            if (best >= 0) jumps.Add(best);
        }
        foreach (int c in jumps)
        {
            // Lágyabb, laposabb ívű bukkanók (nem dob fel függőlegesen, szépen előre repül!)
            for (int k = -18; k <= 8; k++)
            {
                int i = (c + k + n) % n;
                float add = k <= 0 ? layout.jumpHeight * Smooth((k + 18) / 18f) : layout.jumpHeight * Smooth(1f - k / 8f);
                pts[i].y += add;
            }
        }

        // Égi pálya felemelése a felhők közé (140m magasságba!)
        if (layout.biome == BiomeType.SkyCloud)
        {
            for (int i = 0; i < n; i++) pts[i].y += 140f;
        }

        var root = new GameObject("Track (" + layout.name + ")");

        // 5. Lelátók és boxépület pozícióinak előkészítése, hogy a domborzat pontosan sík placcot vágjon nekik!
        bool IsPadClear(Vector3 cand, int centerIdx)
        {
            for (int i = 0; i < n; i += 2)
            {
                int di = Mathf.Abs(i - centerIdx);
                di = Mathf.Min(di, n - di);
                if (di < 18) continue;
                if (Sq(pts[i].x - cand.x, pts[i].z - cand.z) < (half + 18f) * (half + 18f))
                    return false;
            }
            return true;
        }

        var grandstandSpots = new List<(Vector3 pos, Quaternion rot, float groundY)>();
        if (layout.biome == BiomeType.Stadium)
        {
            for (int k = 0; k < 10; k++)
            {
                int idx = (k * (n / 10) + 18) % n;
                if (bridgeMask[idx] || tunnelMask[idx] || lakeAreaMask[idx]) continue;
                float side = (k % 2 == 0) ? 1f : -1f;
                Vector3 gp = pts[idx] + right[idx] * side * (half + 14.5f);
                gp.y = pts[idx].y - 0.10f;
                grandstandSpots.Add((gp, Quaternion.LookRotation(-right[idx] * side), gp.y));
            }
        }
        else
        {
            if (layout.biome != BiomeType.TataCity && layout.biome != BiomeType.SkyCloud)
            {
                Vector3 gp0 = pts[8] + right[8] * (half + 12.2f);
                gp0.y = pts[8].y - 0.10f;
                grandstandSpots.Add((gp0, Quaternion.LookRotation(-right[8]), gp0.y));
            }
            foreach (float gsFrac in new[] { 0.36f, 0.74f })
            {
                int baseGi = Mathf.Clamp(Mathf.RoundToInt(n * gsFrac), 18, n - 18);
                int chosenGi = -1;
                float chosenSide = 1f;
                foreach (int off in new[] { 0, 28, -28, 45, -45 })
                {
                    int gi = (baseGi + off + n) % n;
                    if (gi < 18 || gi > n - 18) continue;
                    if (bridgeMask[gi] || tunnelMask[gi] || lakeAreaMask[gi]) continue;
                    if (layout.biome == BiomeType.TataCity && gi < Mathf.RoundToInt(n * 0.24f)) continue;
                    foreach (float sideCand in new[] { 1f, -1f })
                    {
                        Vector3 cand = pts[gi] + right[gi] * sideCand * (half + 12.0f);
                        bool farFromOthers = true;
                        foreach (var ex in grandstandSpots)
                            if (Sq(ex.pos.x - cand.x, ex.pos.z - cand.z) < 42f * 42f) { farFromOthers = false; break; }
                        if (farFromOthers && (layout.biome == BiomeType.SkyCloud || IsPadClear(cand, gi)))
                        {
                            chosenGi = gi;
                            chosenSide = sideCand;
                            break;
                        }
                    }
                    if (chosenGi >= 0) break;
                }
                if (chosenGi < 0)
                {
                    chosenGi = baseGi;
                    if (bridgeMask[chosenGi] || tunnelMask[chosenGi] || lakeAreaMask[chosenGi]) chosenGi = (chosenGi + 28) % n;
                }
                Vector3 gsPos = pts[chosenGi] + right[chosenGi] * chosenSide * (half + 12.0f);
                gsPos.y = pts[chosenGi].y - 0.10f;
                grandstandSpots.Add((gsPos, Quaternion.LookRotation(-right[chosenGi] * chosenSide), gsPos.y));
            }
        }

        bool hasPitPad = layout.biome != BiomeType.TataCity && layout.biome != BiomeType.SkyCloud;
        Vector3 pitPadPos = pts[n - 10] - right[n - 10] * (half + 12f);
        pitPadPos.y = pts[n - 10].y - 0.10f;
        Quaternion pitPadRot = Quaternion.LookRotation(tan[n - 10]);

        // 6. Domborzat építése (sivatag, városi park vagy zöld dombvidék)
        Bounds b = new Bounds(pts[0], Vector3.zero);
        foreach (var p in pts) b.Encapsulate(p);
        float margin = 210f;
        float minX = b.min.x - margin, maxX = b.max.x + margin;
        float minZ = b.min.z - margin, maxZ = b.max.z + margin;

        float SampleTerrainHeight(float wx, float wz)
        {
            int bestIdx = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < n; i += 2)
            {
                float d = Sq(pts[i].x - wx, pts[i].z - wz);
                if (d < bestDist) { bestDist = d; bestIdx = i; }
            }
            float distM = Mathf.Sqrt(bestDist);
            float roadY = pts[bestIdx].y;

            float ComputeBaseHeight()
            {
                // Tata – Kossuth tér városi piactere szép sík park
                if (layout.biome == BiomeType.TataCity && wx > -160f && wx < 360f && wz > -120f && wz < 210f)
                    return -0.14f;

                float hillAmp = layout.biome == BiomeType.Harbour ? 0.5f
                    : (layout.biome == BiomeType.Stadium ? 3.5f
                    : (layout.biome == BiomeType.TataCity ? 18f
                    : (layout.biome == BiomeType.SnowyAlps ? 42f
                    : (layout.biome == BiomeType.Quarry ? 36f : 28f))));
                float hill = (Mathf.Sin(wx * 0.011f + layout.seed) * Mathf.Cos(wz * 0.010f - layout.seed) * 0.5f + 0.5f) * hillAmp
                           + (Mathf.Sin((wx + wz) * 0.022f) * 0.5f + 0.5f) * (layout.biome == BiomeType.Harbour || layout.biome == BiomeType.Stadium ? 1.0f : 9f);
                if (layout.biome == BiomeType.Quarry) hill = Mathf.Floor(hill / 4.5f) * 4.5f + (hill % 4.5f) * 0.28f;

                if (bMid >= 0 && bestIdx >= bStart - 2 && bestIdx <= bEnd + 2 && distM < 45f)
                {
                    float gorgeFloor = roadY - 8.2f;
                    float edge = Smooth(Mathf.Clamp01((distM - 10f) / 30f));
                    float bridgeAlong = Mathf.Min(bestIdx - (bStart - 2), (bEnd + 2) - bestIdx);
                    float endFeather = Smooth(Mathf.Clamp01(bridgeAlong / 4f));
                    return Mathf.Lerp(roadY - 0.92f, Mathf.Lerp(gorgeFloor, hill + 2.5f, edge), endFeather);
                }

                if (tMid >= 0 && bestIdx >= tStart - 3 && bestIdx <= tEnd + 3)
                {
                    float tunClear = half + 9.5f;
                    if (distM < tunClear) return roadY - 0.92f;
                    if (bestIdx >= tStart && bestIdx <= tEnd)
                    {
                        float wallRamp = Smooth(Mathf.Clamp01((distM - tunClear) / 13f));
                        return roadY + 15.5f * wallRamp + hill * 0.25f;
                    }
                }

                if (lMid >= 0 && bestIdx >= rampLip && bestIdx <= landStart && distM < 34f)
                {
                    float fade = Smooth(Mathf.Clamp01((distM - 22f) / 12f));
                    return Mathf.Lerp(lakeBaseY - 2.6f, hill + 2.0f, fade);
                }

                if (layout.biome == BiomeType.Harbour)
                {
                    bool inQuay = wx > b.min.x - 18f && wx < b.max.x + 18f && wz > b.min.z - 18f && wz < b.max.z + 18f;
                    float quayEdge = Smooth(Mathf.Clamp01((distM - (half + 26f)) / 12f));
                    return inQuay ? Mathf.Lerp(roadY - 0.85f, 0.2f, quayEdge) : -2.6f;
                }
                if (layout.biome == BiomeType.Stadium)
                {
                    float bowlDist = Mathf.Max(0f, distM - (half + 32f));
                    return Mathf.Lerp(roadY - 0.85f, Mathf.Min(22f, bowlDist * 0.26f), Smooth(Mathf.Clamp01(bowlDist / 65f)));
                }
                if (layout.biome == BiomeType.Lakeside)
                {
                    float roadBlendL = Smooth(Mathf.Clamp01((distM - (half + 5.0f)) / 24f));
                    float coast = hill - 8f;
                    return Mathf.Lerp(Mathf.Max(-1.4f, roadY - 0.88f), coast, roadBlendL);
                }

                // A terep mindig biztonságosan az útpálya (-0.92m) alatt halad, így sehol nem lóghat át a föld a pályán vagy hídvégeken!
                float roadBlend = Smooth(Mathf.Clamp01((distM - (half + 4.8f)) / 24f));
                float flatBase = Mathf.Max(-2.0f, roadY - 0.92f);
                return Mathf.Lerp(flatBase, hill + 2.5f, roadBlend);
            }

            float rawH = ComputeBaseHeight();
            if (layout.biome != BiomeType.SkyCloud && distM > half + 5.2f && !(bridgeMask[bestIdx] || tunnelMask[bestIdx] || lakeAreaMask[bestIdx]))
            {
                float shoulderFade = Smooth(Mathf.Clamp01((distM - (half + 5.2f)) / 2.6f));
                float padBlendMax = 0f;
                float padTargetY = rawH;

                void AccumulateBoxPad(Vector3 padPos, Quaternion padRot, float padY, float halfW, float backZ, float frontZ)
                {
                    Vector3 rel = Quaternion.Inverse(padRot) * new Vector3(wx - padPos.x, 0f, wz - padPos.z);
                    float dx = Mathf.Max(0f, Mathf.Abs(rel.x) - halfW);
                    float dz = rel.z < -backZ ? (-backZ - rel.z) : (rel.z > frontZ ? (rel.z - frontZ) : 0f);
                    float boxDist = Mathf.Sqrt(dx * dx + dz * dz);
                    float w = (1f - Smooth(Mathf.Clamp01(boxDist / 13f))) * shoulderFade;
                    if (w > padBlendMax)
                    {
                        padBlendMax = w;
                        padTargetY = padY - 0.06f;
                    }
                }

                foreach (var gs in grandstandSpots)
                    AccumulateBoxPad(gs.pos, gs.rot, gs.groundY, 14.5f, 5.5f, 4.2f);
                if (hasPitPad)
                    AccumulateBoxPad(pitPadPos, pitPadRot, pitPadPos.y, 6.0f, 18.5f, 18.5f);

                if (padBlendMax > 0f)
                    rawH = Mathf.Lerp(rawH, padTargetY, padBlendMax);
            }
            return rawH;
        }

        Material terrainMat = GetTerrainMaterial(layout.biome);

        if (layout.biome != BiomeType.SkyCloud)
        {
            const int gx = 240, gz = 240;
            var tVerts = new Vector3[(gx + 1) * (gz + 1)];
            var tUv = new Vector2[(gx + 1) * (gz + 1)];
            var tTris = new List<int>(gx * gz * 6);
            for (int z = 0; z <= gz; z++)
            {
                float tz = z / (float)gz;
                float wz = Mathf.Lerp(minZ, maxZ, tz);
                for (int x = 0; x <= gx; x++)
                {
                    float tx = x / (float)gx;
                    float wx = Mathf.Lerp(minX, maxX, tx);
                    int idx = z * (gx + 1) + x;
                    tVerts[idx] = new Vector3(wx, SampleTerrainHeight(wx, wz), wz);
                    tUv[idx] = new Vector2(tx, tz);
                }
            }
            for (int z = 0; z < gz; z++)
            {
                for (int x = 0; x < gx; x++)
                {
                    int i0 = z * (gx + 1) + x, i1 = i0 + 1, i2 = i0 + (gx + 1), i3 = i2 + 1;
                    tTris.Add(i0); tTris.Add(i2); tTris.Add(i1);
                    tTris.Add(i1); tTris.Add(i2); tTris.Add(i3);
                }
            }
            var tMesh = new Mesh { name = key + "_Terrain", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            tMesh.SetVertices(tVerts); tMesh.SetUVs(0, tUv); tMesh.SetTriangles(tTris, 0);
            tMesh.RecalculateNormals(); tMesh.RecalculateBounds();
            string tPath = $"{GenDir}/{key}_Terrain.asset";
            AssetDatabase.DeleteAsset(tPath);
            AssetDatabase.CreateAsset(tMesh, tPath);
            var tGo = new GameObject("TerrainHills");
            tGo.transform.SetParent(root.transform, false);
            tGo.AddComponent<MeshFilter>().sharedMesh = tMesh;
            tGo.AddComponent<MeshRenderer>().sharedMaterial = terrainMat;
            tGo.AddComponent<MeshCollider>().sharedMesh = tMesh;
            tGo.isStatic = true;
        }

        // 6. Útfelület (Aszfalt, Murva, Térkő/Kossuth tér díszburkolat, Híd)
        var asphalt = new MeshBuilder();
        var gravel = new MeshBuilder();
        var cobble = new MeshBuilder();
        var bridgeSurf = new MeshBuilder();
        float dist = 0f;
        Vector3 lift = Vector3.up * 0.03f;
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            float d2 = dist + Vector3.Distance(pts[i], pts[j]);
            if (lMid >= 0 && i >= rampLip && i < landStart) { dist = d2; continue; }

            float frac = (float)i / n;
            MeshBuilder mb = bridgeMask[i]
                ? bridgeSurf
                : (IsInRanges(frac, layout.cobbleRanges)
                    ? cobble
                    : (IsInRanges(frac, layout.gravelRanges) ? gravel : asphalt));
            float wMul = (lMid >= 0 && i >= landStart && i <= landStart + 5) ? 1.18f : 1f;
            mb.AddQuadUV(pts[i] - right[i] * half * wMul + lift, pts[j] - right[j] * half * wMul + lift,
                         pts[i] + right[i] * half * wMul + lift, pts[j] + right[j] * half * wMul + lift, dist / layout.width, d2 / layout.width);
            dist = d2;
        }
        Surface(MakeMeshObject(key + "_RoadAsphalt", asphalt, mAsphalt, root.transform, true), "Aszfalt", 1.0f, false);
        Surface(MakeMeshObject(key + "_RoadDirt", gravel, mGravel, root.transform, true), "Murva", 0.84f, true);
        if (layout.cobbleRanges != null && layout.cobbleRanges.Length > 0)
            Surface(MakeMeshObject(key + "_RoadCobble", cobble, mCobble, root.transform, true), "Díszburkolat", 0.96f, false);
        if (bMid >= 0)
            Surface(MakeMeshObject(key + "_RoadBridge", bridgeSurf, mBridgeDeck, root.transform, true), "Híd", 0.98f, false);

        if (bMid >= 0) BuildBridge(root.transform, key, pts, right, tan, bStart, bEnd, half, layout.biome != BiomeType.SkyCloud);
        if (tMid >= 0) BuildTunnel(root.transform, key, pts, right, tan, tStart, tEnd, half, terrainMat);
        if (lMid >= 0) BuildLakeJump(root.transform, key, pts, right, tan, lStart, rampLip, landStart, lEnd, half, lakeBaseY, waterSurfaceY);

        // Égi pálya alátámasztó acélszerkezete (lentről látható lebegő úttest!)
        if (layout.biome == BiomeType.SkyCloud)
        {
            var skyUnder = new MeshBuilder();
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                if (bridgeMask[i]) continue;
                Vector3 u0 = pts[i], u1 = pts[j];
                Vector3 r0 = right[i] * (half + 0.35f), r1 = right[j] * (half + 0.35f);
                Vector3 drop = Vector3.down * 1.1f;
                skyUnder.AddQuadDouble(u0 - r0 + drop, u1 - r1 + drop, u0 + r0 + drop, u1 + r1 + drop);
                skyUnder.AddQuadUV(u0 - r0, u1 - r1, u0 - r0 + drop, u1 - r1 + drop, i * 0.25f, (i + 1) * 0.25f);
                skyUnder.AddQuadUV(u0 + r0 + drop, u1 + r1 + drop, u0 + r0, u1 + r1, i * 0.25f, (i + 1) * 0.25f);
            }
            MakeMeshObject(key + "_SkyDeckUnder", skyUnder, mSkyUnderDeck, root.transform, false);
        }

        // 10. Rázókövek, útrézsű, kitörhető korlátok & közvilágítás / lelátó
        var kerbs = new MeshBuilder();
        var skirts = new MeshBuilder();
        var signsRoot = new GameObject("CornerSigns").transform;
        signsRoot.SetParent(root.transform, false);
        var railsRoot = new GameObject("BreakableGuardrails").transform;
        railsRoot.SetParent(root.transform, false);

        bool isSky = layout.biome == BiomeType.SkyCloud;
        float kDist = 0f;
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            float segLen = Vector3.Distance(pts[i], pts[j]);
            float kd2 = kDist + segLen;
            bool skipDecor = bridgeMask[i] || tunnelMask[i] || lakeAreaMask[i];

            if (!skipDecor)
            {
                bool inCorner = isSky || curv[i] > 0.006f;
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 ai = pts[i] + right[i] * side * half, aj = pts[j] + right[j] * side * half;
                    Vector3 ri = right[i] * side, rj = right[j] * side;
                    if (inCorner)
                    {
                        kerbs.AddQuadUV(ai + Vector3.up * 0.04f, aj + Vector3.up * 0.04f,
                                        ai + ri * (isSky ? 0.85f : 1.35f) + Vector3.up * (isSky ? 0.06f : 0.14f),
                                        aj + rj * (isSky ? 0.85f : 1.35f) + Vector3.up * (isSky ? 0.06f : 0.14f),
                                        kDist * 0.35f, kd2 * 0.35f);
                    }
                    if (!isSky) AddSkirt(skirts, ai, aj, ri, rj);
                }

                // Égi pályán nyitott a szél, hogy ki lehessen esni róla vagy lelökni a másikat!
                if (!isSky && i % 3 == 0 && (curv[i] > 0.0065f || i < 28 || i > n - 28))
                {
                    int iNext = (i + 3) % n;
                    float turn = Vector3.Cross(tan[(i - 3 + n) % n], tan[(i + 3) % n]).y;
                    float outer = curv[i] > 0.0065f ? (turn > 0f ? -1f : 1f) : 1f;
                    float railOff = half + 2.3f;
                    Vector3 pA = pts[i] + right[i] * outer * railOff;
                    Vector3 pB = pts[iNext] + right[iNext] * outer * railOff;
                    Vector3 chord = pB - pA;
                    if (chord.sqrMagnitude > 0.5f)
                    {
                        var seg = new GameObject($"Armco_{i}");
                        seg.transform.SetParent(railsRoot, false);
                        seg.transform.SetPositionAndRotation((pA + pB) * 0.5f, Quaternion.LookRotation(chord.normalized));
                        seg.AddComponent<MeshFilter>().sharedMesh = armcoMesh;
                        seg.AddComponent<MeshRenderer>().sharedMaterial = mGuardrail;
                        var bc = seg.AddComponent<BoxCollider>();
                        bc.isTrigger = true;
                        bc.center = new Vector3(0f, 0.58f, 0f);
                        bc.size = new Vector3(0.55f, 1.05f, 5.8f);
                        seg.AddComponent<BreakableGuardrail>();
                    }
                }

                if (!isSky && i % 10 == 0 && curv[i] > 0.014f && i > 25 && i < n - 30)
                {
                    float turn = Vector3.Cross(tan[(i - 3 + n) % n], tan[(i + 3) % n]).y;
                    float outer = turn > 0f ? -1f : 1f;
                    Vector3 sp = pts[i] + right[i] * outer * (half + 3.4f);
                    var sign = Prim(PrimitiveType.Cube, "ChevronSign", signsRoot, sp + Vector3.up * 1.4f, new Vector3(1.6f, 0.95f, 0.14f), mChevron, false);
                    sign.transform.rotation = Quaternion.LookRotation(-tan[i] + right[i] * outer * -0.4f);
                }

                // Közvilágítás lámpaoszlopok az út mentén
                if (!isSky && i % 22 == 0 && i > 20)
                {
                    Vector3 lp = pts[i] - right[i] * (half + 3.2f);
                    BuildStreetLamp(signsRoot, lp, right[i]);
                }
            }
            kDist = kd2;
        }

        var kerbGo = MakeMeshObject(key + "_Kerbs", kerbs, mKerb, root.transform, true);
        var kts = kerbGo.AddComponent<TrackSurface>();
        kts.surfaceName = "Rázókő"; kts.grip = 0.94f; kts.maxSpeedKmh = 185f; kts.isKerb = true;

        if (!isSky) MakeMeshObject(key + "_Embankments", skirts, terrainMat, root.transform, true);

        // Kidönthető gumifalak (az égi pályán nincsenek, hogy nyitott maradjon az út széle)
        if (!isSky)
        {
            var barRoot = new GameObject("CornerBarriers").transform;
            barRoot.SetParent(root.transform);
            for (int i = 28; i < n - 38; i += 4)
            {
                if (bridgeMask[i] || tunnelMask[i] || lakeAreaMask[i] || curv[i] < 0.015f) continue;
                float turn = Vector3.Cross(tan[(i - 3 + n) % n], tan[(i + 3) % n]).y;
                float outer = turn > 0f ? -1f : 1f;
                Vector3 basePos = pts[i] + right[i] * outer * (half + 1.4f);
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.name = "Barrier";
                bar.transform.SetParent(barRoot);
                bar.transform.position = new Vector3(basePos.x, basePos.y + 0.48f, basePos.z);
                bar.transform.rotation = Quaternion.LookRotation(tan[i]);
                bar.transform.localScale = new Vector3(0.45f, 0.95f, 3.2f);
                bar.GetComponent<MeshRenderer>().sharedMaterial = (i / 4) % 2 == 0 ? mBarRed : mBarWhite;
                var brb = bar.AddComponent<Rigidbody>();
                brb.mass = 85f;
                brb.angularDamping = 0.5f;
                bar.AddComponent<Barrier>();
            }
        }

        // Rajt-cél vonal, FINISH kapu & Boxutca / Lelátó
        {
            Vector3 c = pts[0];
            var line = new MeshBuilder();
            Vector3 f = tan[0] * 1.1f, r = right[0] * half, up = Vector3.up * 0.06f;
            line.AddQuadUV(c - r - f + up, c - r + f + up, c + r - f + up, c + r + f + up, 0, 1);
            for (int slot = 0; slot < 8; slot++)
            {
                int row = slot / 2, col = slot % 2;
                int idx = (n - 6 - row * 5 + n) % n;
                Vector3 gp = pts[idx] + right[idx] * (col == 0 ? -3.4f : 3.4f) + tan[idx] * 2.6f + up;
                Vector3 gr = right[idx] * 1.2f, gf = tan[idx] * 0.16f;
                line.AddQuadUV(gp - gr - gf, gp - gr + gf, gp + gr - gf, gp + gr + gf, 0, 1);
            }
            MakeMeshObject(key + "_Lines", line, mBannerFinish, root.transform, false);
            BuildBannerGantry(root.transform, "StartGantry", c, tan[0], layout.width, "FINISH", mBannerFinish, Color.white);

            if (hasPitPad)
            {
                var pit = Prim(PrimitiveType.Cube, "PitGarageBuilding", root.transform, pitPadPos + Vector3.up * 3.4f, new Vector3(9f, 6.8f, 34f), mPitBuilding, true);
                pit.transform.rotation = pitPadRot;
                Prim(PrimitiveType.Cylinder, "PitChromeRustDrumA", root.transform, pitPadPos + pitPadRot * new Vector3(5.6f, 0.65f, -10f), new Vector3(0.85f, 0.65f, 0.85f), mChromeRust, true);
                Prim(PrimitiveType.Cylinder, "PitChromeRustDrumB", root.transform, pitPadPos + pitPadRot * new Vector3(5.6f, 0.65f, -8.5f), new Vector3(0.85f, 0.65f, 0.85f), mChromeRust, true);
                Vector3 showcasePos = pitPadPos + pitPadRot * new Vector3(4.8f, 0f, -12.8f);
                showcasePos.y = pitPadPos.y;
                CreateOrganicMeshGo("CrackedShowcaseBoulder", root.transform, showcasePos + Vector3.up * 0.95f, new Vector3(3.4f, 2.3f, 3.1f), boulderMesh, mRock);
                BuildSpikeCluster(root.transform, showcasePos + pitPadRot * new Vector3(1.8f, 0f, 3.2f), 2.1f);
            }

            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 fp = c + right[0] * side * (half + 2.4f);
                BuildWavingFlag(root.transform, $"StartFlag_{(side > 0 ? "R" : "L")}", fp, Quaternion.LookRotation(tan[0]), 6.2f, side > 0 ? mFlagFinish : mFlagStage);
            }

            foreach (var gs in grandstandSpots)
                BuildGrandstand(root.transform, gs.pos, gs.rot);
        }

        // Tata – Kossuth tér városi nevezetességek felépítése!
        if (layout.biome == BiomeType.TataCity)
            BuildTataKossuthTer(root.transform);

        foreach (float cpFrac in new[] { 0.25f, 0.50f, 0.75f })
        {
            int ci = Mathf.Clamp(Mathf.RoundToInt(n * cpFrac), 15, n - 15);
            if (bridgeMask[ci] || tunnelMask[ci] || lakeAreaMask[ci]) ci = (ci + 24) % n;
            Vector3 fp = pts[ci] + right[ci] * (half + 1.8f);
            BuildWavingFlag(root.transform, "CheckpointFlag_" + ci, fp, Quaternion.LookRotation(tan[ci]), 5.4f, mFlagStage);
        }

        foreach (int c in jumps)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 p = pts[c] + right[c] * side * (half + 1.9f);
                if (layout.biome == BiomeType.SkyCloud)
                {
                    var pylon = Prim(PrimitiveType.Cube, "SkyJumpPylon", root.transform, p + Vector3.up * 2.2f, new Vector3(0.65f, 4.4f, 0.65f), mChevron, false);
                    pylon.transform.rotation = Quaternion.LookRotation(tan[c]);
                }
                else
                {
                    for (int t = 0; t < 3; t++)
                        Prim(PrimitiveType.Cylinder, "TireStack", root.transform, p + Vector3.up * (0.22f + t * 0.42f), new Vector3(1.1f, 0.21f, 1.1f), (t % 2 == 0) ? mTireStack : mBarRed, false);
                }
            }
            if (layout.biome == BiomeType.SkyCloud)
            {
                var arch = Prim(PrimitiveType.Cube, "SkyJumpHeader", root.transform, pts[c] + Vector3.up * 4.7f, new Vector3((half + 2.1f) * 2f, 0.75f, 0.65f), mContYellow, false);
                arch.transform.rotation = Quaternion.LookRotation(tan[c]);
            }
        }

        // 13. Minden pálya saját egyedi tereptípusa és témájú díszletei (10 teljesen különböző map!)
        BuildBiomeEnvironment(root.transform, layout, pts, right, tan, n, half, b, bMid, bridgeMask, tunnelMask, lakeAreaMask, SampleTerrainHeight, grandstandSpots);

        // 13b. Sonic & SEGA stílusú lebegő kérdőjeles tárgy-doboz sorok a pályán
        var boxRoot = new GameObject("ItemBoxes").transform;
        boxRoot.SetParent(root.transform, false);
        foreach (float f in new[] { 0.10f, 0.24f, 0.38f, 0.52f, 0.66f, 0.80f, 0.92f })
        {
            int idx = Mathf.Clamp(Mathf.RoundToInt(n * f), 12, n - 12);
            if (lakeAreaMask[idx]) idx = (idx + 14) % n;
            float span = Mathf.Min(2.45f, layout.width * 0.20f);
            for (int lane = -2; lane <= 2; lane++)
                ItemBox.Spawn(boxRoot, pts[idx] + right[idx] * (lane * span), Quaternion.LookRotation(tan[idx]));
        }

        // 14. Pályaadatok, kamera, fény, Volume
        var path = root.AddComponent<TrackPath>();
        path.trackName = layout.name;
        path.width = layout.width;
        path.main = pts;
        path.joker = new Vector3[0];
        path.jokerStart = 0;
        path.spacing = 2f;
        path.bridgeMask = bridgeMask;
        path.tunnelMask = tunnelMask;
        path.lakeMask = lakeAreaMask;
        path.isSkyTrack = layout.biome == BiomeType.SkyCloud;

        // Pálya ReflectionProbe valósághű tükröződésekhez
        var tProbeGo = new GameObject("TrackReflectionProbe");
        tProbeGo.transform.SetParent(root.transform, false);
        tProbeGo.transform.position = b.center + Vector3.up * 22f;
        var tRp = tProbeGo.AddComponent<ReflectionProbe>();
        tRp.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        tRp.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
        tRp.size = new Vector3(2400f, 600f, 2400f);
        tRp.resolution = 256;

        var cam = Camera.main;
        cam.farClipPlane = 2200f;
        cam.fieldOfView = 56f;
        cam.transform.position = pts[0] - tan[0] * 10f + new Vector3(0, 4f, 0);
        cam.transform.LookAt(pts[0] + tan[0] * 6f);
        EnablePostProcessingOnCam(cam);
        var trRefl = cam.GetComponent<PlanarReflection>() ?? cam.gameObject.AddComponent<PlanarReflection>();
        trRefl.useFixedPlane = false;
        trRefl.fixedPlaneY = pts[0].y;
        var follow = cam.gameObject.AddComponent<CameraFollow>();

        var rm = new GameObject("RaceManager").AddComponent<RaceManager>();
        rm.path = path;
        rm.carPrefab = carPrefab;
        rm.cam = follow;

        SetupLightAndPostFx(false, layout.biome);

        string scenePath = $"{SceneDir}/{layout.sceneName}.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        Debug.Log($"Rally: {layout.name} kész – {n * 2} m, híd:{bMid}, alagút:{tMid}, tóugrató:{lMid}");
        return scenePath;
    }

    // ---------------- Tata – Kossuth tér Másolat Építő ----------------

    static void BuildTataKossuthTer(Transform parent)
    {
        var tata = new GameObject("Tata_KossuthTer").transform;
        tata.SetParent(parent, false);

        // 1. Központi parkosított tér szegéllyel és térköves sétányokkal (déli út z=0 és északi út z=140 között)
        Vector3 parkCenter = new Vector3(112f, -0.05f, 70f);
        Prim(PrimitiveType.Cube, "KossuthParkCurb", tata, parkCenter, new Vector3(145f, 0.22f, 92f), mLimestone, false);
        Prim(PrimitiveType.Cube, "KossuthParkLawn", tata, parkCenter + Vector3.up * 0.04f, new Vector3(141f, 0.22f, 88f), mTerrainTata, false);
        // Kereszt sétányok a parkon át
        Prim(PrimitiveType.Cube, "WalkwayEW", tata, parkCenter + Vector3.up * 0.14f, new Vector3(143f, 0.06f, 7f), mCobble, false);
        Prim(PrimitiveType.Cube, "WalkwayNS", tata, parkCenter + Vector3.up * 0.14f, new Vector3(7f, 0.06f, 90f), mCobble, false);

        // 2. Mária Immaculata-obeliszk (17m magas barokk emlékoszlop a tér közepén!)
        Vector3 obPos = new Vector3(112f, 0.1f, 70f);
        Prim(PrimitiveType.Cube, "ObeliskBase1", tata, obPos + Vector3.up * 0.6f, new Vector3(4.6f, 1.2f, 4.6f), mLimestone, true);
        Prim(PrimitiveType.Cube, "ObeliskBase2", tata, obPos + Vector3.up * 2.4f, new Vector3(3.0f, 2.4f, 3.0f), mLimestone, true);
        Prim(PrimitiveType.Cylinder, "ObeliskShaft", tata, obPos + Vector3.up * 8.6f, new Vector3(1.15f, 5.2f, 1.15f), mLimestone, true);
        Prim(PrimitiveType.Sphere, "ObeliskGlobe", tata, obPos + Vector3.up * 14.2f, new Vector3(1.2f, 1.2f, 1.2f), mChevron, false);
        Prim(PrimitiveType.Cylinder, "ObeliskMary", tata, obPos + Vector3.up * 15.8f, new Vector3(0.65f, 1.1f, 0.65f), mLimestone, false);

        // 3. Vízbe néző lány szobor & díszmedence (nyugati parkrész)
        Vector3 poolPos = new Vector3(68f, 0.08f, 70f);
        Prim(PrimitiveType.Cylinder, "FountainRim", tata, poolPos, new Vector3(11f, 0.35f, 11f), mLimestone, false);
        Prim(PrimitiveType.Cylinder, "FountainWater", tata, poolPos + Vector3.up * 0.12f, new Vector3(9.6f, 0.2f, 9.6f), mWater, false);
        Prim(PrimitiveType.Cylinder, "StatuePedestal", tata, poolPos + new Vector3(-4.2f, 0.6f, 0f), new Vector3(1.2f, 1.0f, 1.2f), mLimestone, false);
        Prim(PrimitiveType.Sphere, "GirlStatue", tata, poolPos + new Vector3(-4.2f, 1.5f, 0f), new Vector3(0.7f, 0.95f, 0.7f), mLimestone, false);

        // Parkfák a sétányok mellett
        foreach (float fx in new[] { 55f, 84f, 140f, 168f })
        {
            foreach (float fz in new[] { 38f, 102f })
            {
                Prim(PrimitiveType.Cylinder, "ParkTrunk", tata, new Vector3(fx, 2.2f, fz), new Vector3(0.45f, 2.2f, 0.45f), mTrunk, false);
                CreateOrganicMeshGo("ParkCrown", tata, new Vector3(fx, 6.2f, fz), new Vector3(6.2f, 4.8f, 6.2f), leafCrownMesh, mLeavesOak);
            }
        }

        // 4. Szent Kereszt Plébániatemplom (Tata kéttornyú barokk Nagytemploma, keleti térfőn nyugat felé nézve!)
        var chPos = new Vector3(208f, 0f, 70f);
        var church = new GameObject("SzentKereszt_Templom").transform;
        church.SetParent(tata, false);
        church.SetPositionAndRotation(chPos, Quaternion.Euler(0f, -90f, 0f)); // Homlokzat nyugat (-X) felé a térre néz!
        // Templomhajó
        Prim(PrimitiveType.Cube, "ChurchNave", church, new Vector3(0f, 7.5f, 0f), new Vector3(16f, 15f, 28f), mTownCream, true);
        var roof = Prim(PrimitiveType.Cube, "ChurchRoof", church, new Vector3(0f, 16.5f, 0f), new Vector3(17f, 4.2f, 28.5f), mRoofTile, false);
        roof.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
        Prim(PrimitiveType.Cube, "ChurchGable", church, new Vector3(0f, 16.2f, 14.1f), new Vector3(12f, 4.0f, 1.2f), mTownCream, false);
        Prim(PrimitiveType.Cube, "Portal", church, new Vector3(0f, 3.2f, 14.3f), new Vector3(4.2f, 6.4f, 1.2f), mLimestone, false);
        // Két ikonikus barokk harangtorony + rézkupola hagymasisakkal!
        foreach (float tx in new[] { -6.2f, 6.2f })
        {
            Prim(PrimitiveType.Cube, "TowerBase", church, new Vector3(tx, 11.5f, 12.0f), new Vector3(4.8f, 23f, 4.8f), mTownCream, true);
            Prim(PrimitiveType.Cube, "TowerBelfry", church, new Vector3(tx, 21.5f, 12.0f), new Vector3(4.2f, 5.0f, 4.2f), mTownOchre, false);
            Prim(PrimitiveType.Sphere, "OnionDomeBase", church, new Vector3(tx, 25.4f, 12.0f), new Vector3(4.2f, 3.8f, 4.2f), mCopperDome, false);
            var spire = CreateOrganicMeshGo("TowerSpire", church, new Vector3(tx, 26.8f, 12.0f), new Vector3(2.8f, 7.5f, 2.8f), pineTierMesh, mCopperDome);
            Prim(PrimitiveType.Cube, "Cross", church, new Vector3(tx, 34.8f, 12.0f), new Vector3(0.25f, 1.6f, 0.25f), mChevron, false);
        }

        // 5. Tata Városháza (déli oldal, Kossuth tér 1. — nézi a teret és a rajtrácsot)
        var thPos = new Vector3(98f, 0f, -26f);
        var hall = new GameObject("Tata_Varoshaza").transform;
        hall.SetParent(tata, false);
        hall.position = thPos;
        Prim(PrimitiveType.Cube, "HallBody", hall, new Vector3(0f, 5.5f, 0f), new Vector3(38f, 11f, 14f), mTownOchre, true);
        Prim(PrimitiveType.Cube, "HallPortico", hall, new Vector3(0f, 5.8f, 7.4f), new Vector3(11f, 11.6f, 1.8f), mTownCream, true);
        Prim(PrimitiveType.Cube, "HallPediment", hall, new Vector3(0f, 12.5f, 7.4f), new Vector3(11.6f, 2.4f, 2.0f), mLimestone, false);
        Prim(PrimitiveType.Cube, "HallRoof", hall, new Vector3(0f, 12.6f, 0f), new Vector3(39f, 3.4f, 15f), mRoofTile, false);
        FlatText(hall, "VÁROSHÁZA – KOSSUTH TÉR", new Vector3(0f, 9.6f, 8.4f), Quaternion.Euler(0, 180f, 0), 0.72f, new Color(0.14f, 0.14f, 0.16f));

        // 6. Történelmi polgárházak és Fischer-ház a tér és Komáromi/Bercsényi utca mentén
        Material[] houseMats = { mTownCream, mTownPeach, mTownSage, mTownOchre };
        float[] southXs = { 30f, 56f, 140f, 166f };
        for (int i = 0; i < southXs.Length; i++)
            BuildHistoricTownhouse(tata, new Vector3(southXs[i], 0f, -24f), 20f, 12f, 9.2f, houseMats[i % houseMats.Length]);

        float[] northXs = { 44f, 72f, 100f, 128f, 156f, 186f };
        for (int i = 0; i < northXs.Length; i++)
            BuildHistoricTownhouse(tata, new Vector3(northXs[i], 0f, 166f), 22f, 13f, 9.5f, houseMats[(i + 1) % houseMats.Length]);
    }

    static void BuildHistoricTownhouse(Transform parent, Vector3 pos, float w, float d, float h, Material wallMat)
    {
        var bldg = new GameObject("Townhouse").transform;
        bldg.SetParent(parent, false);
        bldg.position = pos;
        Prim(PrimitiveType.Cube, "Walls", bldg, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), wallMat, true);
        Prim(PrimitiveType.Cube, "Roof", bldg, new Vector3(0f, h + 1.5f, 0f), new Vector3(w + 0.8f, 3.0f, d + 0.8f), mRoofTile, false);
    }

    // ---------------- Speciális Pályaelemek (Híd, Alagút, Tó-ugrató, Utcalámpa, Lelátó) ----------------

    static void BuildBridge(Transform parent, string key, Vector3[] pts, Vector3[] right, Vector3[] tan, int bStart, int bEnd, float half, bool hasRiverAndGroundPiers)
    {
        var brRoot = new GameObject("Bridge").transform;
        brRoot.SetParent(parent, false);

        var deck = new MeshBuilder();
        var rails = new MeshBuilder();
        var truss = new MeshBuilder();
        float minY = float.MaxValue;

        for (int i = bStart; i < bEnd; i++)
        {
            minY = Mathf.Min(minY, pts[i].y);
            Vector3 p0 = pts[i], p1 = pts[i + 1];
            Vector3 r0 = right[i] * (half + 0.55f), r1 = right[i + 1] * (half + 0.55f);
            Vector3 bDrop = Vector3.down * 0.95f;
            deck.AddQuadDouble(p0 - r0 + bDrop, p1 - r1 + bDrop, p0 + r0 + bDrop, p1 + r1 + bDrop);
            deck.AddQuadUV(p0 - r0, p1 - r1, p0 - r0 + bDrop, p1 - r1 + bDrop, i * 0.2f, (i + 1) * 0.2f);
            deck.AddQuadUV(p0 + r0 + bDrop, p1 + r1 + bDrop, p0 + r0, p1 + r1, i * 0.2f, (i + 1) * 0.2f);

            // Híd oldalkorlátok szépen kifutó beton hídfővel az elején és végén
            float segT0 = Smooth(Mathf.Clamp01(Mathf.Min(i - bStart, bEnd - i) / 4f));
            float segT1 = Smooth(Mathf.Clamp01(Mathf.Min((i + 1) - bStart, bEnd - (i + 1)) / 4f));
            float h0 = 1.15f * Mathf.Lerp(0.15f, 1.0f, segT0);
            float h1 = 1.15f * Mathf.Lerp(0.15f, 1.0f, segT1);

            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 c0 = pts[i] + right[i] * side * (half + 0.22f);
                Vector3 c1 = pts[i + 1] + right[i + 1] * side * (half + 0.22f);
                Vector3 outN = right[i] * side * 0.35f;
                Vector3 outN1 = right[i + 1] * side * 0.35f;
                Vector3 hu0 = Vector3.up * h0, hu1 = Vector3.up * h1;
                rails.AddQuadUV(c0, c1, c0 + hu0, c1 + hu1, i * 0.3f, (i + 1) * 0.3f);
                rails.AddQuadUV(c0 + hu0 + outN, c1 + hu1 + outN1, c0 + outN, c1 + outN1, i * 0.3f, (i + 1) * 0.3f);
                rails.AddQuadUV(c0 + hu0, c1 + hu1, c0 + hu0 + outN, c1 + hu1 + outN1, 0, 1);

                if (i >= bStart + 4 && i < bEnd - 4)
                {
                    float u0 = (i - (bStart + 4)) / (float)Mathf.Max(1, (bEnd - bStart - 8));
                    float u1 = (i + 1 - (bStart + 4)) / (float)Mathf.Max(1, (bEnd - bStart - 8));
                    float arch0 = 0.25f + Mathf.Sin(u0 * Mathf.PI) * 6.4f;
                    float arch1 = 0.25f + Mathf.Sin(u1 * Mathf.PI) * 6.4f;
                    Vector3 a0 = c0 + Vector3.up * arch0 + outN * 0.5f;
                    Vector3 a1 = c1 + Vector3.up * arch1 + outN1 * 0.5f;
                    truss.AddQuadDouble(a0, a1, a0 + Vector3.up * 0.48f, a1 + Vector3.up * 0.48f);
                    if (i % 3 == 0 && arch0 > 1.8f)
                        truss.AddQuadDouble(c0 + outN * 0.5f, c0 + outN * 0.5f + right[i] * side * 0.26f, a0, a0 + right[i] * side * 0.26f);
                }
            }
            if (i >= bStart + 6 && i <= bEnd - 6 && i % 4 == 0)
            {
                float u = (i - (bStart + 4)) / (float)Mathf.Max(1, (bEnd - bStart - 8));
                float archY = 0.25f + Mathf.Sin(u * Mathf.PI) * 6.4f;
                if (archY >= 4.4f)
                {
                    Vector3 spanL = pts[i] - right[i] * (half + 0.35f) + Vector3.up * archY;
                    Vector3 spanR = pts[i] + right[i] * (half + 0.35f) + Vector3.up * archY;
                    truss.AddQuadDouble(spanL, spanL + tan[i] * 0.38f, spanR, spanR + tan[i] * 0.38f);
                    truss.AddQuadDouble(spanL + Vector3.up * 0.28f, spanL + tan[i] * 0.38f + Vector3.up * 0.28f, spanR + Vector3.up * 0.28f, spanR + tan[i] * 0.38f + Vector3.up * 0.28f);
                }
            }
        }
        MakeMeshObject(key + "_BridgeUnder", deck, mWall, brRoot, false);
        MakeMeshObject(key + "_BridgeRails", rails, mWall, brRoot, true);
        MakeMeshObject(key + "_BridgeTruss", truss, mSteelTruss, brRoot, false);

        if (hasRiverAndGroundPiers)
        {
            // Stabil beton hídfő tömbök a híd elején és végén (szép tiszta átmenet a tereppel!)
            foreach (int aIdx in new[] { bStart, bEnd })
            {
                var abut = Prim(PrimitiveType.Cube, $"BridgeAbutment_{aIdx}", brRoot,
                    pts[aIdx] + Vector3.down * 2.1f, new Vector3((half + 1.4f) * 2f, 4.1f, 4.2f), mWall, true);
                abut.transform.rotation = Quaternion.LookRotation(tan[aIdx]);
            }

            for (int i = bStart + 5; i <= bEnd - 5; i += 6)
            {
                foreach (float sx in new[] { -half * 0.65f, half * 0.65f })
                {
                    Vector3 pos = pts[i] + right[i] * sx + Vector3.down * 4.8f;
                    var pillar = Prim(PrimitiveType.Cube, $"Pier_{i}", brRoot, pos, new Vector3(1.5f, 9.5f, 1.8f), mWall, true);
                    pillar.transform.rotation = Quaternion.LookRotation(tan[i]);
                }
            }

            int mid = (bStart + bEnd) / 2;
            var river = GameObject.CreatePrimitive(PrimitiveType.Plane);
            river.name = "BridgeRiver";
            river.layer = 4;
            river.transform.SetParent(brRoot, false);
            river.transform.position = new Vector3(pts[mid].x, minY - 6.1f, pts[mid].z);
            river.transform.rotation = Quaternion.LookRotation(right[mid]);
            river.transform.localScale = new Vector3(2.8f, 1f, 8.5f);
            Object.DestroyImmediate(river.GetComponent<Collider>());
            river.GetComponent<MeshRenderer>().sharedMaterial = mWater;

            for (int rIdx = 0; rIdx < 10; rIdx++)
            {
                float lat = Mathf.Lerp(-24f, 24f, rIdx / 9f);
                float offZ = ((rIdx % 3) - 1) * 5.2f;
                Vector3 rp = pts[mid] + right[mid] * offZ + tan[mid] * lat;
                rp.y = minY - 6.8f;
                CreateOrganicMeshGo($"BridgeSunkenRock_{rIdx}", brRoot, rp, new Vector3(2.4f + (rIdx % 3) * 0.9f, 1.4f, 2.2f + (rIdx % 2) * 0.8f), boulderMesh, mSunkenRock)
                    .transform.rotation = Quaternion.Euler(0f, rIdx * 47f, 0f);
            }
        }
    }

    static void BuildTunnel(Transform parent, string key, Vector3[] pts, Vector3[] right, Vector3[] tan, int tStart, int tEnd, float half, Material terrainMat)
    {
        var tunRoot = new GameObject("MountainTunnel").transform;
        tunRoot.SetParent(parent, false);

        var vaultColMesh = new MeshBuilder();
        var mountainRoof = new MeshBuilder();
        float wallW = half + 1.6f;

        const int arcSegs = 8;
        for (int i = tStart; i < tEnd; i++)
        {
            Vector3 p0 = pts[i], p1 = pts[i + 1];
            Vector3 r0 = right[i], r1 = right[i + 1];

            for (int a = 0; a < arcSegs; a++)
            {
                float a0 = a / (float)arcSegs * Mathf.PI;
                float a1 = (a + 1) / (float)arcSegs * Mathf.PI;

                Vector3 off0A = -r0 * Mathf.Cos(a0) * wallW + Vector3.up * (Mathf.Sin(a0) * 5.2f + 0.6f);
                Vector3 off0B = -r0 * Mathf.Cos(a1) * wallW + Vector3.up * (Mathf.Sin(a1) * 5.2f + 0.6f);
                Vector3 off1A = -r1 * Mathf.Cos(a0) * wallW + Vector3.up * (Mathf.Sin(a0) * 5.2f + 0.6f);
                Vector3 off1B = -r1 * Mathf.Cos(a1) * wallW + Vector3.up * (Mathf.Sin(a1) * 5.2f + 0.6f);

                if (a == 0)
                    vaultColMesh.AddQuadDouble(p0 - r0 * wallW - Vector3.up * 0.4f, p1 - r1 * wallW - Vector3.up * 0.4f, p0 + off0A, p1 + off1A);
                if (a == arcSegs - 1)
                    vaultColMesh.AddQuadDouble(p0 + off0B, p1 + off1B, p0 + r0 * wallW - Vector3.up * 0.4f, p1 + r1 * wallW - Vector3.up * 0.4f);

                vaultColMesh.AddQuadUV(p0 + off0B, p1 + off1B, p0 + off0A, p1 + off1A, i * 0.25f, (i + 1) * 0.25f);
            }

            if (i > tStart && i < tEnd - 1)
            {
                float profile = Mathf.Sin((i - tStart) / (float)(tEnd - tStart) * Mathf.PI);
                float ridgeH = 6.2f + profile * 9.5f;
                Vector3 c0 = p0 + Vector3.up * ridgeH;
                Vector3 c1 = p1 + Vector3.up * ridgeH;
                Vector3 l0 = p0 - r0 * (wallW + 12f) + Vector3.up * 2.5f;
                Vector3 l1 = p1 - r1 * (wallW + 12f) + Vector3.up * 2.5f;
                Vector3 rr0 = p0 + r0 * (wallW + 12f) + Vector3.up * 2.5f;
                Vector3 rr1 = p1 + r1 * (wallW + 12f) + Vector3.up * 2.5f;
                mountainRoof.AddQuadDouble(l0, l1, c0, c1);
                mountainRoof.AddQuadDouble(c0, c1, rr0, rr1);
            }
        }
        MakeMeshObject(key + "_TunnelVault", vaultColMesh, mTunnelWall, tunRoot, true);
        MakeMeshObject(key + "_TunnelMountain", mountainRoof, terrainMat, tunRoot, false);

        foreach (int pIdx in new[] { tStart, tEnd })
        {
            var portal = new GameObject("TunnelPortal_" + pIdx).transform;
            portal.SetParent(tunRoot, false);
            portal.SetPositionAndRotation(pts[pIdx], Quaternion.LookRotation(tan[pIdx]));
            Prim(PrimitiveType.Cube, "PillarL", portal, new Vector3(-wallW - 0.8f, 3.0f, 0f), new Vector3(1.8f, 6.4f, 2.2f), mWall, true);
            Prim(PrimitiveType.Cube, "PillarR", portal, new Vector3(wallW + 0.8f, 3.0f, 0f), new Vector3(1.8f, 6.4f, 2.2f), mWall, true);
            Prim(PrimitiveType.Cube, "Lintel", portal, new Vector3(0f, 6.1f, 0f), new Vector3((wallW + 1.6f) * 2f, 1.8f, 2.4f), mWall, true);
        }

        for (int i = tStart + 4; i <= tEnd - 4; i += 6)
        {
            var lamp = Prim(PrimitiveType.Cube, "TunnelLamp_" + i, tunRoot, pts[i] + Vector3.up * 5.15f, new Vector3(1.6f, 0.16f, 0.45f), mChevron, false);
            lamp.transform.rotation = Quaternion.LookRotation(tan[i]);
            var ptLight = new GameObject("TunnelPointLight_" + i);
            ptLight.transform.SetParent(lamp.transform, false);
            ptLight.transform.localPosition = new Vector3(0f, -0.4f, 0f);
            var pl = ptLight.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = new Color(1.0f, 0.78f, 0.44f);
            pl.range = 26f;
            pl.intensity = 18f;
        }
    }

    static void BuildLakeJump(Transform parent, string key, Vector3[] pts, Vector3[] right, Vector3[] tan,
                              int lStart, int rampLip, int landStart, int lEnd, float half, float lakeBaseY, float waterSurfaceY)
    {
        var lakeRoot = new GameObject("LakeJumpZone").transform;
        lakeRoot.SetParent(parent, false);

        var basin = new MeshBuilder();
        int uStart = rampLip - 1;
        int uEnd = landStart + 2;
        const int latSteps = 10;
        float basinHalfW = half + 15f;

        Vector3 BasinVert(int i, int li)
        {
            float latT = (li / (float)latSteps) * 2f - 1f;
            float ax = Mathf.Abs(latT);
            Vector3 p = pts[i] + right[i] * (latT * basinHalfW);

            float alongT = (i - rampLip) / (float)Mathf.Max(1, landStart - rampLip);
            float floorY;
            if (i <= rampLip + 1)
                floorY = lakeBaseY - 0.8f;
            else if (i >= landStart)
                floorY = pts[i].y - 0.02f;
            else
            {
                float deep = lakeBaseY - 1.35f;
                float exitY = pts[landStart].y + 0.01f;
                float exitSlope = Smooth(Mathf.Clamp01((alongT - 0.42f) / 0.58f));
                floorY = Mathf.Lerp(deep, exitY, exitSlope);
            }

            float bankRise = Smooth(Mathf.Clamp01((ax - 0.62f) / 0.38f)) * 1.95f;
            p.y = floorY + bankRise;
            return p;
        }

        for (int i = uStart; i < uEnd; i++)
        {
            for (int li = 0; li < latSteps; li++)
            {
                Vector3 v00 = BasinVert(i, li);
                Vector3 v10 = BasinVert(i + 1, li);
                Vector3 v01 = BasinVert(i, li + 1);
                Vector3 v11 = BasinVert(i + 1, li + 1);
                basin.AddQuadUV(v00, v10, v01, v11, (i - uStart) * 0.25f, (i + 1 - uStart) * 0.25f);
            }
        }
        var basinGo = MakeMeshObject(key + "_LakeBed", basin, mLakeBed, lakeRoot, true);
        Surface(basinGo, "Tómeder kavics", 0.94f, true);

        var rockRng = new System.Random(pts.Length + rampLip * 17);
        for (int rIdx = 0; rIdx < 18; rIdx++)
        {
            int si = Mathf.Clamp(rampLip + 2 + (rIdx % Mathf.Max(2, landStart - rampLip - 2)), rampLip + 1, landStart - 1);
            float lat = Mathf.Lerp(-half - 11f, half + 11f, rIdx / 17f);
            if (Mathf.Abs(lat) < 3.6f && rIdx % 2 == 0) lat += (lat >= 0 ? 4.2f : -4.2f);
            Vector3 rp = pts[si] + right[si] * lat;
            rp.y = lakeBaseY - 1.25f + (Mathf.Abs(lat) > half ? 0.55f : 0.12f);
            float sx = 1.6f + (float)rockRng.NextDouble() * 1.9f;
            float sy = 0.85f + (float)rockRng.NextDouble() * 0.75f;
            var sr = CreateOrganicMeshGo($"LakeSunkenRock_{rIdx}", lakeRoot, rp, new Vector3(sx, sy, sx * 0.88f), boulderMesh, mSunkenRock);
            sr.transform.rotation = Quaternion.Euler(rockRng.Next(-12, 12), rockRng.Next(0, 360), rockRng.Next(-12, 12));
        }
        foreach (float bankSide in new[] { -1f, 1f })
        {
            Vector3 bp = pts[rampLip + 4] + right[rampLip + 4] * bankSide * (half + 13.5f);
            bp.y = waterSurfaceY + 0.55f;
            CreateOrganicMeshGo($"LakeShoreBoulder_{(bankSide > 0 ? "R" : "L")}", lakeRoot, bp, new Vector3(4.2f, 2.5f, 3.8f), boulderMesh, mRock);
            BuildSpikeCluster(lakeRoot, bp - right[rampLip + 4] * bankSide * 2.4f + tan[rampLip + 4] * 3.5f, 2.0f);
        }

        var abutMb = new MeshBuilder();
        Vector3 lipL = pts[rampLip] - right[rampLip] * half + Vector3.up * 0.01f;
        Vector3 lipR = pts[rampLip] + right[rampLip] * half + Vector3.up * 0.01f;
        Vector3 preL = pts[rampLip - 1] - right[rampLip - 1] * half + Vector3.up * 0.01f;
        Vector3 preR = pts[rampLip - 1] + right[rampLip - 1] * half + Vector3.up * 0.01f;
        Vector3 baseL = new Vector3(lipL.x, lakeBaseY - 1.8f, lipL.z);
        Vector3 baseR = new Vector3(lipR.x, lakeBaseY - 1.8f, lipR.z);
        Vector3 backL = new Vector3(preL.x, lakeBaseY - 1.8f, preL.z);
        Vector3 backR = new Vector3(preR.x, lakeBaseY - 1.8f, preR.z);
        abutMb.AddQuadDouble(baseL, lipL, baseR, lipR);
        abutMb.AddQuadDouble(backL, preL, baseL, lipL);
        abutMb.AddQuadDouble(baseR, lipR, backR, preR);
        MakeMeshObject(key + "_RampAbutment", abutMb, mWall, lakeRoot, true);

        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 jp = pts[rampLip] + right[rampLip] * side * (half + 0.9f);
            Prim(PrimitiveType.Cube, "JumpPost", lakeRoot, jp + Vector3.up * 1.2f, new Vector3(0.45f, 2.4f, 0.45f), mChevron, false)
                .transform.rotation = Quaternion.LookRotation(tan[rampLip]);
        }

        int midIdx = (rampLip + landStart) / 2;
        Vector3 lakeCenter = pts[midIdx];
        lakeCenter.y = waterSurfaceY;
        var waterVis = GameObject.CreatePrimitive(PrimitiveType.Plane);
        waterVis.name = "JumpLakeWater";
        waterVis.layer = 4;
        waterVis.transform.SetParent(lakeRoot, false);
        waterVis.transform.position = lakeCenter;
        waterVis.transform.rotation = Quaternion.LookRotation(tan[midIdx]);
        waterVis.transform.localScale = new Vector3((half + 14f) * 0.2f, 1f, 3.2f);
        Object.DestroyImmediate(waterVis.GetComponent<Collider>());
        waterVis.GetComponent<MeshRenderer>().sharedMaterial = mWater;

        var wzGo = new GameObject("LakeWaterTrigger");
        wzGo.transform.SetParent(lakeRoot, false);
        wzGo.transform.SetPositionAndRotation(new Vector3(lakeCenter.x, waterSurfaceY - 1.15f, lakeCenter.z), Quaternion.LookRotation(tan[midIdx]));
        var bc = wzGo.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = new Vector3((half + 14f) * 2f, 2.3f, 25f);
        var wz = wzGo.AddComponent<WaterZone>();
        wz.waterSurfaceY = waterSurfaceY;
    }

    static void BuildStreetLamp(Transform parent, Vector3 basePos, Vector3 dirToRoad)
    {
        var lamp = new GameObject("StreetLamp").transform;
        lamp.SetParent(parent, false);
        lamp.SetPositionAndRotation(basePos, Quaternion.LookRotation(dirToRoad));
        Prim(PrimitiveType.Cylinder, "Pole", lamp, new Vector3(0, 3.4f, 0), new Vector3(0.18f, 3.4f, 0.18f), mGantry, false);
        Prim(PrimitiveType.Cube, "Arm", lamp, new Vector3(0, 6.7f, 0.9f), new Vector3(0.14f, 0.14f, 2.0f), mGantry, false);
        Prim(PrimitiveType.Cube, "Head", lamp, new Vector3(0, 6.55f, 1.85f), new Vector3(0.45f, 0.12f, 0.65f), mChevron, false);
    }

    static void BuildGrandstand(Transform parent, Vector3 pos, Quaternion rot)
    {
        var gs = new GameObject("Grandstand").transform;
        gs.SetParent(parent, false);
        gs.SetPositionAndRotation(pos, rot);
        Prim(PrimitiveType.Cube, "StandBase", gs, new Vector3(0, 1.05f, 0), new Vector3(26f, 2.7f, 7f), mWall, true);
        Prim(PrimitiveType.Cube, "StandMid", gs, new Vector3(0, 2.8f, -1.6f), new Vector3(26f, 2.4f, 4f), mBarRed, true);
        Prim(PrimitiveType.Cube, "StandTop", gs, new Vector3(0, 4.4f, -3.0f), new Vector3(26f, 2.0f, 2.4f), mBarWhite, true);
        var roof = Prim(PrimitiveType.Cube, "StandRoof", gs, new Vector3(0, 7.8f, -0.8f), new Vector3(27f, 0.35f, 8.5f), mGantry, false);
        roof.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
        foreach (float px in new[] { -12.2f, 12.2f })
            Prim(PrimitiveType.Cube, "RoofPillar", gs, new Vector3(px, 6.2f, -3.8f), new Vector3(0.45f, 3.8f, 0.45f), mGantry, false);

        // Banándobáló szurkolók a lelátó 3 szabadon látható lépcsőjén!
        Material[] shirtMats = { mContRed, mContBlue, mContYellow, mContTeal, mBarWhite };
        float[] rowY = { 2.40f, 4.00f, 5.40f };
        float[] rowZ = { 1.85f, -0.65f, -2.85f };
        for (int row = 0; row < 3; row++)
        {
            float sy = rowY[row];
            float sz = rowZ[row];
            for (int col = 0; col < 10; col++)
            {
                float sx = Mathf.Lerp(-11f, 11f, col / 9f) + ((row % 2 == 0) ? 0.5f : -0.5f);
                var sp = new GameObject($"Spectator_{row}_{col}").transform;
                sp.SetParent(gs, false);
                sp.localPosition = new Vector3(sx, sy, sz);
                Prim(PrimitiveType.Cube, "Torso", sp, new Vector3(0, 0.45f, 0), new Vector3(0.46f, 0.65f, 0.32f), shirtMats[(row * 5 + col) % shirtMats.Length], false);
                Prim(PrimitiveType.Sphere, "Head", sp, new Vector3(0, 0.96f, 0), new Vector3(0.32f, 0.34f, 0.32f), mTownPeach, false);
                Prim(PrimitiveType.Cube, "RaiseArm", sp, new Vector3(0.28f, 0.78f, 0.14f), new Vector3(0.14f, 0.48f, 0.14f), shirtMats[(row * 5 + col) % shirtMats.Length], false)
                    .transform.localRotation = Quaternion.Euler(35f, 0f, -20f);
            }
        }
        gs.gameObject.AddComponent<GrandstandSpectators>();
    }

    static int FindStraightCenter(float[] curv, int n, float minFrac, float maxFrac, int halfSpan, bool[] reserved)
    {
        int iMin = Mathf.Max(halfSpan + 10, Mathf.RoundToInt(n * minFrac));
        int iMax = Mathf.Min(n - halfSpan - 10, Mathf.RoundToInt(n * maxFrac));
        int best = (iMin + iMax) / 2;
        float bestScore = float.MaxValue;
        for (int c = iMin; c <= iMax; c++)
        {
            bool conflict = false;
            for (int k = -halfSpan - 8; k <= halfSpan + 8; k++)
                if (reserved[(c + k + n) % n]) { conflict = true; break; }
            if (conflict) continue;

            float score = 0f;
            for (int k = -halfSpan; k <= halfSpan; k++) score += curv[(c + k + n) % n];
            if (score < bestScore) { bestScore = score; best = c; }
        }
        return best;
    }

    static void StraightenSegmentXZ(Vector3[] pts, int start, int end)
    {
        Vector3 a = pts[start], b = pts[end];
        int len = end - start;
        if (len < 4) return;
        for (int i = start + 1; i < end; i++)
        {
            float t = (i - start) / (float)len;
            float edge = Mathf.Clamp01(Mathf.Min(i - start, end - i) / 5f);
            float w = Smooth(edge);
            Vector3 line = Vector3.Lerp(a, b, t);
            pts[i].x = Mathf.Lerp(pts[i].x, line.x, w);
            pts[i].z = Mathf.Lerp(pts[i].z, line.z, w);
        }
    }

    static void MarkRange(bool[] arr, int start, int end)
    {
        int n = arr.Length;
        for (int i = start; i <= end; i++)
            arr[(i % n + n) % n] = true;
    }

    static void BuildBannerGantry(Transform parent, string name, Vector3 pos, Vector3 fwd, float width, string label, Material bannerMat, Color labelColor)
    {
        var gantry = new GameObject(name);
        gantry.transform.SetParent(parent);
        gantry.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(fwd));
        float px = width * 0.5f + 1.8f;
        Prim(PrimitiveType.Cube, "PillarL", gantry.transform, new Vector3(-px, 3.6f, 0), new Vector3(0.55f, 7.2f, 0.55f), mGantry, true);
        Prim(PrimitiveType.Cube, "PillarR", gantry.transform, new Vector3(px, 3.6f, 0), new Vector3(0.55f, 7.2f, 0.55f), mGantry, true);
        Prim(PrimitiveType.Cube, "Beam", gantry.transform, new Vector3(0, 6.8f, 0), new Vector3(px * 2 + 0.6f, 1.3f, 0.72f), bannerMat, false);
        Prim(PrimitiveType.Cube, "Plaque", gantry.transform, new Vector3(0, 6.8f, 0), new Vector3(5.8f, 1.15f, 0.78f), mGantry, false);
        FlatText(gantry.transform, label, new Vector3(0, 6.8f, -0.46f), Quaternion.identity, 0.92f, labelColor);
        FlatText(gantry.transform, label, new Vector3(0, 6.8f, 0.46f), Quaternion.Euler(0, 180f, 0), 0.92f, labelColor);
        foreach (float side in new[] { -1f, 1f })
            BuildWavingFlag(gantry.transform, "GantryTopFlag_" + (side > 0 ? "R" : "L"), new Vector3(side * (px - 0.6f), 7.45f, 0f), Quaternion.identity, 2.0f, side > 0 ? mFlagFinish : mFlagStage);
    }

    static void EnablePostProcessingOnCam(Camera cam)
    {
        if (cam == null) return;
        var urpData = cam.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        urpData.renderPostProcessing = true;
        urpData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        urpData.antialiasingQuality = AntialiasingQuality.High;
    }

    static void SetupLightAndPostFx(bool isMenu, BiomeType biome)
    {
        var light = Object.FindAnyObjectByType<Light>();
        if (light != null && light.type == LightType.Directional)
        {
            light.transform.rotation = Quaternion.Euler(isMenu ? 42f : (biome == BiomeType.SnowyAlps ? 38f : 34f), -38f, 0f);
            light.intensity = isMenu ? 1.15f
                : (biome == BiomeType.Desert ? 1.85f
                : (biome == BiomeType.SnowyAlps ? 1.55f
                : (biome == BiomeType.AutumnMoor ? 1.32f : 1.65f)));
            light.color = biome == BiomeType.Desert ? new Color(1.0f, 0.90f, 0.74f)
                : (biome == BiomeType.SnowyAlps ? new Color(0.95f, 0.97f, 1.0f)
                : (biome == BiomeType.Vineyard ? new Color(1.0f, 0.93f, 0.80f)
                : (biome == BiomeType.AutumnMoor ? new Color(0.94f, 0.90f, 0.85f)
                : new Color(1f, 0.95f, 0.87f))));
            light.shadows = LightShadows.Soft;
        }
        if (!isMenu && mSkybox != null)
            RenderSettings.skybox = mSkybox;

        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        DynamicGI.UpdateEnvironment();

        if (postProfile != null)
        {
            var volGo = new GameObject("GlobalPostVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = postProfile;
        }

        RenderSettings.fog = !isMenu;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = biome == BiomeType.Desert ? new Color(0.86f, 0.75f, 0.60f)
            : (biome == BiomeType.SnowyAlps ? new Color(0.76f, 0.84f, 0.94f)
            : (biome == BiomeType.AutumnMoor ? new Color(0.60f, 0.62f, 0.65f)
            : (biome == BiomeType.Harbour ? new Color(0.65f, 0.78f, 0.89f)
            : new Color(0.68f, 0.79f, 0.90f))));
        RenderSettings.fogStartDistance = biome == BiomeType.AutumnMoor ? 190f : 320f;
        RenderSettings.fogEndDistance = biome == BiomeType.AutumnMoor ? 980f : 1550f;
    }

    static Material GetTerrainMaterial(BiomeType biome)
    {
        switch (biome)
        {
            case BiomeType.Quarry: return mTerrainQuarry;
            case BiomeType.Lakeside: return mTerrainLakeside;
            case BiomeType.SnowyAlps: return mTerrainSnow;
            case BiomeType.Stadium: return mTerrainStadium;
            case BiomeType.AutumnMoor: return mTerrainAutumn;
            case BiomeType.Vineyard: return mTerrainVineyard;
            case BiomeType.Harbour: return mTerrainHarbour;
            case BiomeType.Desert: return mTerrainDesert;
            case BiomeType.TataCity: return mTerrainTata;
            default: return mTerrainForest;
        }
    }

    static void BuildBiomeEnvironment(Transform parent, TrackLayouts.Layout layout, Vector3[] pts, Vector3[] right, Vector3[] tan,
                                      int n, float half, Bounds b, int bMid, bool[] bridgeMask, bool[] tunnelMask, bool[] lakeAreaMask,
                                      System.Func<float, float, float> sampleHeight,
                                      List<(Vector3 pos, Quaternion rot, float groundY)> grandstandSpots)
    {
        var env = new GameObject("BiomeEnvironment");
        env.transform.SetParent(parent, false);
        var rng = new System.Random(layout.seed);

        // Külső tenger (Kikötő) vagy partvidéki tó (Tóparti) vízfelület
        if (layout.biome == BiomeType.Harbour || layout.biome == BiomeType.Lakeside)
        {
            var waterPlane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            waterPlane.name = layout.biome == BiomeType.Harbour ? "HarbourSeaWater" : "PerimeterLakeWater";
            waterPlane.layer = 4;
            waterPlane.transform.SetParent(env.transform, false);
            waterPlane.transform.position = new Vector3(b.center.x, layout.biome == BiomeType.Harbour ? -1.35f : -0.85f, b.center.z);
            waterPlane.transform.localScale = new Vector3(170f, 1f, 170f);
            Object.DestroyImmediate(waterPlane.GetComponent<Collider>());
            waterPlane.GetComponent<MeshRenderer>().sharedMaterial = mWater;
        }

        // Stadion reflektorok (lelátók közösen épültek fentebb, sík placcokkal!)
        if (layout.biome == BiomeType.Stadium)
        {
            for (int k = 0; k < 10; k += 2)
            {
                int idx = (k * (n / 10) + 18) % n;
                if (bridgeMask[idx] || tunnelMask[idx] || lakeAreaMask[idx]) continue;
                float side = (k % 2 == 0) ? 1f : -1f;
                BuildStadiumFloodlight(env.transform, pts[idx] - right[idx] * side * (half + 14f), right[idx] * side);
            }
        }
        else if (layout.biome == BiomeType.SnowyAlps)
        {
            for (int i = 0; i < n; i += 14)
            {
                if (bridgeMask[i] || tunnelMask[i] || lakeAreaMask[i]) continue;
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 sp = pts[i] + right[i] * side * (half + 1.6f);
                    Prim(PrimitiveType.Cylinder, "SnowPole", env.transform, sp + Vector3.up * 0.85f, new Vector3(0.09f, 0.85f, 0.09f), mBarRed, false);
                    Prim(PrimitiveType.Cylinder, "SnowPoleTip", env.transform, sp + Vector3.up * 1.55f, new Vector3(0.11f, 0.18f, 0.11f), mSnowCap, false);
                }
            }
        }

        // Égi pálya: fehér felhőpadok a lebegő út körül és alatt!
        if (layout.biome == BiomeType.SkyCloud)
        {
            var cloudFloor = Prim(PrimitiveType.Plane, "LowerCloudDeck", env.transform, new Vector3(b.center.x, 32f, b.center.z), new Vector3(240f, 1f, 240f), mCloud, false);
            for (int cl = 0; cl < 140; cl++)
            {
                float cx = b.min.x - 220f + (float)rng.NextDouble() * (b.size.x + 440f);
                float cz = b.min.z - 220f + (float)rng.NextDouble() * (b.size.z + 440f);
                bool under = cl % 3 == 0;
                if (!under)
                {
                    bool tooClose = false;
                    for (int i = 0; i < n && !tooClose; i += 4)
                        if (Sq(pts[i].x - cx, pts[i].z - cz) < (half + 18f) * (half + 18f)) tooClose = true;
                    if (tooClose) continue;
                }
                float cy = under ? (82f + (float)rng.NextDouble() * 34f) : (126f + (float)rng.NextDouble() * 32f);
                float cw = 26f + (float)rng.NextDouble() * 44f;
                float ch = 8f + (float)rng.NextDouble() * 10f;
                float cd = 22f + (float)rng.NextDouble() * 38f;
                var cloud = new GameObject("CloudBank_" + cl).transform;
                cloud.SetParent(env.transform, false);
                cloud.SetPositionAndRotation(new Vector3(cx, cy, cz), Quaternion.Euler(0, rng.Next(0, 360), 0));
                CreateOrganicMeshGo("PuffA", cloud, Vector3.zero, new Vector3(cw, ch, cd), leafCrownMesh, mCloud);
                CreateOrganicMeshGo("PuffB", cloud, new Vector3(cw * 0.32f, -ch * 0.1f, cd * 0.22f), new Vector3(cw * 0.72f, ch * 0.85f, cd * 0.72f), leafCrownMesh, mCloud);
                CreateOrganicMeshGo("PuffC", cloud, new Vector3(-cw * 0.28f, ch * 0.08f, -cd * 0.18f), new Vector3(cw * 0.65f, ch * 0.80f, cd * 0.65f), leafCrownMesh, mCloud);
            }
            return;
        }

        int targetProps = layout.biome == BiomeType.Stadium ? 42 : (layout.biome == BiomeType.Harbour ? 95 : 580);
        int placed = 0;
        Material[] oakPalette = { mLeavesOak, mLeavesOlive, mLeavesDeep };
        Material[] autumnPalette = { mAutumnRed, mAutumnAmber, mLeavesOlive };
        Material[] containerMats = { mContRed, mContBlue, mContYellow, mContTeal };

        for (int attempt = 0; attempt < 11000 && placed < targetProps; attempt++)
        {
            float x = b.min.x - 160f + (float)rng.NextDouble() * (b.size.x + 320f);
            float z = b.min.z - 160f + (float)rng.NextDouble() * (b.size.z + 320f);
            if (layout.biome == BiomeType.TataCity && x > -25f && x < 265f && z > -50f && z < 185f) continue;

            bool ok = true;
            float minClear = (layout.biome == BiomeType.Harbour || layout.biome == BiomeType.Quarry) ? half + 13.0f : half + 9.0f;
            for (int i = 0; i < n && ok; i += 3)
            {
                float cClear = lakeAreaMask[i] ? 32f : minClear;
                if (Sq(pts[i].x - x, pts[i].z - z) < cClear * cClear) ok = false;
            }
            if (ok && grandstandSpots != null)
            {
                foreach (var gs in grandstandSpots)
                    if (Sq(gs.pos.x - x, gs.pos.z - z) < 22f * 22f) { ok = false; break; }
            }
            if (!ok) continue;

            float ty = sampleHeight(x, z);
            if (bMid >= 0 && ty < -2.0f) continue;

            switch (layout.biome)
            {
                case BiomeType.Harbour:
                    bool inQuay = x > b.min.x - 12f && x < b.max.x + 12f && z > b.min.z - 12f && z < b.max.z + 12f;
                    if (!inQuay) continue;
                    if (placed % 6 == 0)
                        BuildHarbourCrane(env.transform, new Vector3(x, ty, z), rng.Next(0, 4) * 90f, containerMats[placed % 4]);
                    else
                        BuildContainerStack(env.transform, new Vector3(x, ty, z), rng.Next(0, 2) * 90f, rng.Next(1, 4), containerMats, rng);
                    break;

                case BiomeType.Stadium:
                    var tentMat = containerMats[placed % 4];
                    Prim(PrimitiveType.Cube, "PaddockTent_" + placed, env.transform, new Vector3(x, ty + 1.8f, z), new Vector3(6.5f, 3.6f, 6.5f), tentMat, false);
                    Prim(PrimitiveType.Cube, "TentRoof_" + placed, env.transform, new Vector3(x, ty + 3.8f, z), new Vector3(7.0f, 0.5f, 7.0f), mBarWhite, false);
                    break;

                case BiomeType.Quarry:
                    if (placed % 12 == 0)
                    {
                        Prim(PrimitiveType.Cylinder, "QuarrySilo_" + placed, env.transform, new Vector3(x, ty + 7f, z), new Vector3(5.2f, 7.0f, 5.2f), mChromeRust, true);
                        Prim(PrimitiveType.Cube, "Conveyor_" + placed, env.transform, new Vector3(x + 4f, ty + 9f, z), new Vector3(11f, 1.4f, 1.8f), mQuarryOchre, false);
                    }
                    else if (placed % 16 == 0)
                    {
                        Prim(PrimitiveType.Cube, "QuarryContainer_" + placed, env.transform, new Vector3(x, ty + 1.6f, z), new Vector3(6.4f, 3.2f, 2.8f), mQuarryOchre, true)
                            .transform.rotation = Quaternion.Euler(0, rng.Next(0, 360), 0);
                    }
                    else if (placed % 7 == 0)
                    {
                        BuildSpikeCluster(env.transform, new Vector3(x, ty, z), 2.8f + (float)rng.NextDouble() * 2.2f);
                    }
                    else
                    {
                        float rw = 3.5f + (float)rng.NextDouble() * 5.5f;
                        float rh = 2.0f + (float)rng.NextDouble() * 4.5f;
                        CreateOrganicMeshGo("QuarryRock_" + placed, env.transform, new Vector3(x, ty + rh * 0.35f, z), new Vector3(rw, rh, rw * 0.9f), boulderMesh, mRock)
                            .transform.rotation = Quaternion.Euler(rng.Next(-12, 12), rng.Next(0, 360), rng.Next(-12, 12));
                    }
                    break;

                case BiomeType.Lakeside:
                    if (ty < -0.1f)
                    {
                        if (placed % 3 == 0)
                            CreateOrganicMeshGo("CoastSunkenRock_" + placed, env.transform, new Vector3(x, ty + 0.3f, z), new Vector3(2.8f, 1.5f, 2.6f), boulderMesh, mSunkenRock);
                        else
                            BuildWoodenPier(env.transform, new Vector3(x, -0.35f, z), rng.Next(0, 360));
                    }
                    else if (placed % 8 == 0)
                    {
                        CreateOrganicMeshGo("CoastBoulder_" + placed, env.transform, new Vector3(x, ty + 0.5f, z), new Vector3(3.0f, 1.8f, 2.8f), boulderMesh, mRock);
                    }
                    else
                    {
                        BuildBroadleafTree(env.transform, new Vector3(x, ty, z), 8.5f + (float)rng.NextDouble() * 7f, mBirchBark, mLeavesBirch, rng);
                    }
                    break;

                case BiomeType.SnowyAlps:
                    if (placed % 18 == 0)
                        BuildAlpineChalet(env.transform, new Vector3(x, ty, z), rng.Next(0, 360));
                    else if (placed % 9 == 0)
                        CreateOrganicMeshGo("SnowBoulder_" + placed, env.transform, new Vector3(x, ty + 0.6f, z), new Vector3(3.2f, 2.0f, 3.0f), boulderMesh, mSnowCap);
                    else
                        BuildPineTree(env.transform, new Vector3(x, ty, z), 9.5f + (float)rng.NextDouble() * 9.5f, true, rng);
                    break;

                case BiomeType.AutumnMoor:
                    if (placed % 11 == 0)
                        CreateOrganicMeshGo("MoorBoulder_" + placed, env.transform, new Vector3(x, ty + 0.6f, z), new Vector3(3.2f, 1.9f, 3.0f), boulderMesh, mRock);
                    else
                        BuildBroadleafTree(env.transform, new Vector3(x, ty, z), 9.0f + (float)rng.NextDouble() * 8.5f, mTrunk, autumnPalette[rng.Next(autumnPalette.Length)], rng);
                    break;

                case BiomeType.Vineyard:
                    if (placed % 22 == 0)
                        BuildWineCellar(env.transform, new Vector3(x, ty, z), rng.Next(0, 360));
                    else if (placed % 4 == 0)
                        BuildCypressTree(env.transform, new Vector3(x, ty, z), 10f + (float)rng.NextDouble() * 6f);
                    else
                        BuildVineRow(env.transform, new Vector3(x, ty, z));
                    break;

                case BiomeType.Desert:
                    if (placed % 3 == 0)
                    {
                        float rw = 4.2f + (float)rng.NextDouble() * 6.5f;
                        float rh = 3.2f + (float)rng.NextDouble() * 6.8f;
                        CreateOrganicMeshGo("SandstoneMesa_" + placed, env.transform, new Vector3(x, ty + rh * 0.35f, z),
                            new Vector3(rw, rh, rw * 0.9f), boulderMesh, mDesertRock)
                            .transform.rotation = Quaternion.Euler(rng.Next(-10, 10), rng.Next(0, 360), rng.Next(-10, 10));
                    }
                    else if (placed % 3 == 1)
                    {
                        BuildSaguaroCactus(env.transform, new Vector3(x, ty, z), 3.4f + (float)rng.NextDouble() * 2.8f, rng.Next(0, 360));
                    }
                    else
                    {
                        CreateOrganicMeshGo("DesertScrub_" + placed, env.transform, new Vector3(x, ty + 0.6f, z),
                            new Vector3(2.2f, 1.4f, 2.2f), leafCrownMesh, mDesertShrub)
                            .transform.rotation = Quaternion.Euler(0, rng.Next(0, 360), 0);
                    }
                    break;

                default: // Forest & TataCity külterület
                    if (layout.biome == BiomeType.Forest && placed % 24 == 0)
                        BuildFireTower(env.transform, new Vector3(x, ty, z));
                    else if (placed % 15 == 0)
                        BuildSpikeCluster(env.transform, new Vector3(x, ty, z), 2.1f + (float)rng.NextDouble() * 1.8f);
                    else if (placed % 9 == 0)
                        CreateOrganicMeshGo("Boulder_" + placed, env.transform, new Vector3(x, ty + 0.6f, z),
                            new Vector3(2.8f + (float)rng.NextDouble() * 3.6f, 1.8f + (float)rng.NextDouble() * 2.4f, 2.6f + (float)rng.NextDouble() * 3.4f),
                            boulderMesh, mRock);
                    else if (rng.NextDouble() < 0.44)
                        BuildPineTree(env.transform, new Vector3(x, ty, z), 9.0f + (float)rng.NextDouble() * 9.5f, false, rng);
                    else
                        BuildBroadleafTree(env.transform, new Vector3(x, ty, z), 9.0f + (float)rng.NextDouble() * 9.0f, mTrunk, oakPalette[rng.Next(oakPalette.Length)], rng);
                    break;
            }
            placed++;
        }
    }

    static void BuildPineTree(Transform parent, Vector3 pos, float h, bool snowDusted, System.Random rng)
    {
        var tree = new GameObject("PineTree").transform;
        tree.SetParent(parent, false);
        tree.SetPositionAndRotation(pos, Quaternion.Euler(0, rng.Next(0, 360), 0));
        Prim(PrimitiveType.Cylinder, "Trunk", tree, new Vector3(0, h * 0.22f, 0), new Vector3(0.46f, h * 0.22f, 0.46f), mTrunk, false);
        for (int tier = 0; tier < 4; tier++)
        {
            float wTier = h * (0.46f - tier * 0.085f);
            float yTier = h * (0.24f + tier * 0.175f);
            CreateOrganicMeshGo("PineBough_" + tier, tree, new Vector3(0, yTier, 0), new Vector3(wTier, h * 0.30f, wTier), pineTierMesh, mPineMat)
                .transform.localRotation = Quaternion.Euler(0, tier * 33f, 0);
            if (snowDusted && tier >= 1)
                CreateOrganicMeshGo("PineSnow_" + tier, tree, new Vector3(0, yTier + h * 0.04f, 0), new Vector3(wTier * 0.88f, h * 0.22f, wTier * 0.88f), pineTierMesh, mSnowCap)
                    .transform.localRotation = Quaternion.Euler(0, tier * 33f + 12f, 0);
        }
    }

    static void BuildBroadleafTree(Transform parent, Vector3 pos, float h, Material barkMat, Material leafMat, System.Random rng)
    {
        var tree = new GameObject("BroadleafTree").transform;
        tree.SetParent(parent, false);
        tree.SetPositionAndRotation(pos, Quaternion.Euler(0, rng.Next(0, 360), 0));
        Prim(PrimitiveType.Cylinder, "Trunk", tree, new Vector3(0, h * 0.24f, 0), new Vector3(0.46f, h * 0.24f, 0.46f), barkMat, true);
        CreateOrganicMeshGo("CrownMain", tree, new Vector3(0, h * 0.68f, 0), new Vector3(h * 0.62f, h * 0.50f, h * 0.62f), leafCrownMesh, leafMat);
        CreateOrganicMeshGo("CrownL", tree, new Vector3(-h * 0.20f, h * 0.58f, h * 0.14f), new Vector3(h * 0.44f, h * 0.38f, h * 0.44f), leafCrownMesh, leafMat);
        CreateOrganicMeshGo("CrownR", tree, new Vector3(h * 0.20f, h * 0.60f, -h * 0.14f), new Vector3(h * 0.42f, h * 0.38f, h * 0.42f), leafCrownMesh, leafMat);
    }

    static void BuildCypressTree(Transform parent, Vector3 pos, float h)
    {
        var cyp = new GameObject("Cypress").transform;
        cyp.SetParent(parent, false);
        cyp.position = pos;
        Prim(PrimitiveType.Cylinder, "Trunk", cyp, new Vector3(0, h * 0.15f, 0), new Vector3(0.32f, h * 0.15f, 0.32f), mTrunk, false);
        CreateOrganicMeshGo("FoliageLow", cyp, new Vector3(0, h * 0.46f, 0), new Vector3(2.2f, h * 0.62f, 2.2f), leafCrownMesh, mCypressMat);
        CreateOrganicMeshGo("FoliageTop", cyp, new Vector3(0, h * 0.72f, 0), new Vector3(1.5f, h * 0.50f, 1.5f), pineTierMesh, mCypressMat);
    }

    static void BuildVineRow(Transform parent, Vector3 pos)
    {
        var vr = new GameObject("VineRow").transform;
        vr.SetParent(parent, false);
        vr.position = pos;
        Prim(PrimitiveType.Cube, "PostL", vr, new Vector3(-4.5f, 1.0f, 0f), new Vector3(0.16f, 2.0f, 0.16f), mWoodPier, false);
        Prim(PrimitiveType.Cube, "PostR", vr, new Vector3(4.5f, 1.0f, 0f), new Vector3(0.16f, 2.0f, 0.16f), mWoodPier, false);
        CreateOrganicMeshGo("VineHedge", vr, new Vector3(0f, 1.25f, 0f), new Vector3(9.4f, 1.4f, 1.3f), leafCrownMesh, mVineLeaf);
    }

    static void BuildWineCellar(Transform parent, Vector3 pos, float yaw)
    {
        var wc = new GameObject("WineCellar").transform;
        wc.SetParent(parent, false);
        wc.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        Prim(PrimitiveType.Cube, "Body", wc, new Vector3(0, 2.6f, 0), new Vector3(8.5f, 5.2f, 10.5f), mTownCream, true);
        Prim(PrimitiveType.Cube, "Roof", wc, new Vector3(0, 5.8f, 0), new Vector3(9.2f, 1.6f, 11.2f), mRoofTile, false);
    }

    static void BuildAlpineChalet(Transform parent, Vector3 pos, float yaw)
    {
        var ch = new GameObject("AlpineChalet").transform;
        ch.SetParent(parent, false);
        ch.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        Prim(PrimitiveType.Cube, "Body", ch, new Vector3(0, 2.5f, 0), new Vector3(8f, 5f, 9.5f), mWoodPier, true);
        Prim(PrimitiveType.Cube, "SnowRoof", ch, new Vector3(0, 5.7f, 0), new Vector3(9.0f, 1.6f, 10.4f), mSnowCap, false);
    }

    static void BuildWoodenPier(Transform parent, Vector3 pos, float yaw)
    {
        var p = new GameObject("WoodenPier").transform;
        p.SetParent(parent, false);
        p.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        Prim(PrimitiveType.Cube, "Deck", p, new Vector3(0, 0.25f, 0), new Vector3(2.8f, 0.25f, 11f), mWoodPier, false);
        for (float z = -4.5f; z <= 4.5f; z += 4.5f)
            foreach (float x in new[] { -1.1f, 1.1f })
                Prim(PrimitiveType.Cylinder, "Piling", p, new Vector3(x, -0.4f, z), new Vector3(0.22f, 1.0f, 0.22f), mTrunk, false);
    }

    static void BuildContainerStack(Transform parent, Vector3 pos, float yaw, int count, Material[] mats, System.Random rng)
    {
        var st = new GameObject("ContainerStack").transform;
        st.SetParent(parent, false);
        st.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        for (int i = 0; i < count; i++)
            Prim(PrimitiveType.Cube, "Cont_" + i, st, new Vector3(0, 1.35f + i * 2.75f, 0), new Vector3(2.6f, 2.7f, 6.2f), mats[rng.Next(mats.Length)], i == 0);
    }

    static void BuildHarbourCrane(Transform parent, Vector3 pos, float yaw, Material craneMat)
    {
        var cr = new GameObject("HarbourCrane").transform;
        cr.SetParent(parent, false);
        cr.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        foreach (float lx in new[] { -3.5f, 3.5f })
            foreach (float lz in new[] { -3.5f, 3.5f })
                Prim(PrimitiveType.Cube, "Leg", cr, new Vector3(lx, 12f, lz), new Vector3(0.8f, 24f, 0.8f), craneMat, false);
        Prim(PrimitiveType.Cube, "Boom", cr, new Vector3(0, 23f, 5f), new Vector3(4.2f, 2.4f, 28f), craneMat, false);
        Prim(PrimitiveType.Cube, "Cabin", cr, new Vector3(0, 20f, -1f), new Vector3(3.4f, 2.6f, 3.6f), mBarWhite, false);
    }

    static void BuildStadiumFloodlight(Transform parent, Vector3 pos, Vector3 dir)
    {
        var fl = new GameObject("StadiumFloodlight").transform;
        fl.SetParent(parent, false);
        fl.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
        Prim(PrimitiveType.Cylinder, "Pylon", fl, new Vector3(0, 13f, 0), new Vector3(0.8f, 13f, 0.8f), mGantry, true);
        Prim(PrimitiveType.Cube, "LampRack", fl, new Vector3(0, 25f, 0.5f), new Vector3(8.0f, 3.4f, 1.0f), mGantry, false);
        Prim(PrimitiveType.Cube, "LampGlow", fl, new Vector3(0, 25f, 1.05f), new Vector3(7.2f, 2.6f, 0.25f), mLightGlow, false);
    }

    static void BuildSaguaroCactus(Transform parent, Vector3 pos, float h, float yaw)
    {
        var c = new GameObject("SaguaroCactus").transform;
        c.SetParent(parent, false);
        c.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        Prim(PrimitiveType.Cylinder, "MainStem", c, new Vector3(0, h * 0.5f, 0), new Vector3(0.55f, h * 0.5f, 0.55f), mPineMat, true);
        Prim(PrimitiveType.Cylinder, "ArmL", c, new Vector3(-0.65f, h * 0.58f, 0), new Vector3(0.38f, h * 0.24f, 0.38f), mPineMat, false);
        Prim(PrimitiveType.Cylinder, "ArmR", c, new Vector3(0.65f, h * 0.48f, 0), new Vector3(0.38f, h * 0.22f, 0.38f), mPineMat, false);
        for (int sIdx = 0; sIdx < 8; sIdx++)
        {
            float ang = sIdx * 45f;
            float sy = Mathf.Lerp(0.30f * h, 0.90f * h, sIdx / 7f);
            float rad = ang * Mathf.Deg2Rad;
            var sp = CreateOrganicMeshGo($"CactusSpike_{sIdx}", c, new Vector3(Mathf.Cos(rad) * 0.25f, sy, Mathf.Sin(rad) * 0.25f), new Vector3(0.22f, 0.55f, 0.22f), crystalSpikeMesh, mSpikeRock);
            sp.transform.localRotation = Quaternion.Euler(0f, -ang, -75f);
        }
    }

    static void BuildSpikeCluster(Transform parent, Vector3 pos, float scale)
    {
        var sc = new GameObject("SpikeCluster").transform;
        sc.SetParent(parent, false);
        sc.position = pos;
        for (int k = 0; k < 5; k++)
        {
            float ang = k * 72f;
            float tilt = k == 0 ? 0f : 24f + (k % 2) * 12f;
            float offset = k == 0 ? 0f : 0.36f * scale;
            var sp = CreateOrganicMeshGo($"Spike_{k}", sc, new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad) * offset, 0f, Mathf.Sin(ang * Mathf.Deg2Rad) * offset),
                new Vector3(0.75f * scale, (k == 0 ? 1.55f : 1.05f) * scale, 0.75f * scale), crystalSpikeMesh, mSpikeRock);
            sp.transform.localRotation = Quaternion.Euler(Mathf.Sin(ang * Mathf.Deg2Rad) * tilt, ang, Mathf.Cos(ang * Mathf.Deg2Rad) * tilt);
        }
    }

    static void BuildWavingFlag(Transform parent, string name, Vector3 pos, Quaternion rot, float poleH, Material flagMat)
    {
        var fg = new GameObject(name).transform;
        fg.SetParent(parent, false);
        fg.SetPositionAndRotation(pos, rot);
        Prim(PrimitiveType.Cylinder, "FlagPole", fg, new Vector3(0f, poleH * 0.5f, 0f), new Vector3(0.14f, poleH * 0.5f, 0.14f), mChromeRust, false);
        var cloth = new GameObject("FlagCloth");
        cloth.transform.SetParent(fg, false);
        cloth.transform.localPosition = new Vector3(0.05f, poleH - 0.72f, 0f);
        cloth.AddComponent<MeshFilter>().sharedMesh = wavingFlagMesh;
        cloth.AddComponent<MeshRenderer>().sharedMaterial = flagMat;
    }

    static void BuildFireTower(Transform parent, Vector3 pos)
    {
        var ft = new GameObject("ForestLookoutTower").transform;
        ft.SetParent(parent, false);
        ft.position = pos;
        foreach (float lx in new[] { -1.8f, 1.8f })
            foreach (float lz in new[] { -1.8f, 1.8f })
                Prim(PrimitiveType.Cube, "Post", ft, new Vector3(lx, 5.5f, lz), new Vector3(0.35f, 11f, 0.35f), mTrunk, false);
        Prim(PrimitiveType.Cube, "Cabin", ft, new Vector3(0, 11.8f, 0), new Vector3(4.4f, 2.8f, 4.4f), mWoodPier, false);
        Prim(PrimitiveType.Cube, "Roof", ft, new Vector3(0, 13.6f, 0), new Vector3(5.2f, 0.8f, 5.2f), mRoofTile, false);
    }

    static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static float Sq(float x, float z) => x * x + z * z;

    static void ComputeFrames(Vector3[] p, out Vector3[] tan, out Vector3[] right, out float[] curv)
    {
        int n = p.Length;
        tan = new Vector3[n]; right = new Vector3[n]; curv = new float[n];
        for (int i = 0; i < n; i++)
        {
            Vector3 t = p[(i + 1) % n] - p[(i - 1 + n) % n]; t.y = 0;
            tan[i] = t.sqrMagnitude > 1e-6f ? t.normalized : Vector3.forward;
            right[i] = Vector3.Cross(Vector3.up, tan[i]).normalized;
        }
        for (int i = 0; i < n; i++)
            curv[i] = Vector3.Angle(tan[(i - 3 + n) % n], tan[(i + 3) % n]) * Mathf.Deg2Rad / 12f;
    }

    static void AddSkirt(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 outA, Vector3 outB)
    {
        Vector3 oa = a + outA * 5.2f; oa.y = a.y - 1.35f;
        Vector3 ob = b + outB * 5.2f; ob.y = b.y - 1.35f;
        mb.AddQuadDouble(a + Vector3.up * 0.015f, b + Vector3.up * 0.015f, oa, ob);
    }

    static bool IsInRanges(float frac, float[] ranges)
    {
        if (ranges == null) return false;
        for (int i = 0; i + 1 < ranges.Length; i += 2)
            if (frac >= ranges[i] && frac < ranges[i + 1]) return true;
        return false;
    }

    static List<Vector3> SampleLoop(Vector3[] pts, float spacing)
    {
        var dense = new List<Vector3>();
        int n = pts.Length;
        const int steps = 60;
        for (int i = 0; i < n; i++)
        {
            Vector3 p0 = pts[(i - 1 + n) % n], p1 = pts[i], p2 = pts[(i + 1) % n], p3 = pts[(i + 2) % n];
            for (int s = 0; s < steps; s++) dense.Add(CatmullRom(p0, p1, p2, p3, s / (float)steps));
        }
        var result = new List<Vector3> { dense[0] };
        float acc = 0f;
        for (int i = 1; i <= dense.Count; i++)
        {
            Vector3 a = dense[i - 1], bpt = dense[i % dense.Count];
            float d = Vector3.Distance(a, bpt);
            while (acc + d >= spacing && d > 1e-5f)
            {
                float t = (spacing - acc) / d;
                Vector3 p = Vector3.Lerp(a, bpt, t);
                result.Add(p);
                a = p;
                d = Vector3.Distance(a, bpt);
                acc = 0f;
            }
            acc += d;
        }
        if (Vector3.Distance(result[result.Count - 1], result[0]) < spacing * 0.5f)
            result.RemoveAt(result.Count - 1);
        return result;
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    static void Surface(GameObject go, string name, float grip, bool isGravel)
    {
        var ts = go.AddComponent<TrackSurface>();
        ts.maxSpeedKmh = 188f;
        ts.surfaceName = name;
        ts.grip = grip;
        ts.isGravel = isGravel;
    }

    static void FlatText(Transform parent, string text, Vector3 pos, Quaternion rot, float size, Color color)
    {
        var go = new GameObject("Label_" + text);
        go.transform.SetParent(parent, false);
        go.transform.SetLocalPositionAndRotation(pos, rot);
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.characterSize = size * 0.25f;
        tm.fontSize = 64;
        tm.color = color;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null)
        {
            tm.font = font;
            var textShader = Shader.Find("RallyGame/RallyText3D");
            if (textShader != null && font.material != null)
            {
                var mat = new Material(textShader) { mainTexture = font.material.mainTexture, color = color };
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            else
                go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject CreateOrganicMeshGo(string name, Transform parent, Vector3 localPos, Vector3 scale, Mesh mesh, Material mat)
    {
        var go = new GameObject(name);
        if (parent) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static GameObject MakeMeshObject(string name, MeshBuilder mb, Material mat, Transform parent, bool collider)
    {
        var mesh = mb.ToMesh(name);
        string path = $"{GenDir}/{name}.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        go.isStatic = true;
        return go;
    }

    static Material MakeTerrainMat(string name, Shader s, Texture2D tex, Color colA, Color colB, Color cliffCol, float smooth, float snowAmount, float yardGrid, Texture2D bumpTex = null, Texture2D aoTex = null, float causticsMaxY = -999f)
    {
        var m = MakeTrackMat(name, s, tex, Color.white, new Vector2(54f, 54f), smooth, 0.24f, 1f, bumpTex, aoTex, 0.0f);
        if (m.HasProperty("_GroundColA")) m.SetColor("_GroundColA", colA);
        if (m.HasProperty("_GroundColB")) m.SetColor("_GroundColB", colB);
        if (m.HasProperty("_CliffCol")) m.SetColor("_CliffCol", cliffCol);
        if (m.HasProperty("_SnowAmount")) m.SetFloat("_SnowAmount", snowAmount);
        if (m.HasProperty("_YardGrid")) m.SetFloat("_YardGrid", yardGrid);
        if (m.HasProperty("_CausticsMaxY")) m.SetFloat("_CausticsMaxY", causticsMaxY);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MakeTrackMat(string name, Shader s, Texture2D tex, Color col, Vector2 tiling, float smooth, float noiseStr, float isTerrain, Texture2D bumpTex = null, Texture2D aoTex = null, float planarRefl = 0.22f)
    {
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
        else m.shader = s;
        if (tex)
        {
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        }
        if (m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", bumpTex);
        if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", isTerrain > 0.5f ? 0.85f : 1.35f);
        if (m.HasProperty("_OcclusionMap")) m.SetTexture("_OcclusionMap", aoTex);
        if (m.HasProperty("_OcclusionStrength")) m.SetFloat("_OcclusionStrength", 0.85f);
        if (m.HasProperty("_CausticsMaxY")) m.SetFloat("_CausticsMaxY", -999f);
        m.color = col;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Tiling")) m.SetVector("_Tiling", new Vector4(tiling.x, tiling.y, 0, 0));
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_NoiseStrength")) m.SetFloat("_NoiseStrength", noiseStr);
        if (m.HasProperty("_Wetness")) m.SetFloat("_Wetness", 0f);
        if (m.HasProperty("_PlanarReflectivity")) m.SetFloat("_PlanarReflectivity", planarRefl);
        if (m.HasProperty("_UnderwaterCaustics")) m.SetFloat("_UnderwaterCaustics", 0f);
        if (m.HasProperty("_IsTerrain")) m.SetFloat("_IsTerrain", isTerrain);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MakePropMat(string name, Shader s, Texture2D tex, Color col, float smooth, float metallic, Texture2D bumpTex = null, Texture2D roughTex = null, Texture2D metalTex = null, Texture2D aoTex = null, float rimIntensity = 0.35f, float rimPower = 3.2f)
    {
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
        else m.shader = s;
        if (tex)
        {
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        }
        if (m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", bumpTex);
        if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 1.85f);
        if (m.HasProperty("_RoughnessMap")) m.SetTexture("_RoughnessMap", roughTex);
        if (m.HasProperty("_UseRoughnessMap")) m.SetFloat("_UseRoughnessMap", roughTex != null ? 1f : 0f);
        if (m.HasProperty("_MetallicMap")) m.SetTexture("_MetallicMap", metalTex);
        if (m.HasProperty("_UseMetallicMap")) m.SetFloat("_UseMetallicMap", metalTex != null ? 1f : 0f);
        if (m.HasProperty("_OcclusionMap")) m.SetTexture("_OcclusionMap", aoTex);
        if (m.HasProperty("_OcclusionStrength")) m.SetFloat("_OcclusionStrength", 0.90f);
        if (m.HasProperty("_UnderwaterCaustics")) m.SetFloat("_UnderwaterCaustics", 0f);
        m.color = col;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_RimIntensity")) m.SetFloat("_RimIntensity", rimIntensity);
        if (m.HasProperty("_RimPower")) m.SetFloat("_RimPower", rimPower);
        if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MakeFlagMat(string name, Shader s, Texture2D tex)
    {
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
        else m.shader = s;
        if (tex)
        {
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        }
        if (m.HasProperty("_BacklightStrength")) m.SetFloat("_BacklightStrength", 2.15f);
        if (m.HasProperty("_WindAmp")) m.SetFloat("_WindAmp", 0.24f);
        if (m.HasProperty("_RimIntensity")) m.SetFloat("_RimIntensity", 0.55f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void SaveShaderRef(string name, Shader s)
    {
        if (s == null) return;
        string path = $"{Root}/Resources/ShaderRefs/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
        else m.shader = s;
        EditorUtility.SetDirty(m);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = Path.GetFileName(path);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    class MeshBuilder
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> tri = new List<int>();

        public void AddTri(Vector3 a, Vector3 b, Vector3 c)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0.5f, 1)); uv.Add(new Vector2(1, 0));
            tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
        }

        public void AddTriUV(Vector3 a, Vector3 b, Vector3 c, Vector2 uva, Vector2 uvb, Vector2 uvc)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            uv.Add(uva); uv.Add(uvb); uv.Add(uvc);
            tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
        }

        public void AddQuadUV(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float v0, float v1)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            uv.Add(new Vector2(0, v0)); uv.Add(new Vector2(0, v1)); uv.Add(new Vector2(1, v0)); uv.Add(new Vector2(1, v1));
            tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
            tri.Add(i + 2); tri.Add(i + 1); tri.Add(i + 3);
        }

        public void AddQuadDouble(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            AddQuadUV(a, b, c, d, 0, 1);
            AddQuadUV(c, d, a, b, 0, 1);
        }

        public void AddBox(Vector3 c, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            Vector3 p000 = c + new Vector3(-h.x, -h.y, -h.z);
            Vector3 p001 = c + new Vector3(-h.x, -h.y, h.z);
            Vector3 p010 = c + new Vector3(-h.x, h.y, -h.z);
            Vector3 p011 = c + new Vector3(-h.x, h.y, h.z);
            Vector3 p100 = c + new Vector3(h.x, -h.y, -h.z);
            Vector3 p101 = c + new Vector3(h.x, -h.y, h.z);
            Vector3 p110 = c + new Vector3(h.x, h.y, -h.z);
            Vector3 p111 = c + new Vector3(h.x, h.y, h.z);
            AddQuadUV(p000, p001, p010, p011, 0, 1);
            AddQuadUV(p110, p111, p100, p101, 0, 1);
            AddQuadUV(p010, p011, p110, p111, 0, 1);
            AddQuadUV(p100, p101, p000, p001, 0, 1);
            AddQuadUV(p001, p101, p011, p111, 0, 1);
            AddQuadUV(p100, p000, p110, p010, 0, 1);
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(tri, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }
    }
}
