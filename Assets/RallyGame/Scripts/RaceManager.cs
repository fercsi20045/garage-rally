using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Egy verseny levezénylése: 1 fős és 2–4 fős osztottképernyős mód támogatása,
// független nézőpontokkal, kijelzőnkénti HUD-dal, visszaszámlálással és eredménytáblával.
public class RaceManager : MonoBehaviour
{
    public TrackPath path;
    public GameObject carPrefab;
    public CameraFollow cam;
    public float jokerPenalty = 0f;

    readonly List<RaceCar> cars = new List<RaceCar>();
    readonly List<RaceCar> humanPlayers = new List<RaceCar>();
    readonly List<CameraFollow> humanCams = new List<CameraFollow>();
    readonly Dictionary<RaceCar, string> carModelNames = new Dictionary<RaceCar, string>();

    RaceCar player;
    CameraFollow spectatorCam;
    RallyAudio audioCtrl;
    float countdown = 4f;
    int lastBeep = 99;
    bool started;
    float raceStart;
    int finishCounter;
    float firstFinishedAt = -1f;
    bool resultsShown, pointsGiven, paused, rewardsGiven;
    float fastestLap = -1f;
    RaceCar fastestLapCar;
    List<RaceCar> results;
    float bestRecord = -1f;
    string message; float messageUntil;
    bool showMinimap = true;
    int earnedCoins;

    Vector2[] mapPts; Rect mapRect; Vector2 mapMin; float mapScale;

    static readonly int WetnessId = Shader.PropertyToID("_Wetness");
    static readonly int RainFactorId = Shader.PropertyToID("_RainFactor");

    bool TimeTrial => GameSession.Mode == GameMode.TimeTrial;
    bool SplitScreen => GameSession.Mode == GameMode.SplitScreen;
    int HumanCount => SplitScreen ? Mathf.Clamp(GameSession.SplitPlayerCount, 2, 4) : 1;
    int Laps => TimeTrial ? 999 : GameSession.Laps;
    float RaceTime => started ? Time.time - raceStart : 0f;
    string RecordKey => "best_" + path.trackName;

    void Start()
    {
        Time.timeScale = 1f;
        SurfaceCache.Clear();
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        for (int i = 0; i < TrackLayouts.All.Length; i++)
            if (TrackLayouts.All[i].sceneName == sceneName) GameSession.TrackIndex = i;
        path.Prepare();
        bestRecord = PlayerPrefs.GetFloat(RecordKey, -1f);

        ApplyWeatherVisuals();
        TataLakeDecor.AttachIfTataLake(path);
        SkyGeeseHazard.AttachIfSkyTrack(path);
        RickMortyMultiverse.AttachIfRickMorty(path);
        GroundAllStreetLamps();
        SpawnCars();
        EnsureTrackItemBoxes();
        SetupCameras();
        ApplyAllGraphicsFeatures();

        audioCtrl = gameObject.AddComponent<RallyAudio>();
        var humanControllers = new List<CarController>();
        foreach (var h in humanPlayers) humanControllers.Add(h.Car);
        audioCtrl.AttachSplit(humanControllers);

        BuildMinimap();
    }

    void ApplyWeatherVisuals()
    {
        bool rainy = GameSession.ActiveWeather == WeatherType.Rainy;
        float wet = rainy ? 1f : 0f;

        if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty(RainFactorId))
            RenderSettings.skybox.SetFloat(RainFactorId, wet);

        foreach (var ts in FindObjectsByType<TrackSurface>())
        {
            var mr = ts.GetComponent<MeshRenderer>();
            if (mr && mr.sharedMaterial && mr.sharedMaterial.HasProperty(WetnessId))
                mr.sharedMaterial.SetFloat(WetnessId, wet);
        }

