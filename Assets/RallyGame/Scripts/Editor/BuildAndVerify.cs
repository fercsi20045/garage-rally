using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildAndVerify
{
    public static void RunAll()
    {
        Directory.CreateDirectory("Logs");
        RallySetup.BuildAll();
        CaptureVerificationShots();
        BuildStandalone();
    }

    public static void CaptureVerificationShots()
    {
        Directory.CreateDirectory("Logs");

        // 1. Garázs: Mindkét oldal kerekei & LED csarnok
        EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity", OpenSceneMode.Single);
        var menu = Object.FindAnyObjectByType<MainMenu>();
        var testStyle = new CarStyle
        {
            carModel = CarModels.IndexOf("drift-s15"),
            bodyColor = new Color(0.88f, 0.12f, 0.10f),
            pattern = 1,
            patternColor = Color.white,
            accentColor = new Color(1f, 0.80f, 0.10f),
            paintFinish = 1,
            spoilerStyle = 3,
            frontSplitter = true,
            mudFlaps = false,
            wheelStyle = 1,
            wheelColor = new Color(0.95f, 0.80f, 0.12f),
            avatar = 4,
            helmet = false,
            suitColor = new Color(0.18f, 0.56f, 0.22f),
        };
        RenderGarageAngle(menu, testStyle, 62f, 8.2f, "Logs/Verify_Garage_Left.png");
        RenderGarageAngle(menu, testStyle, -62f, 8.2f, "Logs/Verify_Garage_Right.png");

        // 2. 4 új egyedi jármű bemutatója a garázsban: Batmobil, Stricis Lowrider, Halottaskocsi (koporsóval!), Vadász Terepjáró (szarvassal!)
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RallyGame/Prefabs/RallyCar.prefab");
        if (menu && menu.showCar && prefab)
        {
            string[] newCars = { "batmobile", "lowrider", "hearse", "hunter-car" };
            var spawned = new GameObject[newCars.Length];
            for (int i = 0; i < newCars.Length; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.transform.position = new Vector3(-4.6f + i * 3.05f, 0.28f, -0.5f);
                go.transform.rotation = Quaternion.Euler(0, 198f, 0);
                var st = testStyle.Clone();
                st.carModel = CarModels.IndexOf(newCars[i]);
                if (newCars[i] == "lowrider") { st.bodyColor = new Color(0.96f, 0.74f, 0.16f); st.paintFinish = 1; st.pattern = 0; }
                else if (newCars[i] == "hunter-car") { st.bodyColor = new Color(0.22f, 0.32f, 0.16f); st.pattern = 0; }
                else if (newCars[i] == "hearse") { st.bodyColor = new Color(0.11f, 0.11f, 0.13f); st.pattern = 0; }
                else if (newCars[i] == "batmobile") { st.bodyColor = new Color(0.04f, 0.04f, 0.05f); st.paintFinish = 0; st.pattern = 0; }
                CarPaint.Apply(go, st, true);
                spawned[i] = go;
            }
            menu.showCar.gameObject.SetActive(false);
            if (menu.driverStandAnchor) menu.driverStandAnchor.gameObject.SetActive(false);
            var cam = Camera.main;
            cam.transform.position = new Vector3(0.1f, 3.1f, -9.8f);
            cam.transform.LookAt(new Vector3(0.1f, 1.0f, -0.5f));
            RenderCamToPng(cam, "Logs/Verify_NewVehicles.png", 1280, 720);

            // Közeli részletkép az őzről (Hunter 4x4, x=4.55) és az arany Lowrider tigrismintás üléseiről (x=-1.55)
            cam.transform.position = new Vector3(5.6f, 2.35f, -3.5f);
            cam.transform.LookAt(new Vector3(4.25f, 1.35f, -1.1f));
            RenderCamToPng(cam, "Logs/Verify_HunterDeer.png", 1280, 720);

            cam.transform.position = new Vector3(-2.65f, 2.15f, -3.4f);
            cam.transform.LookAt(new Vector3(-1.55f, 0.85f, -0.4f));
            RenderCamToPng(cam, "Logs/Verify_Lowrider_Tiger.png", 1280, 720);
            foreach (var g in spawned) if (g) Object.DestroyImmediate(g);

            // 2a. Zuhanykád + 1966-os Batmobil közelről (3/4-es elülső nézet)
            {
                string[] ids = { "bathtub", "batmobile" };
                var pair = new GameObject[2];
                for (int i = 0; i < 2; i++)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    go.transform.position = new Vector3(-3.6f + i * 7.2f, 0.28f, -0.5f);
                    go.transform.rotation = Quaternion.Euler(0, 152f, 0);
                    var st = testStyle.Clone();
                    st.carModel = CarModels.IndexOf(ids[i]);
                    st.bodyColor = i == 0 ? new Color(0.95f, 0.96f, 0.98f) : new Color(0.04f, 0.04f, 0.05f);
                    st.paintFinish = i == 0 ? 1 : 0;
                    st.pattern = 0;
                    CarPaint.Apply(go, st, true);
                    pair[i] = go;
                }
                cam.transform.position = new Vector3(-6.7f, 2.4f, -5.6f);
                cam.transform.LookAt(new Vector3(-3.6f, 0.95f, -0.5f));
                RenderCamToPng(cam, "Logs/Verify_Bathtub.png", 1280, 720);
                cam.transform.position = new Vector3(0.6f, 1.9f, -6.1f);
                cam.transform.LookAt(new Vector3(3.6f, 0.7f, -0.5f));
                RenderCamToPng(cam, "Logs/Verify_Batmobile66.png", 1280, 720);
                cam.transform.position = new Vector3(7.8f, 1.5f, 4.2f);
                cam.transform.LookAt(new Vector3(3.6f, 0.75f, -0.5f));
                RenderCamToPng(cam, "Logs/Verify_Batmobile66_Rear.png", 1280, 720);
                foreach (var g in pair) if (g) Object.DestroyImmediate(g);
            }

            // 2b. Zárt tetejű rally/drift/verseny/busz felnik & fejtér-ellenőrzés (ZERO kilógó fej + méretarányos kerekek!)
            string[] closedCars = { "wrc-rally1", "suv", "race", "battle-bus" };
            var closedGo = new GameObject[closedCars.Length];
            for (int i = 0; i < closedCars.Length; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.transform.position = new Vector3(-5.1f + i * 3.4f, 0.28f, -0.5f);
                go.transform.rotation = Quaternion.Euler(0, 148f, 0);
                var st = testStyle.Clone();
                st.carModel = CarModels.IndexOf(closedCars[i]);
                if (closedCars[i] == "battle-bus") { st.bodyColor = new Color(0.11f, 0.38f, 0.82f); st.pattern = 0; }
                CarPaint.Apply(go, st, true);
                closedGo[i] = go;
            }
            cam.transform.position = new Vector3(0.2f, 2.75f, -9.6f);
            cam.transform.LookAt(new Vector3(0.2f, 1.15f, -0.5f));
            RenderCamToPng(cam, "Logs/Verify_ClosedRoof_And_Wheels.png", 1280, 720);
            foreach (var g in closedGo) if (g) Object.DestroyImmediate(g);

            menu.showCar.gameObject.SetActive(true);
            if (menu.driverStandAnchor) menu.driverStandAnchor.gameObject.SetActive(true);
        }

        // 3. Tata – Kossuth tér + lelátó közeli nézet szurkolókkal
        EditorSceneManager.OpenScene("Assets/Scenes/Track_9.unity", OpenSceneMode.Single);
        var rmTata = Object.FindAnyObjectByType<RaceManager>();
        if (rmTata && rmTata.carPrefab && rmTata.path)
        {
            rmTata.path.Prepare();
            ResetWeatherVisuals(false);
            var car = (GameObject)PrefabUtility.InstantiatePrefab(rmTata.carPrefab);
            car.transform.SetPositionAndRotation(new Vector3(45f, 0.5f, 0f), Quaternion.Euler(0, 90f, 0));
            CarPaint.Apply(car, testStyle, true);
            var cam = Camera.main;
            cam.transform.position = new Vector3(12f, 16f, -18f);
            cam.transform.LookAt(new Vector3(155f, 8f, 65f));
            RenderCamToPng(cam, "Logs/Verify_Track9_Tata.png", 1280, 720);
            Object.DestroyImmediate(car);
        }

        // 4. Égi Versenypálya ugrató + Battle Bus + lelátó szurkolók & eldobott banán
        EditorSceneManager.OpenScene("Assets/Scenes/Track_10.unity", OpenSceneMode.Single);
        var rmSky = Object.FindAnyObjectByType<RaceManager>();
        if (rmSky && rmSky.carPrefab && rmSky.path)
        {
            rmSky.path.Prepare();
            ResetWeatherVisuals(false);
            int pIdx = 14;
            Vector3 p = rmSky.path.main[pIdx];
            Vector3 t = rmSky.path.tangents[pIdx];
            var bus = (GameObject)PrefabUtility.InstantiatePrefab(rmSky.carPrefab);
            bus.transform.SetPositionAndRotation(p + Vector3.up * 0.4f, Quaternion.LookRotation(t));
            var busSt = testStyle.Clone();
            busSt.carModel = CarModels.IndexOf("battle-bus");
            CarPaint.Apply(bus, busSt, true);

            var stand = Object.FindAnyObjectByType<GrandstandSpectators>();
            if (stand)
                BananaHazard.SpawnThrown(p + Vector3.Cross(Vector3.up, t) * 3f + Vector3.up * 0.1f, p + Vector3.Cross(Vector3.up, t) * 3f + Vector3.up * 0.1f);

            var cam = Camera.main;
            cam.transform.position = p - t * 11f + Vector3.up * 5.8f;
            cam.transform.LookAt(p + t * 26f + Vector3.up * 2.2f);
            RenderCamToPng(cam, "Logs/Verify_Track10_Sky.png", 1280, 720);

            // Közeli kép az Égi pálya ugratóról
            var arch = GameObject.Find("SkyJumpHeader");
            if (arch)
            {
                Vector3 ap = arch.transform.position;
                Vector3 af = arch.transform.forward;
                cam.transform.position = ap - af * 36f + Vector3.up * 6.5f;
                cam.transform.LookAt(ap + Vector3.up * 1.5f);
                RenderCamToPng(cam, "Logs/Verify_SkyJump.png", 1280, 720);
            }
            Object.DestroyImmediate(bus);
        }

        // 5. Híd-átmenet és szurkolói lelátó közeli ellenőrzése (Track_0)
        EditorSceneManager.OpenScene("Assets/Scenes/Track_0.unity", OpenSceneMode.Single);
        var rm0 = Object.FindAnyObjectByType<RaceManager>();
        if (rm0 && rm0.path)
        {
            rm0.path.Prepare();
            int bs = FindFirstMask(rm0.path.bridgeMask, 0);
            if (bs >= 3)
            {
                Vector3 p = rm0.path.main[rm0.path.Wrap(bs - 3)];
                Vector3 t = rm0.path.tangents[rm0.path.Wrap(bs - 3)];
                var cam = Camera.main;
                cam.transform.position = p - t * 6.5f + Vector3.up * 2.8f;
                cam.transform.LookAt(rm0.path.main[bs] + t * 10f + Vector3.up * 0.6f);
                RenderCamToPng(cam, "Logs/Verify_Bridge_Transition.png", 1280, 720);
            }
            var gs = Object.FindAnyObjectByType<GrandstandSpectators>();
            if (gs)
            {
                var cam = Camera.main;
                Vector3 gp = gs.transform.position;
                Vector3 gf = gs.transform.forward;
                cam.transform.position = gp + gf * 18f + Vector3.up * 6.5f;
                cam.transform.LookAt(gp + Vector3.up * 3.0f);
                RenderCamToPng(cam, "Logs/Verify_Grandstand_Spectators.png", 1280, 720);
            }

            // 6. Hátulról megvilágított zászlók + króm-rozsda + repedezett szikla + tüskék + planar tükörkép (Track_0 rajt/esős pálya!)
            ResetWeatherVisuals(true);
            if (rm0.carPrefab)
            {
                var c1 = (GameObject)PrefabUtility.InstantiatePrefab(rm0.carPrefab);
                var c2 = (GameObject)PrefabUtility.InstantiatePrefab(rm0.carPrefab);
                Vector3 pStart = rm0.path.main[4];
                Vector3 tStart = rm0.path.tangents[4];
                Vector3 rStart = Vector3.Cross(Vector3.up, tStart);
                c1.transform.SetPositionAndRotation(pStart - rStart * 2.2f + Vector3.up * 0.45f, Quaternion.LookRotation(tStart));
                c2.transform.SetPositionAndRotation(pStart + rStart * 2.4f + tStart * 3.0f + Vector3.up * 0.45f, Quaternion.LookRotation(tStart));
                CarPaint.Apply(c1, testStyle, true);
                var batSt = testStyle.Clone(); batSt.carModel = CarModels.IndexOf("batmobile");
                CarPaint.Apply(c2, batSt, true);

                var cam = Camera.main;
                cam.transform.position = rm0.path.main[14] + Vector3.up * 3.8f - rStart * 4.5f;
                cam.transform.LookAt(rm0.path.main[0] + Vector3.up * 3.9f);
                RenderCamToPng(cam, "Logs/Verify_Flags_And_Planar.png", 1280, 720, pStart.y - 0.02f);

                // Szikla repedések + króm/rozsda hordók + tüske rim-light közeli felvétel (nappali fényben)
                ResetWeatherVisuals(false);
                var boulder = GameObject.Find("CrackedShowcaseBoulder");
                if (boulder)
                {
                    Vector3 bp = boulder.transform.position;
                    cam.transform.position = bp + rStart * 7.8f - tStart * 2.5f + Vector3.up * 1.8f;
                    cam.transform.LookAt(bp + Vector3.up * 0.2f + tStart * 2.6f);
                    RenderCamToPng(cam, "Logs/Verify_Boulders_ChromeRust_Spikes.png", 1280, 720, pStart.y - 0.02f);
                }

                // Tó-ugrató kausztika + elsüllyedt kövek + víztükör közeli kép
                var lakeWater = GameObject.Find("JumpLakeWater");
                if (lakeWater)
                {
                    int lakeIdx = FindFirstMask(rm0.path.lakeMask, 0);
                    Vector3 lwPos = lakeWater.transform.position;
                    Vector3 lwFwd = lakeIdx >= 0 ? rm0.path.tangents[lakeIdx] : Vector3.forward;
                    Vector3 lwRight = Vector3.Cross(Vector3.up, lwFwd);
                    c1.transform.SetPositionAndRotation(lwPos + lwFwd * 2.5f + Vector3.up * 1.6f, Quaternion.LookRotation(lwFwd));
                    cam.transform.position = lwPos - lwFwd * 15f + lwRight * 7.5f + Vector3.up * 5.2f;
                    cam.transform.LookAt(lwPos + Vector3.up * 0.1f);
                    RenderCamToPng(cam, "Logs/Verify_Water_Caustics_Planar.png", 1280, 720, lwPos.y);
                }

                // 7. Sonic ? tárgy-dobozok, Varázsgomba, Füstös Cigi & hallucinációs ábrák ellenőrzése
                int itemIdx = Mathf.Clamp(Mathf.RoundToInt(rm0.path.Count * 0.10f), 12, rm0.path.Count - 12);
                Vector3 roadMid = rm0.path.Point(itemIdx);
                Vector3 fwdItem = rm0.path.Tangent(itemIdx);
                Vector3 rightItem = Vector3.Cross(Vector3.up, fwdItem);
                var mush = MushroomTrap.Spawn(roadMid - fwdItem * 4.5f - rightItem * 1.4f, null);
                var jnt = JointTrap.Spawn(roadMid - fwdItem * 4.5f + rightItem * 1.4f, null);
                cam.transform.position = roadMid - fwdItem * 11.2f + Vector3.up * 3.1f;
                cam.transform.LookAt(roadMid - fwdItem * 1.2f + Vector3.up * 0.85f);
                RenderCamToPng(cam, "Logs/Verify_Items_And_Hazards.png", 1280, 720, roadMid.y - 0.1f);
                if (mush) Object.DestroyImmediate(mush.gameObject);
                if (jnt) Object.DestroyImmediate(jnt.gameObject);

                // 4 hallucinációs rajz + kérdőjel + füsttextúra előnézeti összefoglaló kép mentése
                var sheet = new Texture2D(1280, 320, TextureFormat.RGBA32, false);
                var bgPx = new Color32[1280 * 320];
                for (int i = 0; i < bgPx.Length; i++) bgPx[i] = new Color32(28, 32, 42, 255);
                sheet.SetPixels32(bgPx);
                for (int sIdx = 0; sIdx < 4; sIdx++)
                {
                    var sp = ProceduralTextures.HallucinationSprite(sIdx);
                    var spPx = sp.GetPixels(0, 0, 256, 256);
                    for (int py = 0; py < 256; py++)
                        for (int px = 0; px < 256; px++)
                        {
                            Color src = spPx[py * 256 + px];
                            if (src.a > 0.05f) sheet.SetPixel(20 + sIdx * 256 + px, 32 + py, Color.Lerp(new Color(0.11f, 0.13f, 0.16f), src, src.a));
                        }
                }
                var qTex = ProceduralTextures.QuestionMarkIcon();
                for (int py = 0; py < 128; py++)
                    for (int px = 0; px < 128; px++)
                        sheet.SetPixel(1090 + px, 96 + py, qTex.GetPixel(px, py));
                sheet.Apply();
                File.WriteAllBytes("Logs/Verify_HallucinationSprites.png", sheet.EncodeToPNG());
                Object.DestroyImmediate(sheet);

                Object.DestroyImmediate(c1);
                Object.DestroyImmediate(c2);
            }
            ResetWeatherVisuals(false);
        }
    }

    static void ResetWeatherVisuals(bool rainy)
    {
        if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_RainFactor"))
            RenderSettings.skybox.SetFloat("_RainFactor", rainy ? 1f : 0f);
        foreach (var ts in Object.FindObjectsByType<TrackSurface>())
        {
            var mr = ts.GetComponent<MeshRenderer>();
            if (mr && mr.sharedMaterial && mr.sharedMaterial.HasProperty("_Wetness"))
                mr.sharedMaterial.SetFloat("_Wetness", rainy ? 1f : 0f);
        }
    }

    static int FindFirstMask(bool[] mask, int offset)
    {
        if (mask == null) return -1;
        for (int i = 0; i < mask.Length; i++)
            if (mask[i]) return (i + offset) % mask.Length;
        return -1;
    }

    static void RenderGarageAngle(MainMenu menu, CarStyle st, float yaw, float dist, string outPath)
    {
        if (!menu || !menu.showCar) return;
        CarPaint.Apply(menu.showCar.gameObject, st, true);
        var cam = Camera.main;
        Quaternion q = Quaternion.Euler(12f, yaw, 0f);
        Vector3 lookAt = menu.showCar.position + new Vector3(0f, 0.72f, 0f);
        cam.transform.position = lookAt + q * new Vector3(0f, 0f, -dist);
        cam.transform.LookAt(lookAt);

        if (menu.driverStandAnchor)
        {
            for (int c = menu.driverStandAnchor.childCount - 1; c >= 0; c--)
                Object.DestroyImmediate(menu.driverStandAnchor.GetChild(c).gameObject);
            Vector3 toCam = cam.transform.position - menu.driverStandAnchor.position;
            toCam.y = 0f;
            menu.driverStandAnchor.rotation = Quaternion.LookRotation(toCam);
            DriverRig.BuildStanding(menu.driverStandAnchor, st);
        }
        RenderCamToPng(cam, outPath, 1280, 720, 0f);
    }

    static void RenderCamToPng(Camera cam, string filePath, int w, int h, float? planarPlaneY = null)
    {
        if (cam == null) return;
        var pr = cam.GetComponent<PlanarReflection>();
        if (pr != null) pr.RenderNow(planarPlaneY);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = prev;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        File.WriteAllBytes(filePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Debug.Log("Verification screenshot saved: " + filePath);
    }

    public static void BuildStandalone()
    {
        if (!File.Exists("Assets/Scenes/Track_11.unity"))
            RallySetup.BuildTrack11OnlyAndSave();
        PlayerSettings.runInBackground = true;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsFullScreen = true;
        PlayerSettings.allowFullscreenSwitch = true;
        PlayerSettings.resizableWindow = true;
        if (Directory.Exists("Build"))
            Directory.Delete("Build", true);
        Directory.CreateDirectory("Build");
        var scenes = new string[EditorBuildSettings.scenes.Length];
        for (int i = 0; i < scenes.Length; i++) scenes[i] = EditorBuildSettings.scenes[i].path;

        var opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "Build/GarageRally.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.CleanBuildCache
        };
        BuildReport report = BuildPipeline.BuildPlayer(opts);
        Debug.Log($"BuildPipeline result: {report.summary.result}, errors: {report.summary.totalErrors}, size: {report.summary.totalSize / (1024 * 1024)} MB");
        if (report.summary.result != BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
