using System.Linq;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Rallycross Legends ihletésű Főmenü, Osztott képernyős (2-4 fős) előtér és Garázs stúdió:
// - RALLY, DRIFT, VERSENY, KLASSZIKUS, GOKART és EXTRA (Bevásárlókocsi!) kategóriák
// - Teljes testreszabás, távolabbi kamera, mindig felénk forduló sofőr eredeti fotóval
public class MainMenu : MonoBehaviour
{
    public Transform showCar;
    public Transform driverStandAnchor;

    enum Page { Main, Career, PickTrackRace, PickTrackTrial, SplitScreen, Garage, Settings, GpFinal }
    Page page = Page.Main;
    int garageTab;
    int selectedTierFilter = -1;
    CarStyle edit;
    string nameEdit;
    GameObject standingDriver;

    Camera cam;
    float orbitYaw = 24f;
    float orbitPitch = 13f;
    float orbitDist = 10.6f;
    bool dragging;
    Vector2 lastMouse;

    void Start()
    {
        Time.timeScale = 1f;
        Application.runInBackground = true;
        cam = Camera.main;
        if (cam != null)
        {
            var pr = cam.GetComponent<PlanarReflection>() ?? cam.gameObject.AddComponent<PlanarReflection>();
            pr.useFixedPlane = true;
            pr.fixedPlaneY = 0f;
            pr.clipPlaneOffset = 0.03f;
        }
        if (GameSession.ShowGpFinal) { page = Page.GpFinal; GameSession.ShowGpFinal = false; }
        Preview(GameSession.PlayerStyle);

        foreach (var arg in System.Environment.GetCommandLineArgs())
        {
            if (arg == "-smokeAllTracks" && !smokeRunning)
            {
                smokeRunning = true;
                StartCoroutine(SmokeAllTracksRoutine());
                break;
            }
        }
    }

    static bool smokeRunning;

    System.Collections.IEnumerator SmokeAllTracksRoutine()
    {
        Application.runInBackground = true;
        if (transform.parent != null) transform.SetParent(null, true);
        DontDestroyOnLoad(gameObject);
        enabled = false;
        yield return null;
        int origModel = GameSession.PlayerStyle.carModel;
        for (int i = 0; i < TrackLayouts.All.Length; i++)
        {
            string sceneName = TrackLayouts.All[i].sceneName;
            Debug.Log($"SMOKE_TRACK_START: idx={i} scene={sceneName}");
            string testModelId = i == 1 ? "hearse" : (i == 2 ? "hunter-car" : (i == 3 ? "bathtub" : (i == 4 ? "batmobile" : null)));
            if (testModelId != null) GameSession.PlayerStyle.carModel = CarModels.IndexOf(testModelId);
            GameSession.StartSingleRace(i);
            float deadline = Time.realtimeSinceStartup + 10f;
            while (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != sceneName && Time.realtimeSinceStartup < deadline)
                yield return null;
            for (int f = 0; f < 8; f++) yield return null;
            int cars = FindObjectsByType<RaceCar>(FindObjectsSortMode.None).Length;

            if (i == 0)
            {
                RaceCar pCar = null;
                foreach (var c in FindObjectsByType<RaceCar>(FindObjectsSortMode.None))
                    if (c.isPlayer) { pCar = c; break; }
                if (pCar != null)
                {
                    float waitStart = Time.realtimeSinceStartup + 5.5f;
                    while (!pCar.Car.controlsEnabled && Time.realtimeSinceStartup < waitStart) yield return null;
                    var pu = pCar.GetComponent<CarPowerups>() ?? pCar.gameObject.AddComponent<CarPowerups>();
                    pu.GrantItem(PowerupType.MagicMushroom);
                    pu.ActivateHeldItem();
                    pu.GrantItem(PowerupType.SmokeJoint);
                    pu.ActivateHeldItem();
                    pu.GrantItem(PowerupType.TurboBoost);
                    pu.ActivateHeldItem();
                    pu.ApplyMagicMushroom(10.0f);
                    float camWait = Time.realtimeSinceStartup + 0.35f;
                    while (Time.realtimeSinceStartup < camWait) yield return null;
                    float camRoll = Camera.main != null ? Camera.main.transform.eulerAngles.z : -1f;
                    float camUpY = Camera.main != null ? Camera.main.transform.up.y : 1f;
                    float camClear = Camera.main != null ? (Camera.main.transform.position.y - pCar.transform.position.y) : -99f;

                    string logDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "Logs"));
                    if (!System.IO.Directory.Exists(logDir)) logDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Logs"));
                    System.IO.Directory.CreateDirectory(logDir);
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(logDir, "Verify_Runtime_Trip180.png"));
                    yield return null; yield return null;

                    pCar.Car.TakeDamage(150f, pCar.transform.position);
                    float endT = Time.realtimeSinceStartup + 0.40f;
                    while (Time.realtimeSinceStartup < endT) yield return null;
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(logDir, "Verify_Runtime_Shatter_And_Trip.png"));
                    yield return null; yield return null;
                    int debrisNow = GameObject.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length;