        var sun = FindAnyObjectByType<Light>();
        if (sun != null && sun.type == LightType.Directional)
        {
            sun.intensity = rainy ? 0.90f : 1.65f;
            sun.color = rainy ? new Color(0.76f, 0.82f, 0.90f) : new Color(1.0f, 0.95f, 0.86f);
        }
        RenderSettings.fogColor = rainy ? new Color(0.45f, 0.50f, 0.56f) : new Color(0.68f, 0.79f, 0.90f);
        RenderSettings.fogStartDistance = rainy ? 130f : 320f;
        RenderSettings.fogEndDistance = rainy ? 720f : 1550f;
    }

    void SpawnCars()
    {
        int humans = HumanCount;
        int aiCount = 0;
        if (!TimeTrial)
        {
            aiCount = SplitScreen
                ? (GameSession.SplitWithAI ? Mathf.Clamp(GameSession.Opponents, 0, Mathf.Max(1, GameSession.MaxOpponents - humans + 1)) : 0)
                : Mathf.Clamp(GameSession.Opponents, 0, GameSession.MaxOpponents);
        }
        int total = humans + aiCount;

        var usedAvatars = new HashSet<int>();
        for (int p = 0; p < humans; p++)
            usedAvatars.Add(SplitScreen ? GameSession.GetSplitStyle(p).avatar : GameSession.PlayerStyle.avatar);

        var aiAvatars = new List<int>();
        for (int a = 0; a < DriverAvatars.Count; a++)
            if (!usedAvatars.Contains(a)) aiAvatars.Add(a);
        if (aiAvatars.Count == 0) aiAvatars.Add(0);

        int maxTier = GameSession.Mode == GameMode.Career ? GameSession.Eras[GameSession.CareerEraIndex].maxTier : 5;
        int ai = 0;

        for (int s = 0; s < total; s++)
        {
            int row = s / 2, col = s % 2;
            int idx = path.Wrap(-6 - row * 5);
            Vector3 t = path.tangents[idx];
            Vector3 right = Vector3.Cross(Vector3.up, t);
            Vector3 pos = path.main[idx] + right * (col == 0 ? -3.4f : 3.4f) + Vector3.up * 0.9f;
            var go = Instantiate(carPrefab, pos, Quaternion.LookRotation(t));
            var rc = go.GetComponent<RaceCar>();
            var fx = go.GetComponent<CarEffects>() ?? go.AddComponent<CarEffects>();
            if (go.GetComponent<CarPowerups>() == null) go.AddComponent<CarPowerups>();

            bool spawnHuman = SplitScreen ? (s < humans) : (s == (TimeTrial ? 0 : Mathf.Min(2, total - 1)));
            if (SplitScreen && s >= humans) spawnHuman = false;
            else if (!SplitScreen && player != null) spawnHuman = false;

            if (spawnHuman)
            {
                int pIdx = humanPlayers.Count;
                var st = SplitScreen ? GameSession.GetSplitStyle(pIdx) : GameSession.PlayerStyle;
                rc.isPlayer = true;
                rc.playerIndex = pIdx;
                rc.driverName = humans > 1 ? $"J{pIdx + 1}: {st.DriverName}" : st.DriverName;
                rc.avatar = st.avatar;
                rc.color = humans > 1 ? GameSession.SplitPlayerColors[pIdx] : st.bodyColor;
                CarPaint.Apply(go, st, true);
                rc.Car.ApplyStyleSpec(st);
                fx.RefreshVisualAnchors();
                var pd = go.AddComponent<PlayerDriver>();
                pd.playerIndex = pIdx;
                pd.totalHumans = humans;
                go.name = "PlayerCar_" + (pIdx + 1);
                carModelNames[rc] = CarModels.Get(st.carModel).name;
                humanPlayers.Add(rc);
                if (pIdx == 0) player = rc;
            }
            else
            {
                int avIdx = aiAvatars[ai % aiAvatars.Count];
                var av = DriverAvatars.Get(avIdx);
                rc.avatar = avIdx;
                rc.playerIndex = -1;
                rc.driverName = DriverAvatars.Name(avIdx);
                rc.color = GameSession.AiColors[ai % GameSession.AiColors.Length];
                var aiStyle = CarStyle.Random(avIdx, rc.color, avIdx * 17 + 13 + GameSession.TrackIndex + s, maxTier);
                CarPaint.Apply(go, aiStyle, true);
                rc.Car.ApplyStyleSpec(aiStyle);
                fx.RefreshVisualAnchors();
                var aid = go.AddComponent<AIDriver>();
                int diff = GameSession.AiDifficulty;
                if (diff == 0)
                {
                    aid.skill = Mathf.Clamp(Random.Range(0.71f, 0.79f) + av.aiSkillBonus * 0.25f, 0.68f, 0.82f);
                    aid.cornerFactor = 0.82f;
                    aid.allowBoost = false;
                    aid.boostMinNitro = 1.0f;
                    aid.driftAggression = 0f;
                    aid.shoveAggression = 0f;
                }
                else if (diff == 2)
                {
                    aid.skill = Mathf.Clamp(Random.Range(1.01f, 1.08f) + av.aiSkillBonus, 1.00f, 1.11f);
                    aid.cornerFactor = 1.12f;
                    aid.allowBoost = true;
                    aid.boostMinNitro = 0.14f;
                    aid.driftAggression = 1.0f;
                    aid.shoveAggression = 1.0f;
                }
                else
                {
                    aid.skill = Mathf.Clamp(Random.Range(0.89f, 0.96f) + av.aiSkillBonus * 0.6f, 0.87f, 1.00f);
                    aid.cornerFactor = 0.98f;
                    aid.allowBoost = true;
                    aid.boostMinNitro = 0.22f;
                    aid.driftAggression = 0.25f;
                    aid.shoveAggression = 0.15f;
                }
                aid.Init(path, Laps, cars);
                go.name = "AI Car " + rc.driverName;
                carModelNames[rc] = CarModels.Get(aiStyle.carModel).name;
                ai++;
            }
            rc.Init(path, this);
            rc.position = s + 1;
            cars.Add(rc);
        }
    }

    void SetupCameras()
    {
        int humans = HumanCount;
        for (int p = 0; p < humanPlayers.Count; p++)
        {
            CameraFollow cf;
            Camera c;
            if (p == 0 && cam != null)
            {
                cf = cam;
                c = cam.GetComponent<Camera>();
            }
            else
            {
                var go = new GameObject($"SplitCam_P{p + 1}");
                c = go.AddComponent<Camera>();
                c.farClipPlane = 2200f;
                c.fieldOfView = 56f;
                cf = go.AddComponent<CameraFollow>();
            }
            if (p > 0)
            {
                var al = c.GetComponent<AudioListener>();
                if (al) Destroy(al);
            }
            c.rect = GetViewportRect(p, humans);
            cf.SetTarget(humanPlayers[p].transform, p, humans);
            humanCams.Add(cf);

            if (p == 0 && humanPlayers.Count > 0)
            {
                var pr = c.GetComponent<PlanarReflection>() ?? c.gameObject.AddComponent<PlanarReflection>();
                pr.useFixedPlane = false;
                pr.followTarget = humanPlayers[0].transform;
                pr.targetYOffset = -0.02f;
                pr.clipPlaneOffset = 0.04f;
            }
        }

        // 3 játékosnál a 4. negyedben élő közvetítő kamera az éllovasra
        if (humans == 3 && cars.Count > 0)
        {
            var go = new GameObject("SpectatorCam_4th");
            var sc = go.AddComponent<Camera>();
            sc.farClipPlane = 2200f;
            sc.fieldOfView = 52f;
            sc.rect = new Rect(0.5f, 0f, 0.5f, 0.5f);
            spectatorCam = go.AddComponent<CameraFollow>();
            spectatorCam.mode = 1;
            spectatorCam.SetTarget(cars[0].transform, 99, 4);
        }
    }

    // Minden pályán érvényesítjük a 7 vizuális effektet (normal, roughness chrome/rust, AO, soft backlit shadows, planar reflection, water caustics, fresnel rim light)!
    void ApplyAllGraphicsFeatures()
    {
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l != null && l.type == LightType.Directional)
            {
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.85f;
            }
        }
        var rockN = ProceduralTextures.RockCracksNormal();
        var rockAO = ProceduralTextures.RockCracksAO();
        var roughRC = ProceduralTextures.RustChromeRoughness();
        var metalRC = ProceduralTextures.RustChromeMetallic();
        var normRC = ProceduralTextures.RustChromeNormal();
        var aoRC = ProceduralTextures.RustChromeAO();
        var roadN = ProceduralTextures.AsphaltNormal();

        Shader flagSh = Shader.Find("RallyGame/RallyFlag");
        foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (mr == null || mr.sharedMaterial == null) continue;
            var mat = mr.sharedMaterial;
            string nm = mr.gameObject.name;
            string shName = mat.shader != null ? mat.shader.name : "";

            if (shName == "RallyGame/RallyTrackSurface")
            {
                if (mat.HasProperty("_BumpMap") && mat.GetTexture("_BumpMap") == null) mat.SetTexture("_BumpMap", roadN);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", Mathf.Max(mat.GetFloat("_BumpScale"), 1.35f));
                if (mat.HasProperty("_OcclusionStrength")) mat.SetFloat("_OcclusionStrength", Mathf.Max(mat.GetFloat("_OcclusionStrength"), 0.82f));
                if (mat.HasProperty("_PlanarReflectivity")) mat.SetFloat("_PlanarReflectivity", Mathf.Max(mat.GetFloat("_PlanarReflectivity"), 0.28f));
                if (mat.HasProperty("_RimIntensity")) mat.SetFloat("_RimIntensity", Mathf.Max(mat.GetFloat("_RimIntensity"), 0.36f));
            }
            else if (shName == "RallyGame/RallyWater")
            {
                if (mat.HasProperty("_CausticsIntensity")) mat.SetFloat("_CausticsIntensity", Mathf.Max(mat.GetFloat("_CausticsIntensity"), 1.15f));
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.95f);
            }
            else if (shName == "RallyGame/RallyFlag" || (flagSh != null && (nm.Contains("Banner") || nm.Contains("Flag"))))
            {
                if (mat.HasProperty("_BacklightStrength")) mat.SetFloat("_BacklightStrength", Mathf.Max(mat.GetFloat("_BacklightStrength"), 2.0f));
                if (mat.HasProperty("_RimIntensity")) mat.SetFloat("_RimIntensity", Mathf.Max(mat.GetFloat("_RimIntensity"), 0.62f));
            }
            else if (shName == "RallyGame/RallyStylizedProp")
            {
                if (nm.Contains("Rock") || nm.Contains("Boulder") || nm.Contains("Mesa") || nm.Contains("Cliff") || nm.Contains("Stone") || nm.Contains("Dune") || nm.Contains("Mountain"))
                {
                    if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", rockN);
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", Mathf.Max(mat.GetFloat("_BumpScale"), 1.85f));
                    if (mat.HasProperty("_OcclusionMap")) mat.SetTexture("_OcclusionMap", rockAO);
                    if (mat.HasProperty("_OcclusionStrength")) mat.SetFloat("_OcclusionStrength", 0.88f);
                    if (nm.Contains("Sunken") && mat.HasProperty("_UnderwaterCaustics")) mat.SetFloat("_UnderwaterCaustics", 1.0f);
                }
                if (nm.Contains("Chrome") || nm.Contains("Pipe") || nm.Contains("Truss") || nm.Contains("Steel") || nm.Contains("Tower") || nm.Contains("Tower") || nm.Contains("Pole") || nm.Contains("Tank") || nm.Contains("Thruster"))
                {
                    if (mat.HasProperty("_RoughnessMap")) mat.SetTexture("_RoughnessMap", roughRC);
                    if (mat.HasProperty("_UseRoughnessMap")) mat.SetFloat("_UseRoughnessMap", 1f);
                    if (mat.HasProperty("_MetallicMap")) mat.SetTexture("_MetallicMap", metalRC);
                    if (mat.HasProperty("_UseMetallicMap")) mat.SetFloat("_UseMetallicMap", 1f);
                    if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", normRC);
                    if (mat.HasProperty("_OcclusionMap")) mat.SetTexture("_OcclusionMap", aoRC);
                }
                if (nm.Contains("Spike") || nm.Contains("Fin") || nm.Contains("Antler") || nm.Contains("Stalk") || nm.Contains("Obelisk") || nm.Contains("Mountain"))
                {
                    if (mat.HasProperty("_RimPower")) mat.SetFloat("_RimPower", 2.4f);
                    if (mat.HasProperty("_RimIntensity")) mat.SetFloat("_RimIntensity", Mathf.Max(mat.GetFloat("_RimIntensity"), 0.82f));
                }
            }
        }
    }

    static Rect GetViewportRect(int p, int humans)
    {
        if (humans <= 1) return new Rect(0f, 0f, 1f, 1f);
        if (humans == 2) return p == 0 ? new Rect(0f, 0.5f, 1f, 0.5f) : new Rect(0f, 0f, 1f, 0.5f);
        switch (p)
        {
            case 0: return new Rect(0f, 0.5f, 0.5f, 0.5f);
            case 1: return new Rect(0.5f, 0.5f, 0.5f, 0.5f);
            case 2: return new Rect(0f, 0f, 0.5f, 0.5f);
            default: return new Rect(0.5f, 0f, 0.5f, 0.5f);
        }
    }

    void Update()
    {
        if (RallyInput.PausePressed && !resultsShown)
        {
            paused = !paused;
            Time.timeScale = paused ? 0f : 1f;
            Ui.ResetNav(Ui.NavActive);
        }
        Ui.PollFullscreenHotkey();
        if (paused)
        {
            Ui.UpdateMenuNav(true);
            if (Ui.MenuBackPressed()) { paused = false; Time.timeScale = 1f; Ui.ResetNav(Ui.NavActive); }
            return;
        }
        if (resultsShown) Ui.UpdateMenuNav(true);
        if (RallyInput.MinimapPressed) showMinimap = !showMinimap;

        if (!started)
        {
            countdown -= Time.deltaTime;
            int step = Mathf.CeilToInt(countdown);
            if (step < lastBeep && step >= 1 && step <= 3)
            {
                lastBeep = step;
                if (audioCtrl) audioCtrl.PlayBeep(false);
            }
            if (countdown <= 0f)
            {
                started = true;
                raceStart = Time.time;
                if (audioCtrl) audioCtrl.PlayBeep(true);
                foreach (var c in cars) { c.Car.controlsEnabled = true; c.lapStartTime = 0f; }
            }
            return;
        }

        float rt = RaceTime;
        foreach (var c in cars) c.Tick(rt);

        int humans = HumanCount;
        for (int p = 0; p < humanPlayers.Count; p++)
            if (RallyInput.RespawnPressedFor(p, humans) && !humanPlayers[p].finished) humanPlayers[p].Respawn();

        var order = cars.OrderBy(c => c.finished ? 0 : 1)
                        .ThenBy(c => c.finished ? c.finishOrder : 0)
                        .ThenByDescending(c => c.finished ? 0f : c.Progress).ToList();
        for (int i = 0; i < order.Count; i++) order[i].position = i + 1;

        if (spectatorCam != null && order.Count > 0 && spectatorCam.target != order[0].transform)
            spectatorCam.SetTarget(order[0].transform, 99, 4);

        if (!TimeTrial && !resultsShown)
        {
            bool allCarsDone = cars.All(c => c.finished);
            if (allCarsDone || (firstFinishedAt > 0f && Time.time - firstFinishedAt >= 10.0f))
                ShowResults();
        }

        if (resultsShown && RallyInput.RestartPressed) Continue();
    }

    public void OnLapCompleted(RaceCar car, float lapTime, int missedSectors, float penalty)
    {
        if (car.isPlayer && missedSectors > 0)
            Flash($"PÁLYARÖVIDÍTÉS: +{penalty:0} mp", 3f);
        if (fastestLap < 0f || lapTime < fastestLap) { fastestLap = lapTime; fastestLapCar = car; }

        if (TimeTrial)
        {
            if (bestRecord < 0f || lapTime < bestRecord)
            {
                bestRecord = lapTime;
                PlayerPrefs.SetFloat(RecordKey, lapTime);
                PlayerPrefs.Save();
                Flash("ÚJ PÁLYACSÚCS! " + GameSession.FormatTime(lapTime), 3f);
            }
            else if (missedSectors == 0) Flash("Köridő: " + GameSession.FormatTime(lapTime), 2f);
            return;
        }

        if (car.lapsCompleted >= Laps && !car.finished)
        {
            car.Finish(RaceTime, 0f);
            car.finishOrder = ++finishCounter;
            if (firstFinishedAt < 0f)
            {
                firstFinishedAt = Time.time;
                Flash($"1. HELYEZETT: {car.driverName}! 10 MP A BEFUTÓIG!", 3.5f);
            }
            else if (car.isPlayer)
            {
                Flash(HumanCount > 1 ? $"{car.driverName} CÉLBA ÉRT!" : "CÉLBA ÉRTÉL!", 3.0f);
            }
        }
        else if (car.isPlayer && missedSectors == 0 && HumanCount == 1)
        {
            Flash(car.lapsCompleted == Laps - 1 ? "UTOLSÓ KÖR!" : $"{car.CurrentLap}. KÖR", 2f);
        }
    }

    void ShowResults()
    {
        resultsShown = true;
        var done = cars.Where(c => c.finished).OrderBy(c => c.finishTime).ToList();
        var rest = cars.Where(c => !c.finished).OrderByDescending(c => c.Progress).ToList();
        results = done.Concat(rest).ToList();
        for (int i = 0; i < results.Count; i++) results[i].position = i + 1;

        if (!rewardsGiven)
        {
            rewardsGiven = true;
            int bestHumanPos = results.Where(r => r.isPlayer).Select(r => results.IndexOf(r) + 1).DefaultIfEmpty(results.Count).Min();
            if (GameSession.Mode == GameMode.Career && bestHumanPos <= 3 && GameSession.CareerProgress <= GameSession.CareerEraIndex)
                GameSession.CareerProgress = GameSession.CareerEraIndex + 1;
        }

        if (GameSession.Mode == GameMode.GrandPrix && !pointsGiven)
        {
            pointsGiven = true;
            for (int i = 0; i < results.Count; i++)
            {
                int pts = i < GameSession.PointsTable.Length ? GameSession.PointsTable[i] : 0;
                if (results[i] == fastestLapCar) pts += 1;
                GameSession.AddPoints(results[i].driverName, pts);
            }
        }
    }

    void Continue()
    {
        if (GameSession.Mode == GameMode.GrandPrix) GameSession.NextGpRace();
        else GameSession.LoadMenu();
    }

    void Flash(string text, float seconds)
    {
        message = text;
        messageUntil = Mathf.Max(messageUntil, Time.time + seconds);
        if (seconds <= 0.3f) messageUntil = Time.time + seconds;
    }

    void BuildMinimap()
    {
        var pts = new List<Vector2>();
        for (int i = 0; i < path.main.Length; i += 3) pts.Add(new Vector2(path.main[i].x, path.main[i].z));
        Vector2 min = pts[0], max = pts[0];
        foreach (var p in pts) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
        mapPts = pts.ToArray();
        mapMin = min;
        Vector2 size = max - min;
        mapScale = 190f / Mathf.Max(size.x, size.y);
    }

    Vector2 MapPos(Vector3 world)
    {
        Vector2 p = (new Vector2(world.x, world.z) - mapMin) * mapScale;
        return new Vector2(mapRect.x + (16f + p.x) * Ui.U, mapRect.yMax - (16f + p.y) * Ui.U);
    }

    void OnGUI()
    {
        if (humanPlayers.Count == 0) return;

        if (HumanCount == 1)
            DrawSingleHud();
        else
            DrawSplitHud();

        // Közös visszaszámláló lámpa & RAJT felirat középen
        if (!started || RaceTime < 1.2f)
        {
            float U = Ui.U;
            if (!started && !TimeTrial)
            {
                Ui.Panel(Ui.Centered(250, 520, 68), 0.76f);
                Ui.Text(Ui.Centered(255, 250, 58), "FUTAM", 32, TextAnchor.MiddleCenter, Ui.Accent);
                Ui.Text(Ui.R(Screen.width / U * 0.5f, 255, 260, 58), $"{Laps} KÖR", 32, TextAnchor.MiddleCenter, Color.white);
            }

            int lit = started ? 4 : Mathf.Clamp(4 - Mathf.CeilToInt(countdown), 0, 3);
            Rect box = Ui.Centered(110, 380, 104);
            Ui.Panel(box, 0.84f);
            for (int i = 0; i < 3; i++)
            {
                Color col = started ? new Color(0.2f, 1f, 0.3f) : (i < lit ? new Color(1f, 0.16f, 0.12f) : new Color(0.24f, 0.06f, 0.06f));
                Ui.Rect(new Rect(box.x + (36 + i * 116) * U, box.y + 18 * U, 74 * U, 68 * U), col);
            }
            if (started) Ui.Text(Ui.Centered(230, 500, 110), "RAJT!", 92, TextAnchor.MiddleCenter, Ui.GreenAccent);
        }

        if (!TimeTrial && !resultsShown && firstFinishedAt > 0f)
        {
            float rem = Mathf.Max(0f, 10.0f - (Time.time - firstFinishedAt));
            Ui.PanelBorder(Ui.Centered(44, 460, 48), Ui.Accent, 0.88f);
            Ui.Text(Ui.Centered(46, 460, 44), $"VERSENY ZÁRÁSA: {rem:0.0} mp", 24, TextAnchor.MiddleCenter, Ui.Accent);
        }

        if (Time.time < messageUntil && !string.IsNullOrEmpty(message))
            Ui.Text(new Rect(0, Screen.height * 0.24f, Screen.width, 90 * Ui.U), message, 44, TextAnchor.MiddleCenter, Ui.Accent);

        if (paused) DrawPause();
        if (resultsShown) DrawResults();
    }

    void GroundAllStreetLamps()
    {
        foreach (var tr in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (tr == null || tr.name != "StreetLamp") continue;
            var pole = tr.Find("Pole");
            if (pole == null) continue;
            Vector3 probe = tr.position + Vector3.up * 6.5f;
            float groundY = float.NegativeInfinity;
            foreach (var h in Physics.RaycastAll(probe, Vector3.down, 45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (h.collider == null || h.collider.isTrigger || h.collider.transform.IsChildOf(tr)) continue;
                if (h.point.y > tr.position.y + 1.5f) continue;
                if (h.point.y > groundY) groundY = h.point.y;
            }
            if (!float.IsNegativeInfinity(groundY))
            {
                float topY = tr.position.y + 6.8f;
                float botY = groundY - 0.55f;
                float hLen = Mathf.Max(2.0f, topY - botY);
                pole.position = new Vector3(tr.position.x, (topY + botY) * 0.5f, tr.position.z);
                pole.localScale = new Vector3(pole.localScale.x, hLen * 0.5f, pole.localScale.z);
            }
            // Gyermek ütközők kikapcsolása és közvetlenül a StreetLamp gyökérre tett trigger,
            // hogy a BreakableLampPole.OnTriggerEnter MINDIG lefusson ütközéskor!
            foreach (var c in tr.GetComponentsInChildren<Collider>(true))
                if (c != null && c.transform != tr) c.enabled = false;
            var rootCol = tr.GetComponent<CapsuleCollider>() ?? tr.gameObject.AddComponent<CapsuleCollider>();
            rootCol.isTrigger = true;
            float colH = Mathf.Max(6.0f, pole.localScale.y * 2f);
            rootCol.height = colH;
            rootCol.radius = 0.55f;
            rootCol.center = new Vector3(0f, pole.localPosition.y, 0f);
            if (tr.GetComponent<BreakableLampPole>() == null)
                tr.gameObject.AddComponent<BreakableLampPole>();
        }
    }

    void EnsureTrackItemBoxes()
    {
        var existing = FindObjectsByType<ItemBox>(FindObjectsSortMode.None);
        if (existing.Length >= 35) return;
        for (int i = 0; i < existing.Length; i++)
            if (existing[i] != null) Destroy(existing[i].gameObject);
        float[] fracs = { 0.10f, 0.24f, 0.38f, 0.52f, 0.66f, 0.80f, 0.92f };
        int n = path.Count;
        foreach (float f in fracs)
        {
            int idx = Mathf.Clamp(Mathf.RoundToInt(n * f), 12, n - 12);
            if (path.lakeMask != null && path.lakeMask.Length > idx && path.lakeMask[idx])
                idx = path.Wrap(idx + 14);
            Vector3 cPos = path.Point(idx);
            Vector3 t = path.Tangent(idx);
            Vector3 right = Vector3.Cross(Vector3.up, t);
            float span = Mathf.Min(2.45f, path.width * 0.20f);
            for (int lane = -2; lane <= 2; lane++)
                ItemBox.Spawn(null, cPos + right * (lane * span), Quaternion.LookRotation(t));
        }
    }

    void DrawViewportPowerupEffects(RaceCar rc, float vw, float vh)
    {
        var pu = rc != null ? rc.GetComponent<CarPowerups>() : null;
        if (pu == null) return;
        float U = Ui.U;

        // 1. 10 mp-es Varázsgomba hallucinációs ábrák lebegése a játékos nézetén belül
        if (pu.MushroomActive)
        {
            float env = Mathf.Clamp01(pu.mushroomTimer < 1f ? pu.mushroomTimer : 1f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
            Color edgeCol = Color.Lerp(new Color(0.85f, 0.14f, 0.95f, 0.18f * env), new Color(0.18f, 0.95f, 0.88f, 0.24f * env), pulse);
            Ui.Rect(Ui.R(0, 0, vw, 18), edgeCol);
            Ui.Rect(Ui.R(0, vh - 18, vw, 18), edgeCol);
            Ui.Rect(Ui.R(0, 0, 18, vh), edgeCol);
            Ui.Rect(Ui.R(vw - 18, 0, 18, vh), edgeCol);

            Matrix4x4 prevM = GUI.matrix;
            for (int i = 0; i < pu.hallucinations.Count; i++)
            {
                var h = pu.hallucinations[i];
                Texture2D spr = ProceduralTextures.HallucinationSprite(h.kind);
                if (!spr) continue;
                float sz = (vw < 700 ? 115f : 175f) * h.scale * U;
                float cx = h.x * vw * U;
                float cy = h.y * vh * U;
                GUIUtility.RotateAroundPivot(h.rot, new Vector2(cx, cy));
                GUI.color = new Color(1f, 0.94f + 0.06f * Mathf.Sin(Time.time * 7f + h.phase), 1f, 0.92f * env);
                GUI.DrawTexture(new Rect(cx - sz * 0.5f, cy - sz * 0.5f, sz, sz), spr, ScaleMode.ScaleToFit);
                GUI.matrix = prevM;
            }
            GUI.color = Color.white;
        }

        // 2. 10 mp-es Cigi / Joint tömény füstfelhő — éppen hogy átlátni a ködön!
        if (pu.SmokeActive)
        {
            float fadeOut = Mathf.Clamp01(pu.smokeTimer / 1.15f);
            float fadeIn = Mathf.Clamp01((10.0f - pu.smokeTimer) / 0.35f + 0.25f);
            float env = Mathf.Min(fadeIn, fadeOut);
            Ui.Rect(new Rect(0f, 0f, vw * U, vh * U), new Color(0.76f, 0.78f, 0.80f, 0.48f * env));

            Texture2D cloud = ProceduralTextures.SmokeCloud();
            if (cloud)
            {
                Matrix4x4 prevM = GUI.matrix;
                float t = Time.time;
                for (int i = 0; i < 16; i++)
                {
                    float uOff = Mathf.PingPong(i * 0.23f + t * 0.05f + Mathf.Sin(t * (0.40f + i * 0.03f) + i) * 0.18f, 1f);
                    float vOff = Mathf.PingPong(i * 0.19f + t * 0.04f + Mathf.Cos(t * (0.34f + i * 0.03f) + i * 2f) * 0.18f, 1f);
                    float w = vw * (0.62f + (i % 4) * 0.15f) * U;
                    float h = vh * (0.68f + (i % 3) * 0.16f) * U;
                    float cx = Mathf.Lerp(0.08f, 0.92f, uOff) * vw * U;
                    float cy = Mathf.Lerp(0.08f, 0.92f, vOff) * vh * U;
                    GUIUtility.RotateAroundPivot(t * ((i % 2 == 0) ? 11f : -13f) + i * 29f, new Vector2(cx, cy));
                    float shade = 0.82f + (i % 3) * 0.05f;
                    GUI.color = new Color(shade, shade + 0.01f, shade + 0.02f, (0.64f + 0.14f * Mathf.Sin(t * 2.1f + i)) * env);
                    GUI.DrawTexture(new Rect(cx - w * 0.5f, cy - h * 0.5f, w, h), cloud, ScaleMode.StretchToFill);
                    GUI.matrix = prevM;
                }
                GUI.color = Color.white;
            }
        }

        // 3. Törött szélvédő effekt (Tata Öreg-tó nyugdíjas elütésekor)
        if (rc.Car != null && rc.Car.CrackedWindshieldActive)
        {
            Texture2D crack = ProceduralTextures.CrackedWindshieldIcon();
            if (crack)
            {
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(rc.Car.CrackedWindshieldTimer));
                GUI.DrawTexture(new Rect(0f, 0f, vw * U, vh * U), crack, ScaleMode.StretchToFill);
                GUI.color = Color.white;
            }
        }
        if (rc.Car != null && rc.Car.InvertSteerActive)
            Ui.Text(new Rect(0f, 88 * U, vw * U, 34 * U), $"KOCCINTÓS! FORDÍTOTT KORMÁNY ({rc.Car.InvertSteerTimer:0.0} mp)", 18, TextAnchor.MiddleCenter, new Color(1f, 0.42f, 0.25f));
        if (rc.Car != null && rc.Car.OilSlipActive)
            Ui.Text(new Rect(0f, 122 * U, vw * U, 30 * U), $"OLAJCSÚSZÁS ({rc.Car.OilSlipTimer:0.0} mp)", 16, TextAnchor.MiddleCenter, new Color(0.98f, 0.84f, 0.14f));

        // 4. Rossz irány jelzés: behajtani tilos tábla + szöveg alatta
        if (rc.portalFlashTimer > 0f)
        {
            float a = Mathf.Clamp01(rc.portalFlashTimer / 0.34f);
            Ui.Rect(new Rect(0f, 0f, vw * U, vh * U), new Color(0.32f, 1.0f, 0.24f, a * 0.42f));
        }

        if (rc.WrongWay)
        {
            Texture2D sign = ProceduralTextures.WrongWaySignIcon();
            float ssz = (vw < 700 ? 86f : 128f) * U;
            float sx = (vw * U - ssz) * 0.5f;
            float sy = 150f * U;
            if (sign) GUI.DrawTexture(new Rect(sx, sy, ssz, ssz), sign, ScaleMode.ScaleToFit);
            Ui.Text(new Rect(0f, sy + ssz + 6f * U, vw * U, 44f * U), "Hülye vagy, rossz irány!", 28, TextAnchor.MiddleCenter, new Color(1f, 0.24f, 0.22f));
        }
    }

    void DrawHeldPowerupBadge(RaceCar rc, Rect cardRect, int playerIdx, bool compact)
    {
        var pu = rc != null ? rc.GetComponent<CarPowerups>() : null;
        float U = Ui.U;
        PowerupType item = pu != null ? pu.heldItem : PowerupType.None;
        Color borderCol = item == PowerupType.TurboBoost ? Ui.CyanAccent
                        : (item == PowerupType.MagicMushroom ? new Color(0.95f, 0.25f, 0.85f)
                        : (item == PowerupType.SmokeJoint ? new Color(0.45f, 0.95f, 0.45f)
                        : (item == PowerupType.PenisRocket ? new Color(1f, 0.42f, 0.66f)
                        : (item == PowerupType.TrafficCone ? new Color(1f, 0.54f, 0.12f)
                        : (item == PowerupType.Shield ? Color.HSVToRGB(Mathf.Repeat(Time.time * 0.9f, 1f), 0.85f, 1f)
                        : (item == PowerupType.OilBarrel ? new Color(0.98f, 0.80f, 0.10f)
                        : (item == PowerupType.HomingMissile ? new Color(0.94f, 0.18f, 0.16f)
                        : (item == PowerupType.AlienUFO ? new Color(0.24f, 1.0f, 0.45f)
                        : new Color(0.45f, 0.50f, 0.58f)))))))));
        Ui.PanelBorder(cardRect, borderCol, item == PowerupType.None ? 0.50f : 0.86f);

        string keyTxt = RallyInput.HasPadFor(playerIdx)
            ? "[X]"
            : (playerIdx == 0 ? "[E]" : (playerIdx == 1 ? "[BACK/RALT]" : (playerIdx == 2 ? "[9]" : "[NUM0]")));
        if (item == PowerupType.None)
        {
            Texture2D q = ProceduralTextures.QuestionMarkIcon();
            if (q)
            {
                float isz = Mathf.Min(cardRect.width, cardRect.height) * 0.44f;
                GUI.color = new Color(1f, 1f, 1f, 0.55f);
                GUI.DrawTexture(new Rect(cardRect.center.x - isz * 0.5f, cardRect.y + 8 * U, isz, isz), q, ScaleMode.ScaleToFit);
                GUI.color = Color.white;
            }
            Ui.Text(new Rect(cardRect.x, cardRect.yMax - 24 * U, cardRect.width, 20 * U),
                compact ? "ÜRES" : $"TÁRGY {keyTxt}", compact ? 11 : 13, TextAnchor.MiddleCenter, new Color(0.8f, 0.84f, 0.9f, 0.7f));
            return;
        }

        string label = CarPowerups.ItemName(item);
        if (item == PowerupType.PenisRocket && pu != null && pu.heldCharges > 0)
            label = $"Rakéta ×{pu.heldCharges}";
        Texture2D iconTex = item == PowerupType.TurboBoost ? ProceduralTextures.SpeedyBagIcon()
                          : (item == PowerupType.PenisRocket ? ProceduralTextures.PenisRocketIcon()
                          : (item == PowerupType.TrafficCone ? ProceduralTextures.TrafficConeIcon()
                          : (item == PowerupType.Shield ? ProceduralTextures.ShieldIcon()
                          : (item == PowerupType.OilBarrel ? ProceduralTextures.OilBarrelIcon()
                          : (item == PowerupType.HomingMissile ? ProceduralTextures.HomingMissileIcon()
                          : (item == PowerupType.AlienUFO ? ProceduralTextures.AlienUfoIcon() : null))))));
        if (!compact)
        {
            if (iconTex != null)
            {
                float isz = cardRect.height * 0.56f;
                GUI.DrawTexture(new Rect(cardRect.center.x - isz * 0.5f, cardRect.y + 6 * U, isz, isz), iconTex, ScaleMode.ScaleToFit);
                Ui.Text(new Rect(cardRect.x + 4 * U, cardRect.yMax - 44 * U, cardRect.width - 8 * U, 24 * U),
                    label, 14, TextAnchor.MiddleCenter, borderCol);
                Ui.Text(new Rect(cardRect.x + 4 * U, cardRect.yMax - 22 * U, cardRect.width - 8 * U, 20 * U),
                    keyTxt, 12, TextAnchor.MiddleCenter, Color.white);
            }
            else
            {
                Ui.Text(new Rect(cardRect.x + 6 * U, cardRect.y + 10 * U, cardRect.width - 12 * U, 44 * U),
                    label, 16, TextAnchor.MiddleCenter, borderCol);
                Ui.Text(new Rect(cardRect.x + 6 * U, cardRect.yMax - 36 * U, cardRect.width - 12 * U, 28 * U),
                    $"AKTIVÁLÁS: {keyTxt}", 15, TextAnchor.MiddleCenter, Color.white);
            }
        }
        else
        {
            if (iconTex != null)
                GUI.DrawTexture(new Rect(cardRect.x + 6 * U, cardRect.y + 6 * U, 26 * U, 26 * U), iconTex, ScaleMode.ScaleToFit);
            Ui.Text(new Rect(cardRect.x + (iconTex != null ? 30 * U : 4 * U), cardRect.y + 4 * U, cardRect.width - (iconTex != null ? 34 * U : 8 * U), 28 * U),
                label, 10, TextAnchor.MiddleCenter, borderCol);
            Ui.Text(new Rect(cardRect.x + 4 * U, cardRect.yMax - 24 * U, cardRect.width - 8 * U, 20 * U),
                keyTxt, 11, TextAnchor.MiddleCenter, Color.white);
        }
    }

    void DrawSingleHud()
    {
        float U = Ui.U;
        float vw = Screen.width / U;
        float vh = Screen.height / U;
        DrawViewportPowerupEffects(player, vw, vh);
        var playerPu = player.GetComponent<CarPowerups>();

        if (cam == null || cam.mode != 2) DrawNameTags(Camera.main, new Rect(0, 0, Screen.width, Screen.height));

        if (!TimeTrial)
        {
            Ui.Text(Ui.R(26, 16, 120, 74), $"{player.position}", 68, TextAnchor.MiddleLeft, Ui.Accent);
            Ui.Text(Ui.R(84, 22, 110, 32), "HELY", 22, TextAnchor.MiddleLeft, Color.white);
            Ui.Text(Ui.R(84, 48, 110, 32), $"/ {cars.Count}", 22, TextAnchor.MiddleLeft, new Color(0.85f, 0.85f, 0.88f));

            var order = cars.OrderBy(c => c.position).ToList();
            float ly = 96;
            for (int i = 0; i < order.Count; i++)
            {
                var c = order[i];
                Rect row = Ui.R(24, ly + i * 36, 305, 32);
                Ui.Panel(row, c.isPlayer ? 0.82f : 0.62f);
                Ui.Rect(new Rect(row.x, row.y, 5 * U, row.height), c.color);
                var port = DriverAvatars.Get(c.avatar).Portrait;
                if (port) GUI.DrawTexture(new Rect(row.x + 7 * U, row.y + 2 * U, 28 * U, 28 * U), port, ScaleMode.ScaleToFit);
                Ui.Text(new Rect(row.x + 40 * U, row.y, 32 * U, row.height), $"{c.position}", 19, TextAnchor.MiddleLeft, c.isPlayer ? Ui.Accent : Color.white);
                Ui.Text(new Rect(row.x + 68 * U, row.y, 185 * U, row.height), c.driverName, 19, TextAnchor.MiddleLeft, c.isPlayer ? Ui.Accent : Color.white);
                if (c.finished)
                {
                    Rect finRect = new Rect(row.xMax - 54 * U, row.y + 5 * U, 48 * U, 22 * U);
                    Ui.Rect(finRect, Ui.GreenAccent);
                    Ui.Text(finRect, "CÉL", 14, TextAnchor.MiddleCenter, Color.black, false);
                }
            }
        }
        else
        {
            Ui.Panel(Ui.R(24, 20, 340, 120), 0.72f);
            Ui.Text(Ui.R(38, 26, 310, 36), "IDŐFUTAM", 26, TextAnchor.MiddleLeft, Ui.Accent);
            Ui.Text(Ui.R(38, 64, 310, 30), "Előző: " + GameSession.FormatTime(player.lastLap), 21);
            Ui.Text(Ui.R(38, 96, 310, 30), "Rekord: " + GameSession.FormatTime(bestRecord), 21, TextAnchor.MiddleLeft, Ui.GreenAccent);
        }

        if (playerPu != null && playerPu.MushroomActive)
        {
            Ui.PanelBorder(Ui.Centered(48, 480, 44), new Color(0.95f, 0.25f, 0.85f), 0.86f);
            Ui.Text(Ui.Centered(50, 480, 40), $"VARÁZSGOMBA TRIP! ({playerPu.mushroomTimer:0.0} mp)", 20, TextAnchor.MiddleCenter, new Color(1f, 0.55f, 1f));
        }
        else if (playerPu != null && playerPu.SmokeActive)
        {
            Ui.PanelBorder(Ui.Centered(48, 460, 44), new Color(0.45f, 0.95f, 0.45f), 0.86f);
            Ui.Text(Ui.Centered(50, 460, 40), $"Cigaretta Bagaretta! ({playerPu.smokeTimer:0.0} mp)", 20, TextAnchor.MiddleCenter, Color.white);
        }

        if (player.Car.BananaSlipped)
        {
            Ui.PanelBorder(Ui.Centered(90, 440, 48), Ui.Accent, 0.84f);
            Ui.Text(Ui.Centered(92, 440, 44), "BANÁNCSÚSZÁS! MEGPÖRDÜLTÉL!", 20, TextAnchor.MiddleCenter, Ui.Accent);
        }
        else if (player.Car.InWater)
        {
            Ui.PanelBorder(Ui.Centered(90, 520, 52), Ui.CyanAccent, 0.80f);
            Ui.Text(Ui.Centered(92, 520, 48), "VÍZBEN! HAJTS KI A PARTON VISSZA A PÁLYÁRA!", 21, TextAnchor.MiddleCenter, Ui.CyanAccent);
        }
        else if (player.Car.DriftComboScore > 5)
        {
            Ui.Panel(Ui.Centered(22, 340, 56), 0.74f);
            Ui.Text(Ui.Centered(24, 340, 52), $"DRIFT  +{player.Car.DriftComboScore}   ({player.Car.DriftMultiplier:0.0}x)", 26, TextAnchor.MiddleCenter, Ui.CyanAccent);
        }

        float rx = Screen.width / U - 320;
        if (!TimeTrial)
        {
            Ui.Text(Ui.R(rx, 16, 120, 70), $"{Mathf.Min(player.CurrentLap, Laps)}", 64, TextAnchor.MiddleRight, Color.white);
            Ui.Text(Ui.R(rx + 128, 22, 160, 32), "KÖR", 24, TextAnchor.MiddleLeft, Ui.Accent);
            Ui.Text(Ui.R(rx + 128, 48, 160, 32), $"/ {Laps}", 22, TextAnchor.MiddleLeft, Color.white);
        }
        Ui.Panel(Ui.R(rx + 10, 92, 290, 108), 0.68f);
        Ui.Text(Ui.R(rx + 22, 98, 268, 30), "Legjobb:  " + GameSession.FormatTime(player.bestLap), 20, TextAnchor.MiddleLeft, Color.white);
        Ui.Text(Ui.R(rx + 22, 130, 268, 30), "Előző:    " + GameSession.FormatTime(player.lastLap), 20, TextAnchor.MiddleLeft, new Color(0.85f, 0.85f, 0.90f));
        Ui.Text(Ui.R(rx + 22, 164, 268, 30), "Köridő:   " + GameSession.FormatTime(started ? RaceTime - player.lapStartTime : 0f), 20, TextAnchor.MiddleLeft, Ui.Accent);

        if (player.Car.DriftAngleDeg > 4f && player.Car.SpeedKmh > 18f)
        {
            Ui.Text(Ui.Centered(940, 200, 44), $"{player.Car.DriftAngleDeg:0}°", 36, TextAnchor.MiddleCenter,
                player.Car.Drifting ? Ui.CyanAccent : Color.white);
        }

        // Életerő (HP) csík középen a műszerfal felett
        float hpN = player.Car.HealthNormalized;
        Rect hpBg = Ui.Centered(978, 340, 22);
        Ui.PanelBorder(hpBg, new Color(0.35f, 0.38f, 0.44f), 0.78f);
        Color hpCol = hpN > 0.5f ? Ui.GreenAccent : (hpN > 0.25f ? Ui.Accent : new Color(0.95f, 0.18f, 0.14f));
        Ui.Rect(new Rect(hpBg.x + 3 * U, hpBg.y + 3 * U, (hpBg.width - 6 * U) * hpN, hpBg.height - 6 * U), hpCol);
        Ui.Text(hpBg, $"ÉLETERŐ: {Mathf.CeilToInt(player.Car.Health)} / {Mathf.RoundToInt(player.Car.MaxHealth)} HP", 13, TextAnchor.MiddleCenter, Color.white, false);

        Rect dash = Ui.Centered(1006, 460, 56);
        Ui.Panel(dash, 0.78f);
        Ui.Text(new Rect(dash.x + 14 * U, dash.y, 145 * U, dash.height), $"{player.Car.SpeedKmh:0} km/h", 26, TextAnchor.MiddleLeft, Color.white);
        string gearStr = player.Car.Gear == 0 ? "N" : (player.Car.Gear < 0 ? "R" : player.Car.Gear.ToString());
        Rect gearBox = new Rect(dash.x + 168 * U, dash.y + 10 * U, 38 * U, 36 * U);
        Ui.Rect(gearBox, new Color(0.22f, 0.25f, 0.30f));
        Ui.Text(gearBox, gearStr, 24, TextAnchor.MiddleCenter, Ui.Accent);

        float rpmN = player.Car.RpmNormalized;
        for (int d = 0; d < 8; d++)
        {
            bool lit = rpmN >= (d + 0.5f) / 8f;
            Color dc = !lit ? new Color(0.24f, 0.26f, 0.30f)
                : (d < 5 ? new Color(0.20f, 0.65f, 1.0f) : (d < 7 ? new Color(1.0f, 0.80f, 0.10f) : new Color(1.0f, 0.18f, 0.14f)));
            Ui.Rect(new Rect(dash.x + (220 + d * 28) * U, dash.y + 17 * U, 20 * U, 22 * U), dc);
        }

        float bx = Screen.width / U - 86;
        Rect boostBg = Ui.R(bx, 720, 44, 240);
        Ui.PanelBorder(boostBg, new Color(0.45f, 0.50f, 0.58f), 0.72f);
        float fillH = Mathf.Clamp01(player.Car.Nitro) * (boostBg.height - 8 * U);
        Color boostCol = player.Car.Boosting ? Ui.CyanAccent : Ui.GreenAccent;
        Ui.Rect(new Rect(boostBg.x + 4 * U, boostBg.yMax - 4 * U - fillH, boostBg.width - 8 * U, fillH), boostCol);
        Ui.Text(new Rect(boostBg.x, boostBg.y + boostBg.height * 0.4f, boostBg.width, 40 * U), "⚡", 28, TextAnchor.MiddleCenter, Ui.Accent);
        Ui.Text(Ui.R(bx - 16, 968, 78, 26), "NITRO", 15, TextAnchor.MiddleCenter, player.Car.Boosting ? Ui.CyanAccent : Color.white);

        Ui.Text(Ui.R(Screen.width / U - 290, 998, 170, 50), $"{player.Car.DriftMultiplier:0.0}X", 34, TextAnchor.MiddleRight, Color.white);
        Ui.Text(Ui.R(Screen.width / U - 110, 998, 90, 50), $"{player.Car.TotalDriftScore:000}", 32, TextAnchor.MiddleCenter, Ui.Accent);
        DrawHeldPowerupBadge(player, Ui.R(Screen.width / U - 294, 832, 186, 118), 0, false);

        if (showMinimap)
        {
            mapRect = Ui.R(22, 815, 220, 220);
            Ui.Panel(mapRect, 0.45f);
            for (int i = 0; i < mapPts.Length; i++)
            {
                Vector2 p = MapPos(new Vector3(mapPts[i].x, 0, mapPts[i].y));
                Ui.Rect(new Rect(p.x - 1.5f * U, p.y - 1.5f * U, 3 * U, 3 * U), Color.white);
            }
            Vector2 sp = MapPos(path.main[0]);
            Ui.Rect(new Rect(sp.x - 4 * U, sp.y - 4 * U, 8 * U, 8 * U), Color.black);
            foreach (var c in cars)
            {
                Vector2 p = MapPos(c.transform.position);
                float s = c.isPlayer ? 12 : 8;
                if (c.isPlayer) Ui.Rect(new Rect(p.x - (s / 2 + 2) * U, p.y - (s / 2 + 2) * U, (s + 4) * U, (s + 4) * U), Color.black);
                Ui.Rect(new Rect(p.x - s / 2 * U, p.y - s / 2 * U, s * U, s * U), c.color);
            }
        }
        Ui.Text(Ui.R(22, 1044, 1280, 26),
            RallyInput.HasPadFor(0)
                ? "Kontroller: RT/LT Gáz/Fék | A Kézifék | LB Nitro | X Tárgy | RB Hátranézés | Y Vissza   (Billentyűzet: WASD + Space + Shift + E)"
                : "W/S: Gáz/Fék  A/D: Kormány  SPACE: Drift  SHIFT: Nitro  E: Tárgy  C: Hátranézés  R: Vissza  M: Térkép",
            15, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.78f));
    }

    void DrawSplitHud()
    {
        int humans = HumanCount;
        // Éles elválasztó vonalak az osztott képernyők között
        if (humans == 2)
        {
            Ui.Rect(new Rect(0, Screen.height * 0.5f - 2f, Screen.width, 4f), new Color(0.06f, 0.08f, 0.12f, 0.95f));
        }
        else
        {
            Ui.Rect(new Rect(Screen.width * 0.5f - 2f, 0, 4f, Screen.height), new Color(0.06f, 0.08f, 0.12f, 0.95f));
            Ui.Rect(new Rect(0, Screen.height * 0.5f - 2f, Screen.width, 4f), new Color(0.06f, 0.08f, 0.12f, 0.95f));
        }

        for (int p = 0; p < humanPlayers.Count; p++)
        {
            var rc = humanPlayers[p];
            Rect camRect = GetViewportRect(p, humans);
            Rect vp = new Rect(
                camRect.x * Screen.width,
                (1f - camRect.y - camRect.height) * Screen.height,
                camRect.width * Screen.width,
                camRect.height * Screen.height);

            if (p < humanCams.Count && humanCams[p].mode != 2)
                DrawNameTags(humanCams[p].GetComponent<Camera>(), vp);

            GUI.BeginGroup(vp);
            float U = Ui.U;
            float vw = vp.width / U;
            float vh = vp.height / U;
            DrawViewportPowerupEffects(rc, vw, vh);
            Color pCol = GameSession.SplitPlayerColors[p];

            // Bal felső: Játékos jelző + helyezés + fotó
            Ui.PanelBorder(Ui.R(14, 12, 240, 58), pCol, 0.78f);
            var port = DriverAvatars.Get(rc.avatar).Portrait;
            if (port) GUI.DrawTexture(Ui.R(20, 17, 46, 46), port, ScaleMode.ScaleToFit);
            Ui.Text(Ui.R(74, 14, 110, 30), $"J{p + 1}", 22, TextAnchor.MiddleLeft, pCol);
            Ui.Text(Ui.R(74, 40, 170, 26), $"{rc.position}. / {cars.Count} HELY", 17, TextAnchor.MiddleLeft, Color.white);
            if (rc.finished)
            {
                Ui.Rect(Ui.R(188, 18, 56, 24), Ui.GreenAccent);
                Ui.Text(Ui.R(188, 18, 56, 24), "CÉL", 14, TextAnchor.MiddleCenter, Color.black, false);
            }

            // Jobb felső: Körszámláló + köridő
            Ui.Panel(Ui.R(vw - 216, 12, 202, 58), 0.74f);
            Ui.Text(Ui.R(vw - 206, 14, 182, 30), $"KÖR: {Mathf.Min(rc.CurrentLap, Laps)}/{Laps}", 20, TextAnchor.MiddleRight, Ui.Accent);
            Ui.Text(Ui.R(vw - 206, 40, 182, 26), GameSession.FormatTime(started ? RaceTime - rc.lapStartTime : 0f), 17, TextAnchor.MiddleRight, Color.white);

            // Vízben / Banáncsúszás / Drift figyelmeztetés felül középen
            if (rc.Car.BananaSlipped)
            {
                Ui.PanelBorder(Ui.R((vw - 240) * 0.5f, 14, 240, 34), Ui.Accent, 0.84f);
                Ui.Text(Ui.R((vw - 240) * 0.5f, 14, 240, 34), "BANÁNCSÚSZÁS!", 16, TextAnchor.MiddleCenter, Ui.Accent);
            }
            else if (rc.Car.InWater)
            {
                Ui.PanelBorder(Ui.R((vw - 280) * 0.5f, 14, 280, 36), Ui.CyanAccent, 0.84f);
                Ui.Text(Ui.R((vw - 280) * 0.5f, 14, 280, 36), "VÍZBEN – HAJTS A PARTRA!", 15, TextAnchor.MiddleCenter, Ui.CyanAccent);
            }
            else if (rc.Car.DriftComboScore > 5)
            {
                Ui.Panel(Ui.R((vw - 240) * 0.5f, 14, 240, 34), 0.72f);
                Ui.Text(Ui.R((vw - 240) * 0.5f, 14, 240, 34), $"DRIFT +{rc.Car.DriftComboScore}", 17, TextAnchor.MiddleCenter, Ui.CyanAccent);
            }
            var splitPu = rc.GetComponent<CarPowerups>();
            if (splitPu != null && splitPu.MushroomActive)
            {
                Ui.PanelBorder(Ui.R((vw - 250) * 0.5f, 52, 250, 30), new Color(0.95f, 0.25f, 0.85f), 0.84f);
                Ui.Text(Ui.R((vw - 250) * 0.5f, 52, 250, 30), $"VARÁZSGOMBA! {splitPu.mushroomTimer:0.0}mp", 14, TextAnchor.MiddleCenter, new Color(1f, 0.55f, 1f));
            }
            else if (splitPu != null && splitPu.SmokeActive)
            {
                Ui.PanelBorder(Ui.R((vw - 230) * 0.5f, 52, 230, 30), new Color(0.45f, 0.95f, 0.45f), 0.84f);
                Ui.Text(Ui.R((vw - 230) * 0.5f, 52, 230, 30), $"Cigaretta Bagaretta! {splitPu.smokeTimer:0.0}mp", 13, TextAnchor.MiddleCenter, Color.white);
            }
            DrawHeldPowerupBadge(rc, Ui.R(vw - 150, 76, 136, 62), p, true);

            // Alsó közép: Kompakt Életerő (HP) csík + sebességmérő + fokozat + 8-LED RPM
            float dw = Mathf.Min(360f, vw - 140f);
            float shpN = rc.Car.HealthNormalized;
            Rect shpBg = Ui.R((vw - dw) * 0.5f, vh - 70, dw, 14);
            Ui.Panel(shpBg, 0.78f);
            Color shpCol = shpN > 0.5f ? Ui.GreenAccent : (shpN > 0.25f ? Ui.Accent : new Color(0.95f, 0.18f, 0.14f));
            Ui.Rect(new Rect(shpBg.x + 2 * U, shpBg.y + 2 * U, (shpBg.width - 4 * U) * shpN, shpBg.height - 4 * U), shpCol);
            Rect dash = Ui.R((vw - dw) * 0.5f, vh - 52, dw, 42);
            Ui.Panel(dash, 0.80f);
            Ui.Text(new Rect(dash.x + 10 * U, dash.y, 120 * U, dash.height), $"{rc.Car.SpeedKmh:0} km/h", 20, TextAnchor.MiddleLeft, Color.white);
            string gearStr = rc.Car.Gear == 0 ? "N" : (rc.Car.Gear < 0 ? "R" : rc.Car.Gear.ToString());
            Rect gb = new Rect(dash.x + 128 * U, dash.y + 7 * U, 30 * U, 28 * U);
            Ui.Rect(gb, new Color(0.22f, 0.25f, 0.30f));
            Ui.Text(gb, gearStr, 18, TextAnchor.MiddleCenter, Ui.Accent);
            float rpmN = rc.Car.RpmNormalized;
            for (int d = 0; d < 8; d++)
            {
                bool lit = rpmN >= (d + 0.5f) / 8f;
                Color dc = !lit ? new Color(0.24f, 0.26f, 0.30f)
                    : (d < 5 ? new Color(0.20f, 0.65f, 1.0f) : (d < 7 ? new Color(1.0f, 0.80f, 0.10f) : new Color(1.0f, 0.18f, 0.14f)));
                Ui.Rect(new Rect(dash.x + (168 + d * 22) * U, dash.y + 12 * U, 15 * U, 18 * U), dc);
            }

            // Jobb alsó: Nitro mérő
            Rect nBg = Ui.R(vw - 38, vh - 150, 24, 136);
            Ui.PanelBorder(nBg, new Color(0.45f, 0.50f, 0.58f), 0.72f);
            float fh = Mathf.Clamp01(rc.Car.Nitro) * (nBg.height - 6 * U);
            Ui.Rect(new Rect(nBg.x + 3 * U, nBg.yMax - 3 * U - fh, nBg.width - 6 * U, fh), rc.Car.Boosting ? Ui.CyanAccent : Ui.GreenAccent);

            GUI.EndGroup();
        }

        // 3 játékosnál a 4. negyedben ÉLŐ KÖZVETÍTÉS + Térkép/Ranglista
        if (humans == 3)
        {
            Rect q4 = new Rect(Screen.width * 0.5f, Screen.height * 0.5f, Screen.width * 0.5f, Screen.height * 0.5f);
            GUI.BeginGroup(q4);
            float U = Ui.U;
            float vw = q4.width / U;
            Ui.Panel(Ui.R(14, 12, 310, 38), 0.75f);
            Ui.Text(Ui.R(24, 12, 290, 38), "ÉLŐ KÖZVETÍTÉS – ÉLLOVAS", 17, TextAnchor.MiddleLeft, Ui.Accent);
            var order = cars.OrderBy(c => c.position).Take(6).ToList();
            for (int i = 0; i < order.Count; i++)
            {
                var c = order[i];
                Ui.Panel(Ui.R(14, 56 + i * 28, 240, 24), 0.65f);
                Ui.Text(Ui.R(22, 56 + i * 28, 224, 24), $"{c.position}. {c.driverName}", 15, TextAnchor.MiddleLeft, c.isPlayer ? Ui.Accent : Color.white);
            }
            Ui.Text(Ui.R(vw - 260, 12, 246, 36), $"{Laps} KÖRÖS FUTAM", 17, TextAnchor.MiddleRight, Color.white);
            GUI.EndGroup();
        }
    }

    void DrawNameTags(Camera c, Rect vpScreen)
    {
        if (!c) return;
        foreach (var rc in cars)
        {
            Vector3 sp = c.WorldToScreenPoint(rc.transform.position + Vector3.up * 2.85f);
            if (sp.z <= 0f || sp.z > 95f) continue;
            float tx = sp.x, ty = Screen.height - sp.y;
            if (!vpScreen.Contains(new Vector2(tx, ty))) continue;
            var port = DriverAvatars.Get(rc.avatar).Portrait;
            if (port)
            {
                // 2x nagyobb pilóta portré az autók felett (52x52px a korábbi 26x26px helyett!)
                Ui.Rect(new Rect(tx - 28 * Ui.U, ty - 82 * Ui.U, 56 * Ui.U, 56 * Ui.U), rc.color);
                GUI.DrawTexture(new Rect(tx - 26 * Ui.U, ty - 80 * Ui.U, 52 * Ui.U, 52 * Ui.U), port);
            }
            // Kompakt Életerő csík a portré alatt
            float hpN = rc.Car.HealthNormalized;
            Rect hBg = new Rect(tx - 28 * Ui.U, ty - 25 * Ui.U, 56 * Ui.U, 5 * Ui.U);
            Ui.Rect(hBg, new Color(0.12f, 0.12f, 0.14f, 0.85f));
            Color hCol = hpN > 0.5f ? Ui.GreenAccent : (hpN > 0.25f ? Ui.Accent : new Color(0.95f, 0.18f, 0.14f));
            Ui.Rect(new Rect(hBg.x + 1 * Ui.U, hBg.y + 1 * Ui.U, (hBg.width - 2 * Ui.U) * hpN, hBg.height - 2 * Ui.U), hCol);

            Ui.Text(new Rect(tx - 80 * Ui.U, ty - 19 * Ui.U, 160 * Ui.U, 24 * Ui.U),
                rc.driverName, 15, TextAnchor.MiddleCenter, rc.isPlayer ? Ui.Accent : Color.white);
        }
    }

    void DrawPause()
    {
        Ui.BeginNavGui();
        Ui.Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.65f));
        Ui.Text(new Rect(0, 210 * Ui.U, Screen.width, 90 * Ui.U), "SZÜNET", 72, TextAnchor.MiddleCenter, Ui.Accent);
        if (Ui.Button(Ui.Centered(370, 400, 68), "Folytatás")) { paused = false; Time.timeScale = 1f; }
        if (Ui.Button(Ui.Centered(456, 400, 68), "Újraindítás")) GameSession.LoadTrack(GameSession.TrackIndex);
        if (Ui.Button(Ui.Centered(542, 400, 68), "Tálcára tétel")) Ui.MinimizeWindow();
        if (Ui.Button(Ui.Centered(628, 400, 68), "Főmenü")) GameSession.LoadMenu();
    }

    void DrawResults()
    {
        Ui.BeginNavGui();
        Ui.Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.72f));
        Rect box = Ui.Centered(85, 1340, 820);
        Ui.PanelBorder(box, Ui.GreenAccent, 0.90f);

        string title = SplitScreen
            ? $"OSZTOTT KÉPERNYŐS ({HumanCount} FŐ) VÉGEREDMÉNY"
            : (GameSession.Mode == GameMode.GrandPrix
                ? $"GRAND PRIX {GameSession.GpRound + 1}/{GameSession.GpTracks.Length}. FUTAM – EREDMÉNY"
                : (GameSession.Mode == GameMode.Career ? $"KARRIER: {GameSession.Eras[GameSession.CareerEraIndex].name.ToUpper()}" : "VERSENY VÉGEREDMÉNY"));
        Ui.Text(Ui.Centered(105, 1280, 60), title, 40, TextAnchor.MiddleCenter, Ui.Accent);
        Ui.Text(Ui.Centered(162, 1280, 36), path.trackName, 24, TextAnchor.MiddleCenter, Ui.GreenAccent);

        float x0 = (Screen.width / Ui.U - 1260) * 0.5f;
        float y = 225;
        Ui.Text(Ui.R(x0, y, 60, 36), "HELY", 20, TextAnchor.MiddleLeft, Color.gray);
        Ui.Text(Ui.R(x0 + 70, y, 280, 36), "PILÓTA", 20, TextAnchor.MiddleLeft, Color.gray);
        Ui.Text(Ui.R(x0 + 360, y, 240, 36), "AUTÓ", 20, TextAnchor.MiddleLeft, Color.gray);
        Ui.Text(Ui.R(x0 + 610, y, 190, 36), "IDŐ", 20, TextAnchor.MiddleLeft, Color.gray);
        Ui.Text(Ui.R(x0 + 810, y, 170, 36), "BÜNTETÉS", 20, TextAnchor.MiddleLeft, Color.gray);
        Ui.Text(Ui.R(x0 + 990, y, 220, 36), "LEGGYORSABB", 20, TextAnchor.MiddleLeft, Color.gray);
        y += 42;

        for (int i = 0; i < results.Count && i < 8; i++)
        {
            var c = results[i];
            Color col = c.isPlayer ? (HumanCount > 1 ? GameSession.SplitPlayerColors[Mathf.Max(0, c.playerIndex)] : Ui.Accent) : Color.white;
            Ui.Panel(Ui.R(x0 - 8, y, 1260, 48), c.isPlayer ? 0.85f : 0.48f);
            Ui.Rect(Ui.R(x0 + 52, y + 4, 6, 40), c.color);
            var port = DriverAvatars.Get(c.avatar).Portrait;
            if (port) GUI.DrawTexture(Ui.R(x0 + 64, y + 4, 40, 40), port);

            Ui.Text(Ui.R(x0 + 6, y, 44, 48), $"{i + 1}.", 26, TextAnchor.MiddleLeft, col);
            Ui.Text(Ui.R(x0 + 114, y, 240, 48), c.driverName + (c == fastestLapCar ? " *" : ""), 23, TextAnchor.MiddleLeft, col);
            carModelNames.TryGetValue(c, out string mName);
            Ui.Text(Ui.R(x0 + 360, y, 240, 48), mName ?? "-", 20, TextAnchor.MiddleLeft, new Color(0.82f, 0.85f, 0.90f));
            string t = c.finished ? GameSession.FormatTime(c.finishTime) : "nem ért célba";
            Ui.Text(Ui.R(x0 + 610, y, 190, 48), t, 22, TextAnchor.MiddleLeft, col);
            string pen = c.cutPenalty > 0f ? $"+{c.cutPenalty:0}s" : "+00:00.000";
            Ui.Text(Ui.R(x0 + 810, y, 170, 48), pen, 19, TextAnchor.MiddleLeft, c.cutPenalty > 0f ? new Color(1f, 0.4f, 0.35f) : Color.gray);
            Ui.Text(Ui.R(x0 + 990, y, 220, 48), GameSession.FormatTime(c.bestLap), 22, TextAnchor.MiddleLeft, col);
            y += 54;
        }

        string next = GameSession.Mode == GameMode.GrandPrix
            ? (GameSession.GpRound + 1 < GameSession.GpTracks.Length ? "Következő futam" : "Végeredmény")
            : "Tovább a menübe";
        if (Ui.Button(Ui.Centered(760, 420, 66), next + "  (ENTER)", 26, true)) Continue();
        if (GameSession.Mode != GameMode.GrandPrix && Ui.Button(Ui.Centered(836, 420, 56), "Újra ezen a pályán", 24))
            GameSession.LoadTrack(GameSession.TrackIndex);
    }
}
