using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Rick és Morty – Multiverzum (Track_12) v1.1.4 szerkesztői pályaépítő:
// - ~2x hosszabb pályarészek mind az 5 dimenzióban + Rickék háza előtti rajt/cél egyenes
// - Solid (ütközős!) talaj a Hub, Microverse, Gazorpazorp és Sikító Nap pályák mellett: le lehet hajtani a pályáról!
// - Szigorú IsClearOfAllRoads ellenőrzés: SEMMILYEN épület / tereptárgy nem kerülhet a pálya közepére!
// - Tiszta KÖR ALAKÚ Rick & Morty portálok (téglalap keret nélkül, 28 fénylő zöld plazmagömbbel!)
// - A 12 feltöltött referencia képhez igazított textúrák, színek, hegyek, szobrok, kőfej és sikító Nap!
public static class RickMortySetup
{
    const string PrefabPath = "Assets/RallyGame/Prefabs/RallyCar.prefab";
    const string ScenePath = "Assets/Scenes/Track_12.unity";
    const string MatDir = "Assets/RallyGame/Generated/RickMortyMats";
    const float RoadW = 19.0f;
    const float Spacing = 3.0f;

    static Shader litShader;
    static Shader unlitShader;
    static readonly List<Transform> floatingList = new List<Transform>();
    static readonly List<Vector3> allRoadCheckPts = new List<Vector3>();

    [MenuItem("Rally/Rick és Morty pálya (Track_12) felépítése")]
    public static void BuildTrack12OnlyAndSave()
    {
        if (!AssetDatabase.IsValidFolder(MatDir))
            AssetDatabase.CreateFolder("Assets/RallyGame/Generated", "RickMortyMats");

        litShader = Shader.Find("RallyGame/RallyStylizedProp")
                 ?? Shader.Find("Universal Render Pipeline/Lit")
                 ?? Shader.Find("Standard");
        unlitShader = Shader.Find("Universal Render Pipeline/Unlit")
                   ?? Shader.Find("Sprites/Default")
                   ?? litShader;
        floatingList.Clear();
        allRoadCheckPts.Clear();

        var carPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (carPrefab == null) { Debug.LogError("Hiányzik a RallyCar.prefab!"); return; }

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("Track_12_RickMorty");
        var env = new GameObject("Environment").transform;
        env.SetParent(root.transform, false);

        // ---------------- 1. 2x hosszabb, tágas pályaszakaszok (széles eltolással!) ----------------
        var hubExitPts = BuildStraight(new Vector3(0f, 0f, 45f), new Vector3(0f, 0f, 165f), Spacing);
        var hubApprPts = BuildStraight(new Vector3(0f, 0f, -135f), new Vector3(0f, 0f, 42f), Spacing);

        Vector3 froopyC = new Vector3(1350f, 22f, 0f);
        var froopyPts = SampleCatmull(new[]
        {
            froopyC + new Vector3(0f, 0f, -310f),
            froopyC + new Vector3(0f, 0f, -210f),
            froopyC + new Vector3(120f, 6f, -110f),
            froopyC + new Vector3(145f, 12f, 0f),
            froopyC + new Vector3(-35f, 16f, 95f),
            froopyC + new Vector3(-150f, 8f, 195f),
            froopyC + new Vector3(-60f, 2f, 305f),
            froopyC + new Vector3(15f, 0f, 395f),
            froopyC + new Vector3(0f, 0f, 465f),
        }, Spacing);

        Vector3 microC = new Vector3(0f, 0f, 1400f);
        var microPts = SampleCatmull(new[]
        {
            microC + new Vector3(0f, 0f, -330f),
            microC + new Vector3(0f, 0f, -220f),
            microC + new Vector3(-135f, 0f, -110f),
            microC + new Vector3(-140f, 0f, 15f),
            microC + new Vector3(25f, 0f, 120f),
            microC + new Vector3(155f, 0f, 225f),
            microC + new Vector3(95f, 0f, 340f),
            microC + new Vector3(-20f, 0f, 425f),
            microC + new Vector3(0f, 0f, 495f),
        }, Spacing);

        Vector3 citadelC = new Vector3(-1400f, 55f, 1400f);
        var citadelPts = SampleCatmull(new[]
        {
            citadelC + new Vector3(0f, 0f, -340f),
            citadelC + new Vector3(0f, 0f, -230f),
            citadelC + new Vector3(140f, 6f, -120f),
            citadelC + new Vector3(160f, 14f, 0f),
            citadelC + new Vector3(-15f, 18f, 115f),
            citadelC + new Vector3(-155f, 10f, 235f),
            citadelC + new Vector3(-90f, 2f, 355f),
            citadelC + new Vector3(15f, 0f, 445f),
            citadelC + new Vector3(0f, 0f, 515f),
        }, Spacing);

        Vector3 gazorpC = new Vector3(-1400f, 0f, 0f);
        var gazorpPts = SampleCatmull(new[]
        {
            gazorpC + new Vector3(0f, 0f, -380f),
            gazorpC + new Vector3(0f, 0f, -235f),
            gazorpC + new Vector3(-155f, 0f, -110f),
            gazorpC + new Vector3(-175f, 0f, 30f),
            gazorpC + new Vector3(15f, 0f, 165f),
            gazorpC + new Vector3(165f, 0f, 290f),
            gazorpC + new Vector3(85f, 0f, 420f),
            gazorpC + new Vector3(0f, 0f, 515f),
        }, Spacing);

        Vector3 sunC = new Vector3(0f, 0f, -1400f);
        var sunPts = SampleCatmull(new[]
        {
            sunC + new Vector3(0f, 0f, -370f),
            sunC + new Vector3(0f, 0f, -220f),
            sunC + new Vector3(135f, 0f, -95f),
            sunC + new Vector3(120f, 0f, 65f),
            sunC + new Vector3(-95f, 0f, 200f),
            sunC + new Vector3(-115f, 0f, 330f),
            sunC + new Vector3(-15f, 0f, 435f),
            sunC + new Vector3(0f, 0f, 520f),
        }, Spacing);

        // Pontlista + globális távolság-ellenőrző lista (ZERO tereptárgy a pálya közepén!)
        var allPts = new List<Vector3>();
        var portalJumpList = new List<int>();
        allPts.AddRange(hubExitPts); portalJumpList.Add(allPts.Count - 1);
        int idxFroopyStart = allPts.Count; allPts.AddRange(froopyPts); portalJumpList.Add(allPts.Count - 1);
        int idxMicroStart = allPts.Count; allPts.AddRange(microPts); portalJumpList.Add(allPts.Count - 1);
        int idxCitadelStart = allPts.Count; allPts.AddRange(citadelPts); portalJumpList.Add(allPts.Count - 1);
        int idxGazorpStart = allPts.Count; allPts.AddRange(gazorpPts); portalJumpList.Add(allPts.Count - 1);
        int idxSunStart = allPts.Count; allPts.AddRange(sunPts); portalJumpList.Add(allPts.Count - 1);
        int idxHubApprStart = allPts.Count; allPts.AddRange(hubApprPts);
        allRoadCheckPts.AddRange(allPts);

        // Útfelületek:
        // - Hub, Microverse, Gazorpazorp, Screaming Sun: NINCS oldalkorlát -> le lehet hajtani a solid talajra!
        // - Froopyland & Citadella: tiszta, keskeny vizuális él / alacsony biztonsági perem a lebegő szakaszokon.
        var hubFull = new List<Vector3>(hubApprPts); hubFull.AddRange(hubExitPts);
        BuildRoadMesh("Road_Hub", root.transform, hubFull.ToArray(), new Color(0.22f, 0.23f, 0.26f), new Color(0.86f, 0.86f, 0.88f), 1.0f, false);
        BuildRoadMesh("Road_Froopyland", root.transform, froopyPts, new Color(0.30f, 0.88f, 0.36f), new Color(1.0f, 0.86f, 0.22f), 1.0f, true);
        BuildRoadMesh("Road_Microverse", root.transform, microPts, new Color(0.22f, 0.32f, 0.26f), new Color(0.50f, 1.0f, 0.32f), 1.0f, false);
        BuildRoadMesh("Road_Citadel", root.transform, citadelPts, new Color(0.18f, 0.25f, 0.32f), new Color(0.18f, 0.94f, 1.0f), 1.0f, true);
        BuildRoadMesh("Road_Gazorpazorp", root.transform, gazorpPts, new Color(0.76f, 0.40f, 0.16f), new Color(0.98f, 0.70f, 0.26f), 0.96f, false);
        BuildRoadMesh("Road_ScreamingSun", root.transform, sunPts, new Color(0.36f, 0.34f, 0.28f), new Color(0.98f, 0.84f, 0.28f), 1.0f, false);

        BuildSmithHouseHub(env);
        BuildFroopyland(env, froopyC, froopyPts);
        BuildMicroverse(env, microC, microPts);
        BuildCitadel(env, citadelC, citadelPts);
        BuildGazorpazorp(env, gazorpC, gazorpPts);
        var sunOrb = BuildScreamingSun(env, sunC, sunPts);

        // 6 tiszta KÖR ALAKÚ Rick & Morty zöld portál!
        string[] names = { "RICKÉK HÁZA", "FROOPYLAND", "MICROVERSE", "CITADELLA", "GAZORPAZORP", "SIKÍTÓ NAP FÖLDJE" };
        BuildCircularPortalPair(root.transform, hubExitPts[hubExitPts.Length - 1], Vector3.forward, froopyPts[0], ForwardOf(froopyPts, 0), froopyPts[2], ForwardOf(froopyPts, 2), idxFroopyStart + 2, 1, names[1]);
        BuildCircularPortalPair(root.transform, froopyPts[froopyPts.Length - 1], ForwardOf(froopyPts, froopyPts.Length - 1), microPts[0], ForwardOf(microPts, 0), microPts[2], ForwardOf(microPts, 2), idxMicroStart + 2, 2, names[2]);
        BuildCircularPortalPair(root.transform, microPts[microPts.Length - 1], ForwardOf(microPts, microPts.Length - 1), citadelPts[0], ForwardOf(citadelPts, 0), citadelPts[2], ForwardOf(citadelPts, 2), idxCitadelStart + 2, 3, names[3]);
        BuildCircularPortalPair(root.transform, citadelPts[citadelPts.Length - 1], ForwardOf(citadelPts, citadelPts.Length - 1), gazorpPts[0], ForwardOf(gazorpPts, 0), gazorpPts[2], ForwardOf(gazorpPts, 2), idxGazorpStart + 2, 4, names[4]);
        BuildCircularPortalPair(root.transform, gazorpPts[gazorpPts.Length - 1], ForwardOf(gazorpPts, gazorpPts.Length - 1), sunPts[0], ForwardOf(sunPts, 0), sunPts[2], ForwardOf(sunPts, 2), idxSunStart + 2, 5, names[5]);
        BuildCircularPortalPair(root.transform, sunPts[sunPts.Length - 1], ForwardOf(sunPts, sunPts.Length - 1), hubApprPts[0], Vector3.forward, hubApprPts[2], Vector3.forward, idxHubApprStart + 2, 0, names[0]);

        var centers = new[]
        {
            Marker(env, "Zone_Hub", new Vector3(0f, 0f, 15f)),
            Marker(env, "Zone_Froopy", froopyC + new Vector3(0f, 0f, 75f)),
            Marker(env, "Zone_Micro", microC + new Vector3(0f, 0f, 75f)),
            Marker(env, "Zone_Citadel", citadelC + new Vector3(0f, 0f, 80f)),
            Marker(env, "Zone_Gazorp", gazorpC + new Vector3(0f, 0f, 65f)),
            Marker(env, "Zone_Sun", sunC + new Vector3(0f, 0f, 75f)),
        };

        var mv = root.AddComponent<RickMortyMultiverse>();
        mv.zoneCenters = centers;
        mv.zoneNames = names;
        mv.floatingItems = floatingList.ToArray();
        mv.sunGlowOrb = sunOrb;

        var path = root.AddComponent<TrackPath>();
        path.trackName = "Rick és Morty";
        path.width = RoadW;
        path.spacing = Spacing;
        path.main = allPts.ToArray();
        path.bridgeMask = new bool[allPts.Count];
        path.tunnelMask = new bool[allPts.Count];
        path.lakeMask = new bool[allPts.Count];
        path.portalJumpIndices = portalJumpList.ToArray();

        var sunGo = new GameObject("Directional Light");
        var sunL = sunGo.AddComponent<Light>();
        sunL.type = LightType.Directional;
        sunL.intensity = 1.70f;
        sunL.color = new Color(1.0f, 0.96f, 0.86f);
        sunL.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(46f, -32f, 0f);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.farClipPlane = 2200f;
        cam.fieldOfView = 56f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.46f, 0.76f, 0.98f);
        camGo.AddComponent<AudioListener>();
        var follow = camGo.AddComponent<CameraFollow>();