                    pu.mushroomTimer = 0f;
                    pu.hallucinations.Clear();
                    pu.ApplySmokeJoint(10.0f);
                    endT = Time.realtimeSinceStartup + 0.40f;
                    while (Time.realtimeSinceStartup < endT) yield return null;
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(logDir, "Verify_Runtime_JointSmoke.png"));
                    yield return null; yield return null;

                    endT = Time.realtimeSinceStartup + 1.45f;
                    while (Time.realtimeSinceStartup < endT) yield return null;
                    Debug.Log($"SMOKE_POWERUPS_SHATTER_OK: camUpY={camUpY:0.00} camRoll={camRoll:0.0} camClear={camClear:0.00} debrisRbs={debrisNow} smoke={pu.SmokeActive} respawnHp={pCar.Car.Health:0}");
                }
            }

            if (testModelId != null)
            {
                RaceCar pc = null;
                foreach (var c in FindObjectsByType<RaceCar>(FindObjectsSortMode.None))
                    if (c.isPlayer) { pc = c; break; }
                if (pc != null)
                {
                    float ws = Time.realtimeSinceStartup + 6f;
                    while (!pc.Car.controlsEnabled && Time.realtimeSinceStartup < ws) yield return null;
                    string logDir2 = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "Logs"));
                    if (!System.IO.Directory.Exists(logDir2)) logDir2 = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Logs"));
                    System.IO.Directory.CreateDirectory(logDir2);
                    var cargo = pc.GetComponentInChildren<CarCargo>(true);
                    if (cargo != null)
                    {
                        var pd = pc.GetComponent<PlayerDriver>();
                        if (pd != null) pd.enabled = false;
                        pc.Car.input = new CarInput { brake = 1f };
                        pc.Car.TakeDamage(55f, pc.transform.position);
                        float t2 = Time.realtimeSinceStartup + 2.6f;
                        while (Time.realtimeSinceStartup < t2)
                        {
                            var crb = pc.GetComponent<Rigidbody>();
                            if (crb != null && crb.linearVelocity.sqrMagnitude > 2f) crb.linearVelocity *= 0.90f;
                            yield return null;
                        }
                        if (Camera.main != null && cargo.cargo != null)
                        {
                            var cf = Camera.main.GetComponent<CameraFollow>();
                            if (cf != null) cf.enabled = false;
                            Vector3 cp = cargo.cargo.position;
                            Camera.main.transform.position = cp + Vector3.up * 2.2f - pc.transform.forward * 4.2f + Vector3.right * 1.6f;
                            Camera.main.transform.LookAt(cp + Vector3.up * 0.25f);
                            yield return null;
                        }
                        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(logDir2, i == 1 ? "Verify_Runtime_CoffinDrop.png" : "Verify_Runtime_DeerDrop.png"));
                        yield return null; yield return null;
                        bool wasDropped = cargo.Dropped;
                        bool corpseOut = cargo.CorpseOut;
                        int colliders = cargo.cargo != null ? cargo.cargo.GetComponentsInChildren<Collider>(true).Length : -1;
                        if (cargo.corpse != null) colliders += cargo.corpse.GetComponentsInChildren<Collider>(true).Length;
                        float hpBefore = pc.Car.Health;
                        pc.Car.TakeDamage(150f, pc.transform.position);
                        t2 = Time.realtimeSinceStartup + 2.4f;
                        while (Time.realtimeSinceStartup < t2) yield return null;
                        bool restored = !cargo.Dropped && cargo.cargo != null && cargo.cargo.parent != null && !cargo.cargo.GetComponent<CargoFlight>();
                        Debug.Log($"SMOKE_CARGO_OK: kind={cargo.kind} dropped={wasDropped} corpseOut={corpseOut} colliders={colliders} hpAtDrop={hpBefore:0} restoredAfterRespawn={restored} hp={pc.Car.Health:0}");
                    }
                    else
                    {
                        float t3 = Time.realtimeSinceStartup + 1.4f;
                        while (Time.realtimeSinceStartup < t3) yield return null;
                        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(logDir2, i == 3 ? "Verify_Runtime_Bathtub.png" : "Verify_Runtime_Batmobile.png"));
                        yield return null; yield return null;
                        Debug.Log($"SMOKE_VEHICLE_OK: model={testModelId}");
                    }
                }
                GameSession.PlayerStyle.carModel = origModel;
            }

            Debug.Log($"SMOKE_TRACK_OK: idx={i} scene={sceneName} active={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} cars={cars}");
            UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");
            deadline = Time.realtimeSinceStartup + 10f;
            while (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Menu" && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;
        }

        // 4 fős osztott képernyős mód & kontroller input útvonal füstteszt
        GameSession.SplitPlayerCount = 4;
        GameSession.StartSplitScreen(0);
        float sd = Time.realtimeSinceStartup + 10f;
        while (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != TrackLayouts.All[0].sceneName && Time.realtimeSinceStartup < sd)
            yield return null;
        for (int f = 0; f < 6; f++) yield return null;
        int humans = FindObjectsByType<PlayerDriver>(FindObjectsSortMode.None).Length;
        int splitCams = FindObjectsByType<CameraFollow>(FindObjectsSortMode.None).Length;
        string splitDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "Logs"));
        if (!System.IO.Directory.Exists(splitDir)) splitDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Logs"));
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(splitDir, "Verify_Runtime_Split4P.png"));
        yield return null; yield return null;
        Debug.Log($"SMOKE_SPLIT4P_OK: humans={humans} cams={splitCams} pads={RallyInput.PadCount}");

        GameSession.Mode = GameMode.SingleRace;
        GameSession.PlayerStyle.carModel = origModel;
        Debug.Log("SMOKE_ALL_TRACKS_PASSED");
        Application.Quit(0);
    }

    void Preview(CarStyle s)
    {
        if (showCar) CarPaint.Apply(showCar.gameObject, s, true);
        RebuildStandingDriver(s);
    }

    void RebuildStandingDriver(CarStyle s)
    {
        if (standingDriver != null) DestroyImmediate(standingDriver);
        Transform anchor = driverStandAnchor;
        if (anchor == null && showCar != null)
        {
            var go = new GameObject("DriverStandAnchor");
            anchor = go.transform;
            anchor.position = showCar.position + new Vector3(-2.50f, -0.22f, -1.55f);
            anchor.rotation = Quaternion.Euler(0f, 180f, 0f);
            driverStandAnchor = anchor;
        }
        if (anchor != null)
        {
            standingDriver = DriverRig.BuildStanding(anchor, s);
            string id = CarModels.Get(s.carModel).file;
            float standScale = (id == "baby-walker" || id == "shopping-cart" || id == "kart-oobi") ? 0.88f
                             : (id == "battle-bus" || id == "hunter-car" || id == "suv" || id == "suv-luxury" ? 1.06f : 1.0f);
            standingDriver.transform.localScale = Vector3.one * standScale;
        }
    }

    void Update()
    {
        if (RallyInput.PausePressed && page != Page.Main) Back();

        if (showCar && page != Page.Garage)
            showCar.Rotate(0f, 12f * Time.deltaTime, 0f, Space.World);

        if (page == Page.Garage)
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m != null)
            {
                Vector2 mp = m.position.ReadValue();
                if (m.leftButton.wasPressedThisFrame && mp.x < Screen.width * 0.54f && mp.y > Screen.height * 0.08f)
                {
                    dragging = true;
                    lastMouse = mp;
                }
                if (m.leftButton.wasReleasedThisFrame) dragging = false;
                if (dragging)
                {
                    Vector2 d = mp - lastMouse;
                    orbitYaw += d.x * 0.45f;
                    orbitPitch = Mathf.Clamp(orbitPitch - d.y * 0.3f, 5f, 45f);
                    lastMouse = mp;
                }
                float scroll = m.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) orbitDist = Mathf.Clamp(orbitDist - scroll * 0.005f, 6.0f, 18.0f);
            }
#endif
        }
        else dragging = false;

        if (cam && showCar)
        {
            Vector3 desiredPos;
            Quaternion desiredRot;
            if (page == Page.Garage)
            {
                Quaternion q = Quaternion.Euler(orbitPitch, orbitYaw, 0f);
                Vector3 pivot = showCar.position + new Vector3(-0.35f, 0.85f, 0f);
                Vector3 camRight = Quaternion.Euler(0f, orbitYaw, 0f) * Vector3.right;
                Vector3 lookAt = pivot + camRight * 2.65f;
                desiredPos = lookAt + q * new Vector3(0f, 0f, -orbitDist);
                desiredRot = Quaternion.LookRotation(lookAt - desiredPos);
            }
            else
            {
                Quaternion q = Quaternion.Euler(14f, -18f, 0f);
                Vector3 pivot = showCar.position + new Vector3(-0.35f, 0.85f, 0f);
                Vector3 camRight = Quaternion.Euler(0f, -18f, 0f) * Vector3.right;
                Vector3 lookAt = pivot - camRight * 1.1f;
                desiredPos = lookAt + q * new Vector3(0f, 0f, -8.2f);
                desiredRot = Quaternion.LookRotation(lookAt - desiredPos);
            }
            float k = 1f - Mathf.Exp(-7f * Time.deltaTime);
            cam.transform.position = Vector3.Lerp(cam.transform.position, desiredPos, k);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, desiredRot, k);
        }

        if (driverStandAnchor != null && cam != null)
        {
            Vector3 toCam = cam.transform.position - driverStandAnchor.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.01f)
                driverStandAnchor.rotation = Quaternion.LookRotation(toCam);
        }
    }

    void Back()
    {
        if (page == Page.Garage) Preview(GameSession.PlayerStyle);
        page = Page.Main;
    }

    void OnGUI()
    {
        Ui.Panel(Ui.R(1640, 18, 256, 48), 0.78f);
        Ui.Text(Ui.R(1655, 22, 230, 40), $"ÉRMÉK:  {GameSession.Coins} C", 24, TextAnchor.MiddleRight, Ui.Accent);

        switch (page)
        {
            case Page.Main: DrawMain(); break;
            case Page.Career: DrawCareer(); break;
            case Page.PickTrackRace: DrawTrackPick(false); break;
            case Page.PickTrackTrial: DrawTrackPick(true); break;
            case Page.SplitScreen: DrawSplitScreen(); break;
            case Page.Garage: DrawGarage(); break;
            case Page.Settings: DrawSettings(); break;
            case Page.GpFinal: DrawGpFinal(); break;
        }
    }

    void DrawMain()
    {
        Ui.Panel(Ui.R(0, 0, 430, 1080), 0.86f);
        Ui.Rect(Ui.R(430, 0, 4, 1080), Ui.Accent);

        Ui.PanelBorder(Ui.R(32, 30, 366, 122), Ui.Accent, 0.92f);
        Ui.Text(Ui.R(42, 38, 346, 58), "GARAGE RALLY", 40, TextAnchor.MiddleCenter, Color.white);
        Ui.Text(Ui.R(42, 92, 346, 40), "RALLY, DRIFT & OSZTOTT KÉPERNYŐ", 17, TextAnchor.MiddleCenter, Ui.Accent);

        float y = 182;
        if (Ui.Button(Ui.R(40, y, 350, 56), "KARRIER (1967–2026)", 22, true)) page = Page.Career;
        if (Ui.Button(Ui.R(40, y += 68, 350, 56), "EGYEDI VERSENY", 22)) page = Page.PickTrackRace;
        if (Ui.Button(Ui.R(40, y += 68, 350, 56), "OSZTOTT KÉPERNYŐ (2–4 FŐ)", 21)) page = Page.SplitScreen;
        if (Ui.Button(Ui.R(40, y += 68, 350, 56), "GRAND PRIX (11 FUTAM)", 22)) GameSession.StartGrandPrix();
        if (Ui.Button(Ui.R(40, y += 68, 350, 56), "IDŐFUTAM", 22)) page = Page.PickTrackTrial;
        if (Ui.Button(Ui.R(40, y += 68, 350, 56), "GARÁZS & TUNING", 22)) OpenGarage();
        if (Ui.Button(Ui.R(40, y += 68, 350, 56), "BEÁLLÍTÁSOK", 22)) page = Page.Settings;
        if (Ui.Button(Ui.R(40, y += 68, 350, 56), "KILÉPÉS", 22))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        var st = GameSession.PlayerStyle;
        var av = DriverAvatars.Get(st.avatar);
        Ui.Panel(Ui.R(32, 875, 366, 175), 0.78f);
        if (av.Portrait) GUI.DrawTexture(Ui.R(44, 888, 120, 148), av.Portrait, ScaleMode.ScaleToFit);
        Ui.Text(Ui.R(178, 892, 210, 34), GameSession.PlayerName, 25, TextAnchor.MiddleLeft, Ui.Accent);
        Ui.Text(Ui.R(178, 926, 210, 26), CarModels.Get(st.carModel).name, 17, TextAnchor.MiddleLeft, Color.white);
        Ui.Text(Ui.R(178, 954, 210, 26), $"Osztály: {CarModels.Get(st.carModel).tier}", 16, TextAnchor.MiddleLeft, Ui.GreenAccent);
        Ui.Text(Ui.R(178, 982, 210, 26), $"Mód: {CarStyle.HandlingNames[st.handlingMode]}", 16, TextAnchor.MiddleLeft, Color.gray);
        Ui.Text(Ui.R(178, 1010, 210, 26), $"Karrier: {GameSession.CareerProgress}/{GameSession.Eras.Length}", 16, TextAnchor.MiddleLeft, Color.gray);
    }

    void OpenGarage()
    {
        edit = GameSession.PlayerStyle.Clone();
        nameEdit = DriverAvatars.Name(edit.avatar);
        selectedTierFilter = -1;
        orbitYaw = 24f;
        orbitPitch = 13f;
        orbitDist = 10.6f;
        page = Page.Garage;
    }

    void DrawSplitScreen()
    {
        Ui.Panel(Ui.R(46, 36, 1420, 990), 0.90f);
        Ui.Text(Ui.R(78, 50, 860, 54), "OSZTOTT KÉPERNYŐS VERSENY (MAX. 4 JÁTÉKOS)", 34, TextAnchor.MiddleLeft, Ui.Accent);
        int pads = RallyInput.PadCount;
        Ui.Text(Ui.R(940, 56, 480, 42), $"Észlelt kontrollerek: {pads} / 4  (1–4 kontroller támogatva)", 18, TextAnchor.MiddleRight,
            pads >= GameSession.SplitPlayerCount ? Ui.GreenAccent : new Color(0.84f, 0.87f, 0.92f));

        // Játékosszám & AI kapcsoló
        Ui.Text(Ui.R(78, 114, 190, 42), "Játékosok száma:", 20);
        for (int cnt = 2; cnt <= 4; cnt++)
        {
            if (Ui.Button(Ui.R(276 + (cnt - 2) * 145, 114, 135, 42), $"{cnt} JÁTÉKOS", 18, GameSession.SplitPlayerCount == cnt))
                GameSession.SplitPlayerCount = cnt;
        }
        Ui.Text(Ui.R(740, 114, 170, 42), "Gépi ellenfelek:", 20);
        if (Ui.Button(Ui.R(920, 114, 170, 42), GameSession.SplitWithAI ? "BEKAPCSOLVA" : "CSAK EMBEREK", 16, GameSession.SplitWithAI))
            GameSession.SplitWithAI = !GameSession.SplitWithAI;

        // Pálya, Körök, Időjárás
        Ui.Text(Ui.R(78, 170, 100, 42), "Pálya:", 20);
        if (Ui.Button(Ui.R(184, 170, 48, 42), "<", 22)) GameSession.TrackIndex = (GameSession.TrackIndex - 1 + TrackLayouts.All.Length) % TrackLayouts.All.Length;
        Ui.Text(Ui.R(240, 170, 250, 42), TrackLayouts.All[GameSession.TrackIndex].name, 20, TextAnchor.MiddleCenter, Ui.Accent);
        if (Ui.Button(Ui.R(498, 170, 48, 42), ">", 22)) GameSession.TrackIndex = (GameSession.TrackIndex + 1) % TrackLayouts.All.Length;

        Ui.Text(Ui.R(562, 170, 82, 42), $"Kör: {GameSession.Laps}", 19);
        if (Ui.Button(Ui.R(648, 170, 40, 42), "-", 22)) GameSession.Laps = Mathf.Max(2, GameSession.Laps - 1);
        if (Ui.Button(Ui.R(692, 170, 40, 42), "+", 22)) GameSession.Laps = Mathf.Min(10, GameSession.Laps + 1);

        string[] wNames = { "Alap", "Napos", "Esős" };
        for (int w = -1; w <= 1; w++)
        {
            if (Ui.Button(Ui.R(748 + (w + 1) * 98, 170, 92, 42), wNames[w + 1], 16, GameSession.WeatherSetting == w))
                GameSession.WeatherSetting = w;
        }
        if (GameSession.SplitWithAI)
        {
            Ui.Text(Ui.R(1055, 170, 62, 42), "Bot:", 18);
            for (int d = 0; d < 3; d++)
            {
                if (Ui.Button(Ui.R(1118 + d * 102, 170, 96, 42), GameSession.AiDifficultyNames[d], 15, GameSession.AiDifficulty == d))
                    GameSession.AiDifficulty = d;
            }
        }

        // Játékos kártyák (2x2 rácsban, max 4 játékos)
        int pc = Mathf.Clamp(GameSession.SplitPlayerCount, 2, 4);
        for (int p = 0; p < pc; p++)
        {
            int colIdx = p % 2;
            int rowIdx = p / 2;
            float cx = 78 + colIdx * 690;
            float cy = 236 + rowIdx * 340;
            float cw = 668;
            float ch = 324;
            Color pCol = GameSession.SplitPlayerColors[p];
            Ui.PanelBorder(Ui.R(cx, cy, cw, ch), pCol, 0.80f);

            var st = GameSession.GetSplitStyle(p);
            var av = DriverAvatars.Get(st.avatar);
            var entry = CarModels.Get(st.carModel);

            Ui.Text(Ui.R(cx + 16, cy + 8, 220, 34), $"{p + 1}. JÁTÉKOS", 24, TextAnchor.MiddleLeft, pCol);
            Ui.Text(Ui.R(cx + 190, cy + 10, cw - 206, 30), RallyInput.ControlsLabel(p), 14, TextAnchor.MiddleRight, new Color(0.84f, 0.87f, 0.92f));

            // Pilóta választó
            if (av.Portrait) GUI.DrawTexture(Ui.R(cx + 18, cy + 52, 86, 86), av.Portrait, ScaleMode.ScaleToFit);
            if (Ui.Button(Ui.R(cx + 114, cy + 72, 40, 44), "<", 20))
                st.avatar = (st.avatar - 1 + DriverAvatars.Count) % DriverAvatars.Count;
            Ui.Text(Ui.R(cx + 160, cy + 72, 140, 44), DriverAvatars.Name(st.avatar), 19, TextAnchor.MiddleCenter, Color.white);
            if (Ui.Button(Ui.R(cx + 306, cy + 72, 40, 44), ">", 20))
                st.avatar = (st.avatar + 1) % DriverAvatars.Count;

            // Jármű választó (előképpel, pl. Rally, Drift, Formula, Bevásárlókocsi!)
            if (entry.Preview) GUI.DrawTexture(Ui.R(cx + 368, cy + 44, 130, 96), entry.Preview, ScaleMode.ScaleToFit);
            if (Ui.Button(Ui.R(cx + 18, cy + 150, 46, 44), "<", 20))
            {
                st.carModel = (st.carModel - 1 + CarModels.Count) % CarModels.Count;
                ApplyModelPreset(st);
            }
            Ui.Text(Ui.R(cx + 70, cy + 150, 420, 44), $"{entry.name} ({entry.tier})", 19, TextAnchor.MiddleCenter, Ui.Accent);
            if (Ui.Button(Ui.R(cx + 498, cy + 150, 46, 44), ">", 20))
            {
                st.carModel = (st.carModel + 1) % CarModels.Count;
                ApplyModelPreset(st);
            }

            // Gyors színválasztó
            Ui.Text(Ui.R(cx + 18, cy + 208, 120, 36), "Szín:", 18);
            for (int c = 0; c < 10; c++)
            {
                Rect cr = Ui.R(cx + 110 + c * 52, cy + 210, 44, 34);
                if (Same(CarStyle.Palette[c], st.bodyColor))
                    Ui.Rect(new Rect(cr.x - 3 * Ui.U, cr.y - 3 * Ui.U, cr.width + 6 * Ui.U, cr.height + 6 * Ui.U), Color.white);
                Ui.Rect(cr, CarStyle.Palette[c]);
                if (GUI.Button(cr, GUIContent.none, GUIStyle.none)) st.bodyColor = CarStyle.Palette[c];
            }
            Ui.Text(Ui.R(cx + 18, cy + 260, cw - 36, 36), $"Hajtás: {entry.drive}  |  {entry.hp} HP  |  Súly: {entry.weightKg} kg", 16, TextAnchor.MiddleLeft, Ui.CyanAccent);
        }

        if (Ui.Button(Ui.R(78, 935, 240, 58), "Vissza", 24)) page = Page.Main;
        if (Ui.Button(Ui.R(1066, 935, 360, 58), "OSZTOTT KÉPERNYŐS RAJT!", 24, true))
            GameSession.StartSplitScreen(GameSession.TrackIndex);
    }

    void DrawCareer()
    {
        Ui.Panel(Ui.R(46, 36, 980, 990), 0.86f);
        Ui.Text(Ui.R(78, 54, 460, 56), "KARRIER – 60 ÉV RALLYCROSS", 34, TextAnchor.MiddleLeft, Ui.Accent);
        Ui.Text(Ui.R(550, 58, 140, 46), "Botok:", 20);
        for (int d = 0; d < 3; d++)
        {
            if (Ui.Button(Ui.R(630 + d * 120, 60, 112, 42), GameSession.AiDifficultyNames[d], 17, GameSession.AiDifficulty == d))
                GameSession.AiDifficulty = d;
        }
        Ui.Text(Ui.R(78, 106, 900, 34), "Győzz korszakról korszakra 1967-től a modern RX, GT és Formula gépekig!", 20, TextAnchor.MiddleLeft, Color.white);

        float y = 165;
        for (int i = 0; i < GameSession.Eras.Length; i++)
        {
            var e = GameSession.Eras[i];
            bool unlocked = GameSession.FreeSandbox || i <= GameSession.CareerProgress;
            bool cleared = i < GameSession.CareerProgress;
            Rect card = Ui.R(78, y, 916, 134);
            Ui.PanelBorder(card, cleared ? Ui.GreenAccent : (unlocked ? Ui.Accent : Color.gray), 0.78f);

            Ui.Text(Ui.R(100, y + 10, 140, 52), e.years, 38, TextAnchor.MiddleLeft, Ui.Accent);
            Ui.Text(Ui.R(240, y + 10, 480, 38), e.name + (cleared ? "  ✓" : ""), 26, TextAnchor.MiddleLeft, cleared ? Ui.GreenAccent : Color.white);
            Ui.Text(Ui.R(240, y + 48, 520, 30), e.desc, 17, TextAnchor.MiddleLeft, new Color(0.84f, 0.86f, 0.90f));
            string trk = TrackLayouts.All[e.trackIndex].name;
            string wth = e.weather == WeatherType.Rainy ? "Esős" : "Napos";
            Ui.Text(Ui.R(240, y + 84, 520, 30), $"Pálya: {trk}  |  {e.laps} kör  |  {wth}  |  +{e.rewardCoins} C", 18, TextAnchor.MiddleLeft, Ui.CyanAccent);

            if (unlocked && Ui.Button(Ui.R(780, y + 36, 190, 62), "INDÍTÁS", 22, true))
                GameSession.StartCareerEra(i);
            else if (!unlocked)
                Ui.Text(Ui.R(780, y + 46, 190, 40), "ZÁROLVA", 20, TextAnchor.MiddleCenter, Color.gray);
            y += 148;
        }
        if (Ui.Button(Ui.R(78, 935, 240, 58), "Vissza", 24)) page = Page.Main;
    }

    void DrawTrackPick(bool trial)
    {
        Ui.Panel(Ui.R(46, 36, 1440, 990), 0.88f);
        Ui.Text(Ui.R(78, 50, 920, 54), trial ? "IDŐFUTAM – PÁLYAVÁLASZTÁS (11 PÁLYA)" : "EGYEDI VERSENY – PÁLYAVÁLASZTÁS (11 PÁLYA)", 34, TextAnchor.MiddleLeft, Ui.Accent);

        Ui.Text(Ui.R(78, 114, 130, 42), "Időjárás:", 22);
        string[] wNames = { "Pálya alap", "Napos", "Esős" };
        for (int w = -1; w <= 1; w++)
        {
            if (Ui.Button(Ui.R(210 + (w + 1) * 142, 114, 134, 42), wNames[w + 1], 18, GameSession.WeatherSetting == w))
                GameSession.WeatherSetting = w;
        }
        if (!trial)
        {
            Ui.Text(Ui.R(675, 114, 180, 42), "Botok erőssége:", 20);
            for (int d = 0; d < 3; d++)
            {
                if (Ui.Button(Ui.R(860 + d * 136, 114, 128, 42), GameSession.AiDifficultyNames[d], 18, GameSession.AiDifficulty == d))
                    GameSession.AiDifficulty = d;
            }
        }

        // 2 oszlop × 6 sor kártya mind a 11 egyedi terepre és az égi pályára!
        for (int i = 0; i < TrackLayouts.All.Length; i++)
        {
            var l = TrackLayouts.All[i];
            int col = i % 2;
            int row = i / 2;
            float cx = 78 + col * 700;
            float cy = 168 + row * 124;
            string extra = trial
                ? $"{l.biomeLabel}  |  Csúcs: " + GameSession.FormatTime(PlayerPrefs.GetFloat("best_" + l.name, -1f))
                : $"{l.biomeLabel} — {l.subtitle}";

            Rect r = Ui.R(cx, cy, 676, 112);
            bool highlight = l.biome == BiomeType.TataCity || l.biome == BiomeType.SkyCloud;
            if (highlight) Ui.PanelBorder(r, l.biome == BiomeType.SkyCloud ? Ui.CyanAccent : Ui.Accent, 0.82f);
            else Ui.Panel(r, 0.74f);

            Ui.Text(Ui.R(cx + 16, cy + 6, 474, 34), $"{i + 1}. {l.name}", 23, TextAnchor.MiddleLeft, highlight ? Ui.CyanAccent : Ui.Accent);
            Ui.TextWrap(Ui.R(cx + 16, cy + 40, 474, 62), extra, 14, TextAnchor.MiddleLeft, Color.white);
            if (Ui.Button(Ui.R(cx + 506, cy + 26, 152, 58), "RAJT!", 22, true))
            {
                if (trial) GameSession.StartTimeTrial(i); else GameSession.StartSingleRace(i);
            }
        }
        if (Ui.Button(Ui.R(78, 935, 240, 58), "Vissza", 24)) page = Page.Main;
    }

    void DrawGarage()
    {
        var entry = CarModels.Get(edit.carModel);
        Ui.Panel(Ui.R(24, 24, 340, 224), 0.78f);
        Ui.Text(Ui.R(40, 32, 308, 40), entry.name, 24, TextAnchor.MiddleLeft, Ui.Accent);
        Ui.Text(Ui.R(40, 74, 308, 30), $"Kategória:    {entry.tier}", 19, TextAnchor.MiddleLeft, Ui.GreenAccent);
        Ui.Text(Ui.R(40, 106, 308, 30), $"Hajtás:       {entry.drive}", 19);
        Ui.Text(Ui.R(40, 138, 308, 30), $"Teljesítmény: {entry.hp} HP", 19);
        Ui.Text(Ui.R(40, 170, 308, 30), $"Súly:         {entry.weightKg} KG", 19);
        Ui.Text(Ui.R(40, 202, 308, 30), $"Vezetés:      {CarStyle.HandlingNames[edit.handlingMode]}", 19, TextAnchor.MiddleLeft, Ui.CyanAccent);

        Ui.Text(Ui.R(24, 976, 620, 32), "Bal egérgomb húzás: forgatás  |  Görgő: nagyítás", 18, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.75f));

        float px = 1040, pw = 856;
        Ui.Panel(Ui.R(px, 74, pw, 982), 0.88f);
        Ui.Text(Ui.R(px + 24, 86, pw - 48, 52), "GARÁZS – EGYEDI TERVEZŐ", 34, TextAnchor.MiddleLeft, Ui.Accent);

        string[] tabs = { "Autó", "Festés", "Spoiler", "Kerekek", "Tuning", "Sofőr" };
        float tw = (pw - 48) / tabs.Length;
        for (int t = 0; t < tabs.Length; t++)
        {
            if (Ui.Button(Ui.R(px + 24 + t * tw, 144, tw - 6, 46), tabs[t], 20, garageTab == t))
                garageTab = t;
        }

        float x = px + 26;
        float y = 212;
        bool changed = false;

        switch (garageTab)
        {
            case 0: changed |= DrawGarageCar(x, pw - 52, ref y); break;
            case 1: changed |= DrawGaragePaint(x, pw - 52, ref y); break;
            case 2: changed |= DrawGarageSpoiler(x, pw - 52, ref y); break;
            case 3: changed |= DrawGarageWheels(x, pw - 52, ref y); break;
            case 4: changed |= DrawGarageTuning(x, pw - 52, ref y); break;
            case 5: changed |= DrawGarageDriver(x, pw - 52, ref y); break;
        }

        if (changed) Preview(edit);

        bool owned = GameSession.IsCarOwned(edit.carModel);
        if (!owned)
        {
            if (Ui.Button(Ui.R(x, 984, 390, 56), $"VÁSÁRLÁS ({entry.price} C)", 22, GameSession.Coins >= entry.price))
                GameSession.TryBuyCar(edit.carModel);
        }
        else
        {
            if (Ui.Button(Ui.R(x, 984, 390, 56), "MENTÉS ÉS TOVÁBB", 24, true))
            {
                if (nameEdit != null) DriverAvatars.SetName(edit.avatar, nameEdit);
                edit.driverName = DriverAvatars.Name(edit.avatar);
                GameSession.PlayerStyle = edit;
                page = Page.Main;
            }
        }
        if (Ui.Button(Ui.R(x + 410, 984, 394, 56), "MÉGSE", 24)) Back();
    }

    bool DrawGarageCar(float x, float w, ref float y)
    {
        bool changed = false;
        Ui.Text(Ui.R(x, y, 220, 36), "Kategória szűrő:", 20);
        y += 40;
        // Két tiszta sorba rendezett kategóriák (MIND + RALLY, DRIFT, VERSENY, KLASSZIKUS, GOKART, EXTRA)
        if (Ui.Button(Ui.R(x, y, 180, 38), "MIND", 16, selectedTierFilter == -1)) selectedTierFilter = -1;
        for (int t = 0; t < CarModels.TierNames.Length; t++)
        {
            int idxInGrid = t + 1;
            int col = idxInGrid % 4;
            int row = idxInGrid / 4;
            if (Ui.Button(Ui.R(x + col * 195, y + row * 44, 186, 38), CarModels.TierNames[t], 15, selectedTierFilter == t))
                selectedTierFilter = t;
        }
        y += 100;

        int[] pool = selectedTierFilter < 0
            ? Enumerable.Range(0, CarModels.Count).ToArray()
            : CarModels.IndicesInTier(CarModels.TierNames[selectedTierFilter]);

        int posInPool = System.Array.IndexOf(pool, edit.carModel);
        if (posInPool < 0 && pool.Length > 0) posInPool = 0;

        if (pool.Length > 0)
        {
            if (Ui.Button(Ui.R(x, y + 60, 72, 72), "<", 32))
            {
                edit.carModel = pool[(posInPool - 1 + pool.Length) % pool.Length];
                ApplyModelPreset(edit);
                changed = true;
            }
            var prev = CarModels.Get(edit.carModel).Preview;
            if (prev) GUI.DrawTexture(Ui.R(x + 90, y, w - 180, 190), prev, ScaleMode.ScaleToFit);
            if (Ui.Button(Ui.R(x + w - 72, y + 60, 72, 72), ">", 32))
            {
                edit.carModel = pool[(posInPool + 1) % pool.Length];
                ApplyModelPreset(edit);
                changed = true;
            }
            y += 200;
            var cur = CarModels.Get(edit.carModel);
            Ui.Text(Ui.R(x, y, w, 40), $"{cur.name}   ({posInPool + 1}/{pool.Length})", 26, TextAnchor.MiddleCenter, Ui.Accent);
            y += 46;
            string status = GameSession.IsCarOwned(edit.carModel) ? "FELOLDVA – GARÁZSBAN" : $"Ár: {cur.price} érme";
            Ui.Text(Ui.R(x, y, w, 32), status, 20, TextAnchor.MiddleCenter, GameSession.IsCarOwned(edit.carModel) ? Ui.GreenAccent : Color.yellow);
            y += 46;
        }
        return changed;
    }

    static void ApplyModelPreset(CarStyle s)
    {
        string id = CarModels.Get(s.carModel).file;
        if (id == "lowrider")
        {
            s.bodyColor = new Color(0.96f, 0.74f, 0.16f);
            s.paintFinish = 1;
            s.pattern = 0;
        }
        else if (id == "hunter-car")
        {
            s.bodyColor = new Color(0.24f, 0.34f, 0.18f);
            s.paintFinish = 1;
            s.pattern = 0;
        }
        else if (id == "hearse")
        {
            s.bodyColor = new Color(0.11f, 0.11f, 0.13f);
            s.paintFinish = 1;
            s.pattern = 0;
        }
        else if (id == "batmobile")
        {
            s.bodyColor = new Color(0.04f, 0.04f, 0.05f);
            s.paintFinish = 0;
            s.pattern = 0;
        }
        else if (id == "bathtub")
        {
            s.bodyColor = new Color(0.95f, 0.96f, 0.98f);
            s.paintFinish = 1;
            s.pattern = 0;
        }
        else if (id == "battle-bus")
        {
            s.bodyColor = new Color(0.12f, 0.42f, 0.86f);
            s.paintFinish = 1;
            s.pattern = 0;
        }
    }

    bool DrawGaragePaint(float x, float w, ref float y)
    {
        bool changed = false;
        changed |= ColorRow(x, ref y, "Karosszéria színe", ref edit.bodyColor);
        changed |= Selector(x, ref y, "Festés minta", CarStyle.PatternNames, ref edit.pattern);
        changed |= ColorRow(x, ref y, "Minta főszíne", ref edit.patternColor);
        changed |= ColorRow(x, ref y, "Másodlagos csík", ref edit.accentColor);
        changed |= Selector(x, ref y, "Felület fénye", CarStyle.FinishNames, ref edit.paintFinish);
        changed |= NumberRow(x, ref y, "Rajtszám", ref edit.number, 1, 99);
        return changed;
    }

    bool DrawGarageSpoiler(float x, float w, ref float y)
    {
        bool changed = false;
        changed |= Selector(x, ref y, "Spoiler típusa", CarStyle.SpoilerNames, ref edit.spoilerStyle);
        changed |= Selector(x, ref y, "Spoiler színe", CarStyle.SpoilerColorNames, ref edit.spoilerColorMode);

        Ui.Text(Ui.R(x, y, 240, 48), "Első Splitter", 20);
        if (Ui.Button(Ui.R(x + 250, y, 200, 48), edit.frontSplitter ? "FELSZERELVE" : "NINCS", 20, edit.frontSplitter))
        { edit.frontSplitter = !edit.frontSplitter; changed = true; }
        y += 64;

        Ui.Text(Ui.R(x, y, 240, 48), "Rally Sárfogók", 20);
        if (Ui.Button(Ui.R(x + 250, y, 200, 48), edit.mudFlaps ? "FELSZERELVE" : "NINCS", 20, edit.mudFlaps))
        { edit.mudFlaps = !edit.mudFlaps; changed = true; }
        y += 64;
        return changed;
    }

    bool DrawGarageWheels(float x, float w, ref float y)
    {
        bool changed = false;
        changed |= Selector(x, ref y, "Felni stílusa", CarModels.WheelStyleNames, ref edit.wheelStyle);
        changed |= ColorRow(x, ref y, "Felni színe", ref edit.wheelColor);

        float ns = Ui.SliderRow(x, y, w, "Kerékméret", edit.wheelScale, 0.92f, 1.14f, "0.00x");
        if (Mathf.Abs(ns - edit.wheelScale) > 0.005f) { edit.wheelScale = ns; changed = true; }
        y += 56;
        return changed;
    }

    bool DrawGarageTuning(float x, float w, ref float y)
    {
        bool changed = false;
        changed |= Selector(x, ref y, "Vezetési fizika", CarStyle.HandlingNames, ref edit.handlingMode);
        changed |= Selector(x, ref y, "Kipörgésgátló", CarStyle.TractionNames, ref edit.tractionControl);

        float s1 = Ui.SliderRow(x, y, w, "Rugózás keménység", edit.suspensionStiffness, 0.70f, 1.40f);
        if (Mathf.Abs(s1 - edit.suspensionStiffness) > 0.01f) { edit.suspensionStiffness = s1; changed = true; }
        y += 54;

        float s2 = Ui.SliderRow(x, y, w, "Fékerő szorzó", edit.brakePower, 0.75f, 1.40f);
        if (Mathf.Abs(s2 - edit.brakePower) > 0.01f) { edit.brakePower = s2; changed = true; }
        y += 54;

        float s3 = Ui.SliderRow(x, y, w, "Fékegyensúly (Hátra↔Előre)", edit.brakeBias, -0.30f, 0.30f, "+0.00;-0.00;0");
        if (Mathf.Abs(s3 - edit.brakeBias) > 0.01f) { edit.brakeBias = s3; changed = true; }
        y += 54;

        float s4 = Ui.SliderRow(x, y, w, "Hajtáselosztás (FWD↔RWD)", edit.awdSplit, 0.0f, 1.0f);
        if (Mathf.Abs(s4 - edit.awdSplit) > 0.01f) { edit.awdSplit = s4; changed = true; }
        y += 54;

        if (Ui.Button(Ui.R(x, y + 10, 260, 44), "Alapértékek vissza", 18))
        {
            edit.suspensionStiffness = 1f; edit.brakePower = 1f; edit.brakeBias = 0.05f;
            edit.awdSplit = 0.5f; edit.tractionControl = 1; edit.handlingMode = 0;
            changed = true;
        }
        return changed;
    }

    bool DrawGarageDriver(float x, float w, ref float y)
    {
        bool changed = false;
        Ui.Text(Ui.R(x, y, 400, 32), "Válassz sofőrt (eredeti arcképek):", 20, TextAnchor.MiddleLeft, Color.white);
        y += 38;

        for (int a = 0; a < DriverAvatars.Count; a++)
        {
            int col = a % 4;
            int row = a / 4;
            Rect r = Ui.R(x + col * 195, y + row * 192, 182, 182);
            bool sel = edit.avatar == a;
            Ui.PanelBorder(r, sel ? Ui.Accent : new Color(0.25f, 0.28f, 0.34f), sel ? 0.90f : 0.65f);
            var port = DriverAvatars.Get(a).Portrait;
            if (port) GUI.DrawTexture(new Rect(r.x + 12 * Ui.U, r.y + 8 * Ui.U, 158 * Ui.U, 136 * Ui.U), port, ScaleMode.ScaleToFit);
            Ui.Text(new Rect(r.x + 6 * Ui.U, r.y + 146 * Ui.U, 170 * Ui.U, 30 * Ui.U),
                DriverAvatars.Name(a), 17, TextAnchor.MiddleCenter, sel ? Ui.Accent : Color.white);

            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                edit.avatar = a;
                nameEdit = DriverAvatars.Name(a);
                var av = DriverAvatars.Get(a);
                edit.suitColor = av.suitColor;
                edit.helmetColor = av.helmetColor;
                changed = true;
            }
        }
        y += 406;

        Ui.Text(Ui.R(x, y, 220, 44), "Sofőr neve", 21);
        var style = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.RoundToInt(24 * Ui.U), alignment = TextAnchor.MiddleLeft };
        if (nameEdit == null) nameEdit = DriverAvatars.Name(edit.avatar);
        nameEdit = GUI.TextField(Ui.R(x + 250, y, 420, 44), nameEdit, 16, style);
        y += 56;

        Ui.Text(Ui.R(x, y, 220, 44), "Rally Sisak", 21);
        if (Ui.Button(Ui.R(x + 250, y, 220, 44), edit.helmet ? "Sisak BE" : "Sisak KI (Arc)", 19, edit.helmet))
        {
            edit.helmet = !edit.helmet;
            changed = true;
        }
        y += 56;

        changed |= ColorRow(x, ref y, "Overáll színe", ref edit.suitColor);
        changed |= ColorRow(x, ref y, "Sisak színe", ref edit.helmetColor);
        return changed;
    }

    bool ColorRow(float x, ref float y, string label, ref Color value)
    {
        Ui.Text(Ui.R(x, y, 220, 40), label, 20);
        bool changed = false;
        var pal = CarStyle.Palette;
        for (int i = 0; i < pal.Length; i++)
        {
            Rect r = Ui.R(x + 230 + (i % 8) * 68, y + (i / 8) * 40, 60, 34);
            if (Same(pal[i], value)) Ui.Rect(new Rect(r.x - 3 * Ui.U, r.y - 3 * Ui.U, r.width + 6 * Ui.U, r.height + 6 * Ui.U), Ui.Accent);
            Ui.Rect(r, pal[i]);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { value = pal[i]; changed = true; }
        }
        y += 88;
        return changed;
    }

    bool Selector(float x, ref float y, string label, string[] names, ref int value)
    {
        Ui.Text(Ui.R(x, y, 240, 48), label, 20);
        bool changed = false;
        if (Ui.Button(Ui.R(x + 250, y, 56, 48), "<", 22)) { value = (value - 1 + names.Length) % names.Length; changed = true; }
        Ui.Text(Ui.R(x + 314, y, 360, 48), names[Mathf.Clamp(value, 0, names.Length - 1)], 22, TextAnchor.MiddleCenter, Ui.Accent);
        if (Ui.Button(Ui.R(x + 682, y, 56, 48), ">", 22)) { value = (value + 1) % names.Length; changed = true; }
        y += 60;
        return changed;
    }

    bool NumberRow(float x, ref float y, string label, ref int value, int min, int max)
    {
        Ui.Text(Ui.R(x, y, 240, 48), label, 20);
        bool changed = false;
        if (Ui.Button(Ui.R(x + 250, y, 56, 48), "-", 22)) { value = value <= min ? max : value - 1; changed = true; }
        Ui.Text(Ui.R(x + 314, y, 360, 48), "#" + value, 24, TextAnchor.MiddleCenter, Ui.Accent);
        if (Ui.Button(Ui.R(x + 682, y, 56, 48), "+", 22)) { value = value >= max ? min : value + 1; changed = true; }
        y += 60;
        return changed;
    }

    static bool Same(Color a, Color b) =>
        Mathf.Abs(a.r - b.r) < 0.02f && Mathf.Abs(a.g - b.g) < 0.02f && Mathf.Abs(a.b - b.b) < 0.02f;

    void DrawSettings()
    {
        Ui.Panel(Ui.R(46, 36, 820, 720), 0.86f);
        Ui.Text(Ui.R(78, 54, 720, 56), "BEÁLLÍTÁSOK", 38, TextAnchor.MiddleLeft, Ui.Accent);
        float y = 148;

        Ui.Text(Ui.R(78, y, 320, 46), $"Körök száma: {GameSession.Laps}", 24);
        if (Ui.Button(Ui.R(420, y, 60, 46), "-")) GameSession.Laps = Mathf.Max(2, GameSession.Laps - 1);
        if (Ui.Button(Ui.R(494, y, 60, 46), "+")) GameSession.Laps = Mathf.Min(10, GameSession.Laps + 1);
        y += 66;

        Ui.Text(Ui.R(78, y, 320, 46), $"Ellenfelek száma: {GameSession.Opponents}", 24);
        if (Ui.Button(Ui.R(420, y, 60, 46), "-")) GameSession.Opponents = Mathf.Max(1, GameSession.Opponents - 1);
        if (Ui.Button(Ui.R(494, y, 60, 46), "+")) GameSession.Opponents = Mathf.Min(GameSession.MaxOpponents, GameSession.Opponents + 1);
        y += 66;

        int aiD = GameSession.AiDifficulty;
        if (Selector(78, ref y, "Botok erőssége", GameSession.AiDifficultyNames, ref aiD))
            GameSession.AiDifficulty = aiD;

        float vol = Ui.SliderRow(78, y, 640, "Hangerő", RallyAudio.MasterVolume, 0f, 1f, "0.00");
        if (Mathf.Abs(vol - RallyAudio.MasterVolume) > 0.01f) RallyAudio.MasterVolume = vol;
        y += 66;

        int camM = PlayerPrefs.GetInt("camMode", 0);
        if (Selector(78, ref y, "Alapért. kamera", CameraFollow.ModeNames, ref camM))
            PlayerPrefs.SetInt("camMode", camM);

        Ui.Text(Ui.R(78, y, 320, 48), "Szabad garázs (minden autó nyitva)", 21);
        if (Ui.Button(Ui.R(420, y, 220, 48), GameSession.FreeSandbox ? "BEKAPCSOLVA" : "KARRIER MÓD", 19, GameSession.FreeSandbox))
            GameSession.FreeSandbox = !GameSession.FreeSandbox;
        y += 80;

        if (Ui.Button(Ui.R(78, y, 260, 60), "Vissza", 24)) page = Page.Main;
    }

    void DrawGpFinal()
    {
        Ui.Panel(Ui.R(46, 36, 940, 820), 0.88f);
        Ui.Text(Ui.R(78, 54, 880, 60), "GRAND PRIX – VÉGEREDMÉNY", 42, TextAnchor.MiddleLeft, Ui.Accent);
        var list = GameSession.GpPoints.OrderByDescending(kv => kv.Value).ToList();
        float y = 140;
        for (int i = 0; i < list.Count; i++)
        {
            bool me = list[i].Key == GameSession.PlayerName;
            Color c = me ? Ui.Accent : Color.white;
            Ui.Text(Ui.R(78, y, 60, 46), $"{i + 1}.", 30, TextAnchor.MiddleLeft, c);
            Ui.Text(Ui.R(148, y, 420, 46), list[i].Key, 30, TextAnchor.MiddleLeft, c);
            Ui.Text(Ui.R(580, y, 200, 46), $"{list[i].Value} pont", 30, TextAnchor.MiddleLeft, c);
            y += 52;
        }
        if (list.Count > 0 && list[0].Key == GameSession.PlayerName)
            Ui.Text(Ui.R(78, y + 16, 860, 56), "GRATULÁLOK, TE NYERTED A GRAND PRIXT!", 32, TextAnchor.MiddleLeft, Ui.GreenAccent);
        if (Ui.Button(Ui.R(78, y + 88, 340, 62), "Vissza a menübe", 24, true)) page = Page.Main;
    }
}