        var rm = new GameObject("RaceManager").AddComponent<RaceManager>();
        rm.path = path;
        rm.carPrefab = carPrefab;
        rm.cam = follow;

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == ScenePath))
        {
            list.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Track_12 v1.1.4 felépítve! pts={allPts.Count}");
    }

    static bool IsClearOfAllRoads(Vector3 pos, float extraRadius)
    {
        float minSq = (RoadW * 0.5f + extraRadius + 9.0f);
        minSq *= minSq;
        for (int i = 0; i < allRoadCheckPts.Count; i++)
        {
            float dx = pos.x - allRoadCheckPts[i].x;
            float dz = pos.z - allRoadCheckPts[i].z;
            if (dx * dx + dz * dz < minSq) return false;
        }
        return true;
    }

    // ---------------- 0. Rickék háza (solid fűvel mellette -> le lehet hajtani!) ----------------
    static void BuildSmithHouseHub(Transform env)
    {
        Material grass = SaveMat("HubGrass", new Color(0.28f, 0.66f, 0.24f), 0.12f, false);
        Material wall = SaveMat("HouseCream", new Color(0.94f, 0.90f, 0.72f), 0.18f, false);
        Material roof = SaveMat("HouseBlueRoof", new Color(0.22f, 0.38f, 0.56f), 0.22f, false);
        Material garage = SaveMat("GarageDoor", new Color(0.88f, 0.90f, 0.92f), 0.30f, false);
        Material conc = SaveMat("Driveway", new Color(0.76f, 0.76f, 0.78f), 0.15f, false);
        Material fence = SaveMat("FenceWhite", new Color(0.96f, 0.96f, 0.96f), 0.2f, false);
        Material glass = SaveMat("HouseGlass", new Color(0.32f, 0.58f, 0.80f), 0.85f, false);
        Material trunk = SaveMat("HubTrunk", new Color(0.36f, 0.24f, 0.14f), 0.1f, false);
        Material leaf = SaveMat("HubLeaf", new Color(0.22f, 0.58f, 0.20f), 0.15f, false);
        Material check = SaveMat("StartCheck", new Color(0.96f, 0.96f, 0.96f), 0.2f, true);
        Material portalGreen = SaveMat("StartGreen", new Color(0.36f, 1.0f, 0.28f), 0.1f, true);

        // SOLID füves talaj (y felső lapja -0.05m -> szabadon le lehet hajtani az útról!)
        Part(PrimitiveType.Cube, env, "HubGround", new Vector3(0f, -0.55f, 15f), new Vector3(680f, 1f, 680f), grass, true);

        var house = new GameObject("SmithFamilyHouse").transform;
        house.SetParent(env, false);
        house.localPosition = new Vector3(-34f, 0f, 16f);
        Part(PrimitiveType.Cube, house, "MainBody", new Vector3(0f, 4.2f, 0f), new Vector3(15f, 8.4f, 19f), wall, true);
        Part(PrimitiveType.Cube, house, "RoofMain", new Vector3(0f, 9.6f, 0f), new Vector3(16.6f, 3.0f, 20.6f), roof, false);
        Part(PrimitiveType.Cube, house, "RickGarage", new Vector3(2.2f, 3.0f, -13.5f), new Vector3(11f, 6.0f, 10f), wall, true);
        Part(PrimitiveType.Cube, house, "GarageRoof", new Vector3(2.2f, 6.8f, -13.5f), new Vector3(12.2f, 2.0f, 11.2f), roof, false);
        Part(PrimitiveType.Cube, house, "RickGarageDoor", new Vector3(7.80f, 2.2f, -13.5f), new Vector3(0.2f, 4.4f, 7.6f), garage, false);
        Part(PrimitiveType.Cube, house, "DrivewaySlab", new Vector3(14.5f, 0.01f, -13.5f), new Vector3(14f, 0.05f, 8.8f), conc, false);
        Part(PrimitiveType.Cube, house, "FrontWindowA", new Vector3(7.60f, 5.6f, 3.8f), new Vector3(0.2f, 2.2f, 3.2f), glass, false);
        Part(PrimitiveType.Cube, house, "FrontWindowB", new Vector3(7.60f, 5.6f, -3.8f), new Vector3(0.2f, 2.2f, 3.2f), glass, false);
        Part(PrimitiveType.Cube, house, "FrontDoor", new Vector3(7.60f, 1.8f, 0f), new Vector3(0.2f, 3.6f, 2.0f), roof, false);
        Part(PrimitiveType.Cube, house, "WhiteFenceL", new Vector3(12.0f, 0.9f, 6.5f), new Vector3(0.25f, 1.6f, 18f), fence, true);

        Color[] nCols = { new Color(0.84f, 0.78f, 0.72f), new Color(0.78f, 0.86f, 0.88f), new Color(0.90f, 0.80f, 0.68f) };
        for (int i = 0; i < 8; i++)
        {
            float side = (i % 2 == 0) ? 1f : -1f;
            float z = -105f + (i / 2) * 72f;
            if (side < 0f && Mathf.Abs(z - 16f) < 42f) continue;
            Vector3 hp = new Vector3(side * 42f, 4.0f, z);
            if (!IsClearOfAllRoads(hp, 10f)) continue;
            var nm = SaveMat("NHouse" + i, nCols[i % nCols.Length], 0.15f, false);
            Part(PrimitiveType.Cube, env, "NeighborHouse_" + i, hp, new Vector3(14f, 8f, 14f), nm, true);
            Part(PrimitiveType.Cube, env, "NeighborRoof_" + i, hp + Vector3.up * 5.0f, new Vector3(15.5f, 2.4f, 15.5f), roof, false);
        }
        for (int t = 0; t < 24; t++)
        {
            float side = (t % 2 == 0) ? 1f : -1f;
            Vector3 p = new Vector3(side * (24f + (t % 4) * 6f), 0f, -125f + t * 11.5f);
            if (!IsClearOfAllRoads(p, 5f)) continue;
            Part(PrimitiveType.Cylinder, env, "HubTrunk", p + Vector3.up * 2.2f, new Vector3(0.7f, 2.4f, 0.7f), trunk, true);
            Part(PrimitiveType.Sphere, env, "HubLeaf", p + Vector3.up * 5.6f, Vector3.one * 4.8f, leaf, false);
        }

        Part(PrimitiveType.Cube, env, "FinishLineStripe", new Vector3(0f, 0.04f, 45f), new Vector3(RoadW, 0.05f, 2.4f), check, false);
        Part(PrimitiveType.Cube, env, "FinishPillarL", new Vector3(-RoadW * 0.58f, 4.8f, 45f), new Vector3(1.1f, 9.6f, 1.1f), portalGreen, true);
        Part(PrimitiveType.Cube, env, "FinishPillarR", new Vector3( RoadW * 0.58f, 4.8f, 45f), new Vector3(1.1f, 9.6f, 1.1f), portalGreen, true);
        Part(PrimitiveType.Cube, env, "FinishGantry", new Vector3(0f, 9.2f, 45f), new Vector3(RoadW + 3.6f, 1.6f, 1.2f), check, false);
    }

    // ---------------- 1. Froopyland (froopy_1/2.jpg alapján, lebegő szigetek + csíkos hegyek!) ----------------
    static void BuildFroopyland(Transform env, Vector3 center, Vector3[] pts)
    {
        Material grass = SaveMat("FroopyGrass", new Color(0.36f, 0.92f, 0.28f), 0.14f, false);
        Material rock = SaveMat("FroopyRock", new Color(0.48f, 0.42f, 0.40f), 0.10f, false);
        Material trunk = SaveMat("FroopyTrunk", new Color(0.46f, 0.58f, 0.72f), 0.15f, false);
        Material capRed = SaveMat("FroopyCapRed", new Color(0.90f, 0.28f, 0.34f), 0.18f, false);
        Material capOrg = SaveMat("FroopyCapOrg", new Color(0.98f, 0.58f, 0.22f), 0.18f, false);
        Material capPlum = SaveMat("FroopyCapPlum", new Color(0.62f, 0.26f, 0.36f), 0.18f, false);
        Material miniYel = SaveMat("FroopyMiniYel", new Color(1.0f, 0.90f, 0.22f), 0.2f, true);
        Material mtnTex = SaveTexMat("FroopyMtnStripe", ProceduralTextures.FroopyMountainTex(), Color.white, false, true);
        Material cloud = SaveMat("FroopyCloud", new Color(0.96f, 0.99f, 1.0f), 0.05f, true);

        Color[] rb = { new Color(1f, 0.16f, 0.16f), new Color(1f, 0.56f, 0.08f), new Color(1f, 0.95f, 0.14f), new Color(0.18f, 0.92f, 0.34f), new Color(0.18f, 0.68f, 1f), new Color(0.76f, 0.26f, 0.98f) };
        var rbMats = new Material[6];
        for (int i = 0; i < 6; i++) rbMats[i] = SaveMat("Rainbow_" + i, rb[i], 0.3f, true);

        var r = new System.Random(101);
        for (int i = 0; i < 20; i++)
        {
            float ang = i * Mathf.PI * 2f / 20f;
            float dist = 95f + (float)r.NextDouble() * 195f;
            Vector3 ip = center + new Vector3(Mathf.Cos(ang) * dist, -6f + (float)r.NextDouble() * 44f, 80f + Mathf.Sin(ang) * dist * 1.45f);
            float sz = 28f + (float)r.NextDouble() * 34f;
            if (!IsClearOfAllRoads(ip, sz * 0.65f)) continue;
            var island = new GameObject("FroopyIsland_" + i).transform;
            island.SetParent(env, false); island.position = ip;
            Part(PrimitiveType.Cylinder, island, "TurfTop", Vector3.zero, new Vector3(sz, 3.6f, sz), grass, false);
            Part(PrimitiveType.Sphere, island, "CliffUnder", new Vector3(0f, -7.5f, 0f), new Vector3(sz * 0.88f, 18f, sz * 0.88f), rock, false);
            BuildFroopyMushroom(island, new Vector3(0f, 3.0f, 0f), 1.6f, trunk, capPlum, capRed, capOrg, miniYel);
            if (i % 2 == 0)
            {
                for (int s = 0; s < 6; s++)
                    Part(PrimitiveType.Cube, island, "RainbowFall_" + s, new Vector3((s - 2.5f) * 2.6f, -30f, sz * 0.44f), new Vector3(2.6f, 66f, 0.9f), rbMats[s], false);
            }
            floatingList.Add(island);
        }

        // Szivárványos folyó szalag párhuzamosan az úttól bő távolságban!
        for (int s = 0; s < 6; s++)
        {
            for (int k = 8; k < pts.Length - 10; k += 4)
            {
                Vector3 fwd = ForwardOf(pts, k);
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                Vector3 rp = pts[k] + right * (RoadW * 0.72f + 12f + s * 1.9f) + Vector3.down * 0.35f;
                if (!IsClearOfAllRoads(rp, 1.5f)) continue;
                var seg = Part(PrimitiveType.Cube, env, "RainbowRiver", rp, new Vector3(1.9f, 0.4f, Spacing * 4.6f), rbMats[s], false);
                seg.transform.rotation = Quaternion.LookRotation(fwd);
            }
        }

        for (int k = 10; k < pts.Length - 10; k += 14)
        {
            float side = (k % 28 == 10) ? -1f : 1f;
            Vector3 right = Vector3.Cross(Vector3.up, ForwardOf(pts, k)).normalized;
            Vector3 mp = pts[k] + right * (side * (RoadW * 0.5f + 26f));
            if (!IsClearOfAllRoads(mp, 11f)) continue;
            var baseP = new GameObject("FroopyRoadMush").transform;
            baseP.SetParent(env, false); baseP.position = mp;
            Part(PrimitiveType.Cylinder, baseP, "BaseIsland", new Vector3(0f, -2.2f, 0f), new Vector3(20f, 4.4f, 20f), grass, false);
            BuildFroopyMushroom(baseP, Vector3.zero, 1.15f + (k % 3) * 0.25f, trunk, capPlum, capRed, capOrg, miniYel);
        }

        for (int m = 0; m < 12; m++)
        {
            float a = m * Mathf.PI * 2f / 12f;
            Vector3 hp = center + new Vector3(Mathf.Cos(a) * 440f, 65f, 80f + Mathf.Sin(a) * 520f);
            Part(PrimitiveType.Cylinder, env, "PastelMountain", hp, new Vector3(130f, 150f, 130f), mtnTex, false);
            Part(PrimitiveType.Sphere, env, "PastelPeak", hp + Vector3.up * 145f, new Vector3(105f, 38f, 105f), mtnTex, false);
            Part(PrimitiveType.Sphere, env, "FroopyCloud", center + new Vector3(Mathf.Cos(a) * 320f, 135f, 80f + Mathf.Sin(a) * 360f), new Vector3(78f, 22f, 44f), cloud, false);
        }
    }

    static void BuildFroopyMushroom(Transform parent, Vector3 pos, float sc, Material trunk, Material plum, Material red, Material org, Material yel)
    {
        var g = new GameObject("GiantMushroom").transform;
        g.SetParent(parent, false); g.localPosition = pos; g.localScale = Vector3.one * sc;
        Part(PrimitiveType.Cylinder, g, "Stem", new Vector3(0f, 4.5f, 0f), new Vector3(1.5f, 4.5f, 1.5f), trunk, false);
        Part(PrimitiveType.Sphere, g, "Tier1", new Vector3(0f, 8.2f, 0f), new Vector3(7.6f, 4.2f, 7.6f), plum, false);
        Part(PrimitiveType.Sphere, g, "Tier2", new Vector3(0f, 10.6f, 0f), new Vector3(6.2f, 3.8f, 6.2f), red, false);
        Part(PrimitiveType.Sphere, g, "Tier3", new Vector3(0f, 12.8f, 0f), new Vector3(4.6f, 3.0f, 4.6f), org, false);
        Part(PrimitiveType.Sphere, g, "MiniCap", new Vector3(0f, 15.2f, 0f), new Vector3(1.8f, 1.2f, 1.8f), yel, false);
    }

    // ---------------- 2. Microverse (micro_1/2.jpg alapján + SOLID talaj!) ----------------
    static void BuildMicroverse(Transform env, Vector3 center, Vector3[] pts)
    {
        Material ground = SaveMat("MicroGround", new Color(0.58f, 0.68f, 0.34f), 0.14f, false);
        Material sage = SaveMat("MicroSage", new Color(0.52f, 0.68f, 0.50f), 0.25f, false);
        Material olive = SaveMat("MicroOlive", new Color(0.70f, 0.62f, 0.42f), 0.22f, false);
        Material bronze = SaveMat("MicroBronze", new Color(0.54f, 0.36f, 0.22f), 0.45f, false);
        Material sponge = SaveMat("MicroSponge", new Color(0.90f, 0.82f, 0.34f), 0.12f, false);
        Material glowG = SaveMat("MicroGlowGreen", new Color(0.28f, 1.0f, 0.46f), 0.1f, true);
        Material glowY = SaveMat("MicroGlowYellow", new Color(0.98f, 1.0f, 0.22f), 0.1f, true);
        Material wire = SaveMat("MicroWire", new Color(0.28f, 0.34f, 0.30f), 0.5f, false);

        // SOLID talaj -> le lehet hajtani szabadon a pályáról!
        Part(PrimitiveType.Cube, env, "MicroPlane", new Vector3(center.x, -0.55f, center.z + 80f), new Vector3(1100f, 1f, 1200f), ground, true);

        for (int k = 12; k < pts.Length - 12; k += 24)
        {
            Vector3 fwd = ForwardOf(pts, k);
            Material glow = (k % 48 == 12) ? glowG : glowY;
            var arch = new GameObject("EnergyCorridor").transform;
            arch.SetParent(env, false); arch.position = pts[k]; arch.rotation = Quaternion.LookRotation(fwd);
            // Oszlopok bőven az út szélén kívül!
            Part(PrimitiveType.Cylinder, arch, "PillarL", new Vector3(-RoadW * 0.72f, 6.5f, 0f), new Vector3(1.6f, 6.5f, 1.6f), sage, true);
            Part(PrimitiveType.Cylinder, arch, "PillarR", new Vector3( RoadW * 0.72f, 6.5f, 0f), new Vector3(1.6f, 6.5f, 1.6f), sage, true);
            Part(PrimitiveType.Cube, arch, "EnergyBeam", new Vector3(0f, 12.2f, 0f), new Vector3(RoadW * 1.48f + 2f, 1.4f, 1.4f), glow, false);
            Part(PrimitiveType.Sphere, arch, "NodeL", new Vector3(-RoadW * 0.72f, 12.4f, 0f), Vector3.one * 2.8f, glow, false);
            Part(PrimitiveType.Sphere, arch, "NodeR", new Vector3( RoadW * 0.72f, 12.4f, 0f), Vector3.one * 2.8f, glow, false);
        }

        for (int k = 8; k < pts.Length - 8; k += 12)
        {
            float side = (k % 24 == 8) ? -1f : 1f;
            Vector3 right = Vector3.Cross(Vector3.up, ForwardOf(pts, k)).normalized;
            Vector3 bp = pts[k] + right * (side * (RoadW * 0.5f + 34f));
            if (!IsClearOfAllRoads(bp, 14f)) continue;
            int kind = (k / 12) % 3;
            if (kind == 0)
            {
                float h = 44f + (k % 28);
                Part(PrimitiveType.Capsule, env, "OrganicTower", bp + Vector3.up * (h * 0.5f), new Vector3(15f, h * 0.5f, 15f), sage, true);
                Part(PrimitiveType.Cube, env, "EnergySlot", bp + Vector3.up * (h * 0.5f) - right * (side * 7.6f), new Vector3(0.8f, h * 0.55f, 1.5f), glowG, false);
            }
            else if (kind == 1)
            {
                Part(PrimitiveType.Cylinder, env, "ChessBase", bp + Vector3.up * 7f, new Vector3(16f, 7f, 16f), bronze, true);
                Part(PrimitiveType.Cylinder, env, "ChessMid", bp + Vector3.up * 21f, new Vector3(10f, 10f, 10f), bronze, false);
                Part(PrimitiveType.Sphere, env, "ChessOrb", bp + Vector3.up * 35f, Vector3.one * 12f, bronze, false);
            }
            else
            {
                Part(PrimitiveType.Sphere, env, "SpongeMachine", bp + Vector3.up * 7f, new Vector3(22f, 16f, 20f), sponge, true);
                Part(PrimitiveType.Cube, env, "CablePort", bp + Vector3.up * 9f - right * (side * 10f), new Vector3(2.4f, 4.5f, 7f), wire, false);
            }
        }
        Vector3 stPos = center + new Vector3(-75f, 0f, -155f);
        if (IsClearOfAllRoads(stPos, 16f))
        {
            Part(PrimitiveType.Cube, env, "RickStatuePedestal", stPos + Vector3.up * 15f, new Vector3(18f, 30f, 18f), sage, true);
            Part(PrimitiveType.Capsule, env, "RickStatueBody", stPos + Vector3.up * 44f, new Vector3(8f, 18f, 8f), olive, false);
            Part(PrimitiveType.Sphere, env, "RickStatueHead", stPos + Vector3.up * 66f, new Vector3(10f, 12f, 10f), sage, false);
        }
    }

    // ---------------- 3. Citadel of Ricks (citadel_1..4.jpg alapján!) ----------------
    static void BuildCitadel(Transform env, Vector3 center, Vector3[] pts)
    {
        Material towerTex = SaveTexMat("CitTowerFacade", ProceduralTextures.CitadelTowerTex(), Color.white, false, true);
        Material gold = SaveMat("CitGold", new Color(0.86f, 0.78f, 0.48f), 0.58f, false);
        Material teal = SaveMat("CitTeal", new Color(0.24f, 0.56f, 0.58f), 0.65f, false);
        Material darkSteel = SaveMat("CitDark", new Color(0.14f, 0.20f, 0.26f), 0.65f, false);
        Material neonCyan = SaveMat("CitNeonCyan", new Color(0.16f, 0.96f, 1.0f), 0.1f, true);
        Material bannerMat = SaveFlagMat("CitBanner", ProceduralTextures.CitadelBannerTex());

        int[] tunStarts = { pts.Length / 4, pts.Length * 2 / 3 };
        foreach (int ts in tunStarts)
        {
            for (int k = ts; k < Mathf.Min(pts.Length - 8, ts + 20); k += 2)
            {
                Vector3 fwd = ForwardOf(pts, k);
                var arch = new GameObject("NeonTunnelRib").transform;
                arch.SetParent(env, false); arch.position = pts[k]; arch.rotation = Quaternion.LookRotation(fwd);
                Part(PrimitiveType.Cube, arch, "WallL", new Vector3(-RoadW * 0.62f, 6.2f, 0f), new Vector3(1.2f, 12.4f, Spacing * 2.1f), darkSteel, true);
                Part(PrimitiveType.Cube, arch, "WallR", new Vector3( RoadW * 0.62f, 6.2f, 0f), new Vector3(1.2f, 12.4f, Spacing * 2.1f), darkSteel, true);
                Part(PrimitiveType.Cube, arch, "Roof", new Vector3(0f, 12.4f, 0f), new Vector3(RoadW * 1.24f + 2.4f, 1.0f, Spacing * 2.1f), darkSteel, false);
                Part(PrimitiveType.Cube, arch, "NeonStripL", new Vector3(-RoadW * 0.55f, 6.6f, 0f), new Vector3(0.4f, 10.5f, 0.65f), neonCyan, false);
                Part(PrimitiveType.Cube, arch, "NeonStripR", new Vector3( RoadW * 0.55f, 6.6f, 0f), new Vector3(0.4f, 10.5f, 0.65f), neonCyan, false);
                Part(PrimitiveType.Cube, arch, "NeonStripTop", new Vector3(0f, 11.8f, 0f), new Vector3(RoadW * 1.08f, 0.4f, 0.65f), neonCyan, false);
            }
        }

        for (int k = 8; k < pts.Length - 8; k += 12)
        {
            float side = (k % 24 == 8) ? -1f : 1f;
            Vector3 right = Vector3.Cross(Vector3.up, ForwardOf(pts, k)).normalized;
            Vector3 sp = pts[k] + right * (side * (RoadW * 0.5f + 42f));
            if (!IsClearOfAllRoads(sp, 18f)) continue;
            float h = 95f + (k % 5) * 32f;
            Material m = (k % 24 == 8) ? towerTex : gold;
            Part(PrimitiveType.Cube, env, "CitSkyscraper", sp + Vector3.up * (h * 0.35f - 30f), new Vector3(26f, h, 28f), m, true);
            Part(PrimitiveType.Cube, env, "CitNeonFin", sp + Vector3.up * (h * 0.35f - 30f) - right * (side * 13.4f), new Vector3(0.8f, h * 0.88f, 1.8f), neonCyan, false);
            if (k % 36 == 8)
            {
                var ban = Part(PrimitiveType.Quad, env, "CitadelBanner", sp + Vector3.up * 26f - right * (side * 14.5f), new Vector3(11f, 22f, 1f), bannerMat, false);
                ban.transform.rotation = Quaternion.LookRotation(-right * side, Vector3.up);
            }
        }
        for (int i = 0; i < 4; i++)
        {
            float z = center.z - 120f + i * 165f;
            Part(PrimitiveType.Cube, env, "SkyHighway_" + i, new Vector3(center.x, center.y + 52f + i * 16f, z), new Vector3(440f, 3.6f, 16f), teal, false);
            Part(PrimitiveType.Cube, env, "SkyHighwayNeon_" + i, new Vector3(center.x, center.y + 50f + i * 16f, z), new Vector3(440f, 0.9f, 16.5f), neonCyan, false);
        }
        Vector3 obPos = center + new Vector3(85f, -20f, -155f);
        if (IsClearOfAllRoads(obPos, 18f))
        {
            Part(PrimitiveType.Cylinder, env, "RickObelisk", obPos + Vector3.up * 95f, new Vector3(20f, 105f, 20f), gold, true);
            Part(PrimitiveType.Cube, env, "ObeliskGlow", obPos + Vector3.up * 95f + Vector3.left * 10.5f, new Vector3(1.4f, 165f, 2.5f), neonCyan, false);
        }
    }

    // ---------------- 4. Gazorpazorp (gazorp_1/2.jpg alapján + SOLID sivatag!) ----------------
    static void BuildGazorpazorp(Transform env, Vector3 center, Vector3[] pts)
    {
        Material sandTex = SaveTexMat("GazSandTex", ProceduralTextures.GazorpSandTex(), Color.white, false, true);
        Material mesa = SaveMat("GazMesa", new Color(0.84f, 0.36f, 0.12f), 0.10f, false);
        Material boulder = SaveMat("GazBoulder", new Color(0.76f, 0.28f, 0.12f), 0.12f, false);
        Material plant = SaveMat("GazPlant", new Color(0.32f, 0.42f, 0.24f), 0.12f, false);
        Material pod = SaveMat("GazPod", new Color(0.70f, 0.22f, 0.26f), 0.20f, false);
        Material flagMat = SaveFlagMat("GazFlag", Texture2D.whiteTexture);
        Material stoneHead = SaveTexMat("GazHeadTex", ProceduralTextures.GazorpHeadFaceTex(), Color.white, true, false);
        Material stoneGrey = SaveMat("GazHeadSide", new Color(0.68f, 0.62f, 0.54f), 0.12f, false);

        // SOLID sivatag -> szabadon le lehet hajtani a homokdűnékre!
        Part(PrimitiveType.Cube, env, "GazDesertPlane", new Vector3(center.x, -0.55f, center.z + 65f), new Vector3(1150f, 1f, 1280f), sandTex, true);

        int[] gateIdx = { pts.Length / 4, pts.Length / 2, pts.Length * 3 / 4 };
        foreach (int gi in gateIdx)
        {
            Vector3 fwd = ForwardOf(pts, gi);
            var gate = new GameObject("GazStoneGate").transform;
            gate.SetParent(env, false); gate.position = pts[gi]; gate.rotation = Quaternion.LookRotation(fwd);
            // Oszlopok bőven az úton kívül (RoadW * 0.90f)!
            Part(PrimitiveType.Cube, gate, "GatePillarL", new Vector3(-RoadW * 0.95f, 11f, 0f), new Vector3(10f, 22f, 12f), mesa, true);
            Part(PrimitiveType.Cube, gate, "GatePillarR", new Vector3( RoadW * 0.95f, 11f, 0f), new Vector3(10f, 22f, 12f), mesa, true);
            Part(PrimitiveType.Cube, gate, "GateArch", new Vector3(0f, 19.5f, 0f), new Vector3(RoadW * 1.90f + 10f, 7f, 12f), boulder, false);
        }

        for (int k = 8; k < pts.Length - 8; k += 10)
        {
            float side = (k % 20 == 8) ? -1f : 1f;
            Vector3 right = Vector3.Cross(Vector3.up, ForwardOf(pts, k)).normalized;
            Vector3 p = pts[k] + right * (side * (RoadW * 0.5f + 36f + (k % 3) * 14f));
            if (!IsClearOfAllRoads(p, 22f)) continue;
            if (k % 20 == 8)
            {
                Part(PrimitiveType.Sphere, env, "OrangeDune", p + Vector3.up * -2f, new Vector3(44f, 24f, 40f), sandTex, false);
                Part(PrimitiveType.Cylinder, env, "RockMesa", p + Vector3.up * 20f, new Vector3(22f, 22f, 20f), mesa, true);
            }
            else
            {
                Part(PrimitiveType.Cylinder, env, "AlienStalk", p + Vector3.up * 5f, new Vector3(1.4f, 5.2f, 1.4f), plant, true);
                Part(PrimitiveType.Sphere, env, "AlienPod", p + Vector3.up * 10.5f, Vector3.one * 3.2f, pod, false);
                Part(PrimitiveType.Cylinder, env, "TribalPole", p + right * (side * 8f) + Vector3.up * 8.5f, new Vector3(0.45f, 8.5f, 0.45f), stoneGrey, false);
                Part(PrimitiveType.Cube, env, "TribalBanner", p + right * (side * 8f) + Vector3.up * 14f, new Vector3(0.3f, 6f, 4.4f), flagMat, false);
            }
        }

        var head = new GameObject("FloatingGazorpHead").transform;
        head.SetParent(env, false);
        head.position = center + new Vector3(-35f, 115f, 580f);
        Part(PrimitiveType.Sphere, head, "HeadBulk", Vector3.zero, new Vector3(95f, 108f, 60f), stoneGrey, false);
        Part(PrimitiveType.Quad, head, "HeadFace", new Vector3(0f, 0f, -33f), new Vector3(86f, 98f, 1f), stoneHead, false);
        floatingList.Add(head);
    }

    // ---------------- 5. Screaming Sun Earth (scream_1/2.jpg alapján + SOLID síkság!) ----------------
    static Transform BuildScreamingSun(Transform env, Vector3 center, Vector3[] pts)
    {
        Material plain = SaveMat("SunPlain", new Color(0.58f, 0.64f, 0.34f), 0.08f, false);
        Material mesa = SaveMat("SunMesa", new Color(0.78f, 0.56f, 0.40f), 0.10f, false);
        Material water = SaveWaterMat("SunLake");
        Material sunkenRock = SaveMat("SunkenRockMat", new Color(0.42f, 0.36f, 0.28f), 0.25f, false);
        Material trunk = SaveMat("SunTrunk", new Color(0.44f, 0.36f, 0.22f), 0.1f, false);
        Material cap = SaveMat("SunTreeCap", new Color(0.46f, 0.66f, 0.20f), 0.15f, false);
        Material spot = SaveMat("SunTreeSpot", new Color(0.96f, 0.58f, 0.12f), 0.1f, false);
        Material sunFace = SaveTexMat("ScreamingSunFace", ProceduralTextures.ScreamingSunFaceTex(), Color.white, true, false);
        Material sunHalo = SaveMat("ScreamingSunHalo", new Color(1.0f, 0.84f, 0.32f), 0.05f, true);

        // SOLID síkság -> szabadon le és vissza lehet hajtani az országútra!
        Part(PrimitiveType.Cube, env, "SunPlainGround", new Vector3(center.x, -0.55f, center.z + 75f), new Vector3(1150f, 1f, 1280f), plain, true);

        Vector3 lakeA = center + new Vector3(-115f, -0.02f, 40f);
        Vector3 lakeB = center + new Vector3(135f, -0.02f, 210f);
        if (IsClearOfAllRoads(lakeA, 42f))
        {
            Part(PrimitiveType.Cylinder, env, "SunLakeA", lakeA, new Vector3(95f, 0.12f, 64f), water, false);
            for (int r = 0; r < 6; r++)
                Part(PrimitiveType.Sphere, env, "SunkenRock_" + r, lakeA + new Vector3((r - 2.5f) * 11f, -0.6f, Mathf.Sin(r * 2f) * 14f), new Vector3(8f, 2.2f, 7f), sunkenRock, false);
        }
        if (IsClearOfAllRoads(lakeB, 46f))
        {
            Part(PrimitiveType.Cylinder, env, "SunLakeB", lakeB, new Vector3(110f, 0.12f, 68f), water, false);
            for (int r = 0; r < 6; r++)
                Part(PrimitiveType.Sphere, env, "SunkenRockB_" + r, lakeB + new Vector3((r - 2.5f) * 12f, -0.6f, Mathf.Cos(r * 2f) * 15f), new Vector3(8.5f, 2.2f, 7.5f), sunkenRock, false);
        }

        for (int k = 8; k < pts.Length - 8; k += 12)
        {
            float side = (k % 24 == 8) ? -1f : 1f;
            Vector3 right = Vector3.Cross(Vector3.up, ForwardOf(pts, k)).normalized;
            Vector3 p = pts[k] + right * (side * (RoadW * 0.5f + 38f));
            if (!IsClearOfAllRoads(p, 20f)) continue;
            if (k % 36 == 8)
                Part(PrimitiveType.Cylinder, env, "SunMesaRock", p + Vector3.up * 22f, new Vector3(44f, 28f, 34f), mesa, true);
            else
            {
                Part(PrimitiveType.Cylinder, env, "SunTreeTrunk", p + Vector3.up * 4f, new Vector3(1.1f, 4.0f, 1.1f), trunk, true);
                Part(PrimitiveType.Sphere, env, "SunTreeCrown", p + Vector3.up * 9.0f, new Vector3(12f, 4.6f, 12f), cap, false);
                Part(PrimitiveType.Sphere, env, "SunTreeSpot", p + Vector3.up * 10.6f + right * 2f, new Vector3(2.2f, 1.4f, 2.2f), spot, false);
            }
        }

        var sunRoot = new GameObject("GiantScreamingSun").transform;
        sunRoot.SetParent(env, false);
        sunRoot.position = center + new Vector3(0f, 155f, 680f);
        Part(PrimitiveType.Sphere, sunRoot, "SunHaloOrb", Vector3.zero, new Vector3(220f, 220f, 58f), sunHalo, false);
        Part(PrimitiveType.Quad, sunRoot, "SunFaceQuad", new Vector3(0f, 0f, -33f), new Vector3(208f, 208f, 1f), sunFace, false);
        return sunRoot;
    }

    // ---------------- Tiszta KÖR ALAKÚ Rick & Morty portálkapuk ----------------
    static void BuildCircularPortalPair(Transform parent, Vector3 entryPos, Vector3 entryFwd, Vector3 entryDestVis, Vector3 entryDestFwd,
        Vector3 exitPos, Vector3 exitFwd, int exitIdx, int targetZone, string targetName)
    {
        Material portalTexMat = SaveTexMat("PortalGreenMat", ProceduralTextures.GreenPortalTex(), Color.white, true, false);
        Material rimMat = SaveMat("PortalRimNeon", new Color(0.32f, 1.0f, 0.28f), 0.1f, true);
        float pRadius = RoadW * 0.44f; // ~8.36m sugarú körportál!

        var gate = new GameObject($"PortalGate_to_{targetZone}");
        gate.transform.SetParent(parent, false);
        gate.transform.SetPositionAndRotation(entryPos + Vector3.up * (pRadius * 0.68f), Quaternion.LookRotation(entryFwd, Vector3.up));
        var swirl = Part(PrimitiveType.Quad, gate.transform, "PortalSwirl", Vector3.zero, new Vector3(pRadius * 2.0f, pRadius * 2.0f, 1f), portalTexMat, false);

        // 28 világító zöld plazmagömb tökéletes KÖR-ben (SEMMI téglalap keret!)
        int ringCount = 28;
        for (int i = 0; i < ringCount; i++)
        {
            float a = i * Mathf.PI * 2f / ringCount;
            Vector3 rp = new Vector3(Mathf.Cos(a) * pRadius * 0.94f, Mathf.Sin(a) * pRadius * 0.94f, 0f);
            Part(PrimitiveType.Sphere, gate.transform, "PortalBead", rp, Vector3.one * 0.95f, rimMat, false);
        }

        var trig = gate.AddComponent<SphereCollider>();
        trig.isTrigger = true;
        trig.center = Vector3.zero;
        trig.radius = pRadius * 0.92f;

        var pg = gate.AddComponent<MultiversePortalGate>();
        pg.targetZoneIdx = targetZone;
        pg.targetZoneName = targetName;
        pg.exitPathIndex = exitIdx;
        pg.exitPos = exitPos;
        pg.exitForward = exitFwd;
        pg.roadWidth = RoadW;
        pg.swirlVisual = swirl.transform;

        // Érkező vizuális körportál az új világ elején
        var arr = new GameObject($"ArrivalPortal_{targetZone}");
        arr.transform.SetParent(parent, false);
        arr.transform.SetPositionAndRotation(entryDestVis + Vector3.up * (pRadius * 0.68f) - entryDestFwd * 2.2f, Quaternion.LookRotation(entryDestFwd, Vector3.up));
        Part(PrimitiveType.Quad, arr.transform, "ArrivalSwirl", Vector3.zero, new Vector3(pRadius * 2.0f, pRadius * 2.0f, 1f), portalTexMat, false);
        for (int i = 0; i < ringCount; i++)
        {
            float a = i * Mathf.PI * 2f / ringCount;
            Vector3 rp = new Vector3(Mathf.Cos(a) * pRadius * 0.94f, Mathf.Sin(a) * pRadius * 0.94f, 0f);
            Part(PrimitiveType.Sphere, arr.transform, "ArrBead", rp, Vector3.one * 0.85f, rimMat, false);
        }
    }

    static void BuildRoadMesh(string name, Transform parent, Vector3[] pts, Color roadCol, Color curbCol, float grip, bool addFloatingGuard)
    {
        int n = pts.Length;
        float half = RoadW * 0.5f;
        var verts = new Vector3[n * 2];
        var uvs = new Vector2[n * 2];
        var tris = new int[(n - 1) * 6];
        for (int i = 0; i < n; i++)
        {
            Vector3 fwd = ForwardOf(pts, i);
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            verts[i * 2] = pts[i] - right * half;
            verts[i * 2 + 1] = pts[i] + right * half;
            uvs[i * 2] = new Vector2(0f, i * 0.25f);
            uvs[i * 2 + 1] = new Vector2(1f, i * 0.25f);
            if (i < n - 1)
            {
                int ti = i * 6;
                int v0 = i * 2, v1 = v0 + 1, v2 = v0 + 2, v3 = v0 + 3;
                tris[ti] = v0; tris[ti + 1] = v2; tris[ti + 2] = v1;
                tris[ti + 3] = v1; tris[ti + 4] = v2; tris[ti + 5] = v3;
            }
        }
        var mesh = new Mesh { name = name + "_Mesh" };
        mesh.vertices = verts; mesh.uv = uvs; mesh.triangles = tris;
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, $"{MatDir}/{name}_Mesh.asset");

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = SaveRoadSurfaceMat(name, roadCol, curbCol);
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        var ts = go.AddComponent<TrackSurface>();
        ts.surfaceName = name; ts.grip = grip; ts.maxSpeedKmh = 215f;

        // Ahol talaj van az út mellett (addFloatingGuard == false), a szegély CSAK festett lapos csík (collider nélkül!) -> le lehet hajtani!
        Material cMat = SaveMat(name + "_Curb", curbCol, 0.25f, false);
        for (int i = 0; i < n - 1; i += 2)
        {
            Vector3 fwd = ForwardOf(pts, i);
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 mid = (pts[i] + pts[Mathf.Min(n - 1, i + 2)]) * 0.5f;
            float segLen = Vector3.Distance(pts[i], pts[Mathf.Min(n - 1, i + 2)]) + 0.5f;
            float h = addFloatingGuard ? 1.2f : 0.04f;
            foreach (float s in new[] { -1f, 1f })
            {
                var curb = Part(PrimitiveType.Cube, go.transform, "Curb", mid + right * (s * (half + 0.45f)) + Vector3.up * (addFloatingGuard ? h * 0.5f - 0.1f : 0.01f), new Vector3(0.9f, h, segLen), cMat, addFloatingGuard);
                curb.transform.rotation = Quaternion.LookRotation(fwd);
            }
        }
    }

    static Transform Marker(Transform parent, string name, Vector3 pos)
    {
        var g = new GameObject(name).transform;
        g.SetParent(parent, false); g.position = pos;
        return g;
    }

    static Vector3 ForwardOf(Vector3[] pts, int i)
    {
        int a = Mathf.Max(0, i - 1), b = Mathf.Min(pts.Length - 1, i + 1);
        Vector3 d = pts[b] - pts[a]; d.y = 0f;
        return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward;
    }

    static Vector3[] BuildStraight(Vector3 a, Vector3 b, float step)
    {
        float len = Vector3.Distance(a, b);
        int cnt = Mathf.Max(2, Mathf.RoundToInt(len / step) + 1);
        var arr = new Vector3[cnt];
        for (int i = 0; i < cnt; i++) arr[i] = Vector3.Lerp(a, b, i / (float)(cnt - 1));
        return arr;
    }

    static Vector3[] SampleCatmull(Vector3[] ctrl, float step)
    {
        var raw = new List<Vector3>();
        for (int i = 0; i < ctrl.Length - 1; i++)
        {
            Vector3 p0 = ctrl[Mathf.Max(0, i - 1)];
            Vector3 p1 = ctrl[i];
            Vector3 p2 = ctrl[i + 1];
            Vector3 p3 = ctrl[Mathf.Min(ctrl.Length - 1, i + 2)];
            int sub = 28;
            for (int j = 0; j < sub; j++)
            {
                float t = j / (float)sub;
                float t2 = t * t, t3 = t2 * t;
                Vector3 p = 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
                raw.Add(p);
            }
        }
        raw.Add(ctrl[ctrl.Length - 1]);
        var outPts = new List<Vector3> { raw[0] };
        float acc = 0f;
        for (int i = 1; i < raw.Count; i++)
        {
            acc += Vector3.Distance(raw[i - 1], raw[i]);
            if (acc >= step) { outPts.Add(raw[i]); acc = 0f; }
        }
        if (Vector3.Distance(outPts[outPts.Count - 1], raw[raw.Count - 1]) > 0.5f) outPts.Add(raw[raw.Count - 1]);
        return outPts.ToArray();
    }

    static GameObject Part(PrimitiveType t, Transform parent, string name, Vector3 pos, Vector3 sc, Material m, bool solid)
    {
        var g = GameObject.CreatePrimitive(t);
        g.name = name;
        if (!solid) { var c = g.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c); }
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = sc;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    static Material SaveMat(string name, Color c, float smooth, bool unlit)
    {
        string path = $"{MatDir}/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        var m = new Material(unlit ? unlitShader : litShader) { color = c };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material SaveTexMat(string name, Texture2D tex, Color tint, bool unlit, bool repeat)
    {
        string texPath = $"{MatDir}/{name}.png";
        System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(texPath);
        var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (imp != null)
        {
            imp.alphaIsTransparency = !repeat;
            imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.SaveAndReimport();
        }
        var savedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

        string path = $"{MatDir}/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        Shader sh = unlit ? (Shader.Find("Sprites/Default") ?? unlitShader) : litShader;
        var m = new Material(sh) { mainTexture = savedTex, color = tint };
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", savedTex);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
        if (repeat)
        {
            m.mainTextureScale = new Vector2(4f, 4f);
            if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", new Vector2(4f, 4f));
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material SaveRoadSurfaceMat(string name, Color roadCol, Color lineCol)
    {
        var tex = ProceduralTextures.RmRoadTex(name, roadCol, lineCol);
        string texPath = $"{MatDir}/{name}_Road.png";
        System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(texPath);
        var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (imp != null) { imp.wrapMode = TextureWrapMode.Repeat; imp.SaveAndReimport(); }
        var savedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

        Shader sh = Shader.Find("RallyGame/RallyTrackSurface") ?? litShader;
        string path = $"{MatDir}/{name}_Mat.mat";
        var m = new Material(sh) { mainTexture = savedTex, color = Color.white };
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", savedTex);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 1.35f);
        if (m.HasProperty("_OcclusionStrength")) m.SetFloat("_OcclusionStrength", 0.82f);
        if (m.HasProperty("_PlanarReflectivity")) m.SetFloat("_PlanarReflectivity", 0.30f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.32f);
        if (m.HasProperty("_RimIntensity")) m.SetFloat("_RimIntensity", 0.36f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material SaveWaterMat(string name)
    {
        Shader sh = Shader.Find("RallyGame/RallyWater") ?? litShader;
        string path = $"{MatDir}/{name}.mat";
        var m = new Material(sh);
        if (m.HasProperty("_CausticsIntensity")) m.SetFloat("_CausticsIntensity", 1.2f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.95f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material SaveFlagMat(string name, Texture2D tex)
    {
        Texture2D savedTex = tex;
        if (tex != Texture2D.whiteTexture)
        {
            string texPath = $"{MatDir}/{name}.png";
            System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(texPath);
            var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (imp != null) { imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport(); }
            savedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }
        Shader sh = Shader.Find("RallyGame/RallyFlag") ?? litShader;
        string path = $"{MatDir}/{name}.mat";
        var m = new Material(sh) { mainTexture = savedTex, color = Color.white };
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", savedTex);
        if (m.HasProperty("_BacklightStrength")) m.SetFloat("_BacklightStrength", 2.0f);
        if (m.HasProperty("_RimIntensity")) m.SetFloat("_RimIntensity", 0.65f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
