using System.Collections.Generic;
using UnityEngine;

// A választható járművek (egységesített azonos teljesítménnyel és sebességgel minden típus között):
// RALLY, DRIFT, VERSENY, KLASSZIKUS és EXTRA (Bevásárlókocsi, Babajáróka, stb.).
// Mindkét oldalon valósághű, szimmetrikus 3D alufelnikkel és féktárcsával!
public static class CarModels
{
    const string Dir = "CarModels/Kenney/";

    public class Entry
    {
        public string name;
        public string file;
        public string baseMeshFile;
        public string tier;
        public int tierIndex;
        public string drive;
        public int hp = 450;
        public int weightKg = 1100;
        public int price;
        public float accelFactor = 1f;
        public float topSpeedFactor = 1f;
        public float gripFactor = 1f;
        public float driftSlipBonus = 1f;
        public float gravelFactor = 1f;
        public bool excludeFromRandomAi;

        GameObject prefab;
        Texture2D preview;
        public string MeshResourceFile => string.IsNullOrEmpty(baseMeshFile) ? file : baseMeshFile;
        public bool IsProcedural => file == "shopping-cart" || file == "baby-walker" || file == "race-formula"
            || file == "battle-bus" || file == "batmobile" || file == "lowrider" || file == "hearse"
            || file == "hunter-car" || file == "bathtub" || file == "police-car"
            || file == "ecto-1" || file == "rick-ship";
        public GameObject Prefab => prefab ? prefab : (prefab = Resources.Load<GameObject>(Dir + MeshResourceFile));
        public Texture2D Preview => preview ? preview : (preview = Resources.Load<Texture2D>(Dir + "Previews/" + file)
                                  ?? (string.IsNullOrEmpty(baseMeshFile) ? null : Resources.Load<Texture2D>(Dir + "Previews/" + baseMeshFile)));
    }

    public static readonly string[] TierNames = { "RALLY", "DRIFT", "VERSENY", "KLASSZIKUS", "EXTRA" };

    public static readonly Entry[] All =
    {
        // --- KLASSZIKUS ---
        new Entry { name = "Klasszikus Szedán",   file = "sedan",            tier = "KLASSZIKUS", tierIndex = 0, drive = "AWD", price = 0 },
        new Entry { name = "Városi Taxi RX",      file = "taxi",             tier = "KLASSZIKUS", tierIndex = 0, drive = "AWD", price = 600 },

        // --- RALLY ---
        new Entry { name = "Terep Raid Dakar",    file = "suv",              tier = "RALLY", tierIndex = 1, drive = "AWD", price = 0 },
        new Entry { name = "Rendőrautó",          file = "police-car",       tier = "RALLY", tierIndex = 1, drive = "AWD", price = 0 },
        new Entry { name = "Group B Turbo",       file = "hatchback-sports", tier = "RALLY", tierIndex = 2, drive = "AWD", price = 0 },
        new Entry { name = "Safari Rally Szedán", file = "safari-rally",     baseMeshFile = "sedan-sports", tier = "RALLY", tierIndex = 2, drive = "AWD", price = 1500 },
        new Entry { name = "Sport Szedán B",      file = "sedan-sports",     tier = "RALLY", tierIndex = 2, drive = "AWD", price = 1600 },
        new Entry { name = "Luxus Terep RX",      file = "suv-luxury",       tier = "RALLY", tierIndex = 3, drive = "AWD", price = 1900 },
        new Entry { name = "WRC Super Rally",     file = "wrc-rally1",       baseMeshFile = "hatchback-sports", tier = "RALLY", tierIndex = 4, drive = "AWD", price = 2400 },

        // --- DRIFT ---
        new Entry { name = "Drift Spec S15",      file = "drift-s15",        baseMeshFile = "sedan-sports",     tier = "DRIFT", tierIndex = 3, drive = "RWD", price = 0 },
        new Entry { name = "Touge RX Coupe",      file = "drift-coupe",      baseMeshFile = "hatchback-sports", tier = "DRIFT", tierIndex = 3, drive = "RWD", price = 1500 },
        new Entry { name = "V8 Izom Drift GT",   file = "drift-muscle",     baseMeshFile = "sedan",            tier = "DRIFT", tierIndex = 3, drive = "RWD", price = 2100 },

        // --- VERSENY ---
        new Entry { name = "TCR Túraautó",        file = "race-tcr",         baseMeshFile = "sedan-sports",     tier = "VERSENY", tierIndex = 4, drive = "AWD", price = 1800 },
        new Entry { name = "GT3 Endurance",       file = "race",             tier = "VERSENY", tierIndex = 4, drive = "AWD", price = 2600 },
        new Entry { name = "Le Mans Prototípus",  file = "race-future",      tier = "VERSENY", tierIndex = 5, drive = "AWD", price = 3200 },
        new Entry { name = "Formula Apex F1",     file = "race-formula",     tier = "VERSENY", tierIndex = 5, drive = "RWD", price = 3500 },

        // --- EXTRA ---
        new Entry { name = "Bevásárlókocsi",      file = "shopping-cart",    tier = "EXTRA",  tierIndex = 0, drive = "AWD", price = 0,   excludeFromRandomAi = true },
        new Entry { name = "Babajáróka",          file = "baby-walker",      tier = "EXTRA",  tierIndex = 0, drive = "AWD", price = 0,   excludeFromRandomAi = true },
        new Entry { name = "Fortnite Battle Bus", file = "battle-bus",       tier = "EXTRA",  tierIndex = 0, drive = "AWD", price = 0,   excludeFromRandomAi = true },
        new Entry { name = "Batmobil",            file = "batmobile",        tier = "EXTRA",  tierIndex = 0, drive = "AWD", price = 0,   excludeFromRandomAi = true },
        new Entry { name = "Stricis Lowrider",    file = "lowrider",         tier = "EXTRA",  tierIndex = 0, drive = "RWD", price = 0,   excludeFromRandomAi = true },
        new Entry { name = "Halottaskocsi",       file = "hearse",           tier = "EXTRA",  tierIndex = 0, drive = "RWD", price = 0,   excludeFromRandomAi = true },
        new Entry { name = "Vadász Terepjáró",    file = "hunter-car",       tier = "EXTRA",  tierIndex = 0, drive = "AWD", price = 0,   excludeFromRandomAi = true },
        new Entry { name = "Zuhanykád",           file = "bathtub",          tier = "EXTRA",  tierIndex = 0, drive = "AWD", price = 0,   excludeFromRandomAi = true },
        new Entry { name = "Szellemirtók Ecto-1", file = "ecto-1",           tier = "EXTRA",  tierIndex = 0, drive = "AWD", price = 0,   excludeFromRandomAi = true },
        new Entry { name = "Rick űrhajója",       file = "rick-ship",        tier = "EXTRA",  tierIndex = 0, drive = "AWD", price = 0,   excludeFromRandomAi = true },
    };

    public static readonly string[] WheelStyleNames = { "Gyári", "Verseny", "Sötét", "Klasszikus", "Terep", "Turbó-tárcsa" };
    static readonly string[] WheelNodes = { "wheel-front-left", "wheel-front-right", "wheel-back-left", "wheel-back-right" };
    static readonly string[] Pivots = { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };

    static readonly int MainTexId = Shader.PropertyToID("_MainTex");
    static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int PatternColorId = Shader.PropertyToID("_PatternColor");
    static readonly int AccentColorId = Shader.PropertyToID("_AccentColor");
    static readonly int PatternId = Shader.PropertyToID("_Pattern");
    static readonly int FinishId = Shader.PropertyToID("_Finish");
    static readonly int RoughMapId = Shader.PropertyToID("_RoughnessMap");
    static readonly int UseRoughSplitId = Shader.PropertyToID("_UseRoughnessSplit");
    static readonly int RimPowerId = Shader.PropertyToID("_RimPower");
    static readonly int RimIntId = Shader.PropertyToID("_RimIntensity");
    static readonly int UseMaskId = Shader.PropertyToID("_UseVertexMask");
    static readonly int BoundsMinId = Shader.PropertyToID("_CarBoundsMin");
    static readonly int BoundsSizeId = Shader.PropertyToID("_CarBoundsSize");
    static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");

    static Shader carShader;
    public static Shader CarShader
    {
        get
        {
            if (carShader == null) carShader = Shader.Find("RallyGame/RallyCarLivery");
            if (carShader == null) carShader = Resources.Load<Material>("ShaderRefs/CarLiveryMat")?.shader;
            if (carShader == null) carShader = Shader.Find("Universal Render Pipeline/Lit");
            if (carShader == null) carShader = Shader.Find("Standard");
            return carShader;
        }
    }

    public static int Count => All.Length;
    public static Entry Get(int i) => All[Mathf.Clamp(i, 0, All.Length - 1)];

    public static int IndexOf(string file)
    {
        for (int i = 0; i < All.Length; i++)
            if (All[i].file == file) return i;
        return 0;
    }

    public static int[] IndicesUpToTier(int maxTier)
    {
        var list = new List<int>();
        for (int i = 0; i < All.Length; i++)
            if (!All[i].excludeFromRandomAi && All[i].tierIndex <= maxTier) list.Add(i);
        return list.ToArray();
    }

    public static int[] IndicesInTier(string tier)
    {
        var list = new List<int>();
        for (int i = 0; i < All.Length; i++)
            if (All[i].tier == tier) list.Add(i);
        return list.ToArray();
    }

    public static Transform EnsureChassisPivot(Transform root)
    {
        var piv = root.Find("ChassisPivot");
        if (piv == null)
        {
            var go = new GameObject("ChassisPivot");
            piv = go.transform;
            piv.SetParent(root, false);
            piv.localPosition = Vector3.zero;
            piv.localRotation = Quaternion.identity;
        }
        return piv;
    }

    public static void Apply(GameObject car, CarStyle s, bool withSeatedDriver = true)
    {
        Transform root = car.transform;
        Transform chassis = EnsureChassisPivot(root);

        DestroyChildIfExists(root, "Model");
        DestroyChildIfExists(chassis, "Model");
        DestroyChildIfExists(chassis, "SeatedDriver");
        DestroyChildIfExists(chassis, "RobinPassenger");
        DestroyChildIfExists(chassis, "MortyPassenger");
        var oldRobin = chassis.GetComponent<BatRobinGrapple>();
        if (oldRobin != null) Object.DestroyImmediate(oldRobin);
        var oldMorty = chassis.GetComponent<MortyPortalEscape>();
        if (oldMorty != null) Object.DestroyImmediate(oldMorty);
        var oldBusDrop = chassis.GetComponent<BattleBusDropper>();
        if (oldBusDrop != null) Object.DestroyImmediate(oldBusDrop);
        var oldTubDrain = chassis.GetComponent<BathtubDrain>();
        if (oldTubDrain != null) Object.DestroyImmediate(oldTubDrain);
        var oldMoney = chassis.GetComponent<LowriderMoneySpray>();
        if (oldMoney != null) Object.DestroyImmediate(oldMoney);
        var piv = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            piv[i] = root.Find(Pivots[i]);
            if (!piv[i]) continue;
            for (int c = piv[i].childCount - 1; c >= 0; c--)
                Object.DestroyImmediate(piv[i].GetChild(c).gameObject);
        }

        var entry = Get(s.carModel);
        bool isCart = entry.file == "shopping-cart";
        bool isWalker = entry.file == "baby-walker";
        bool isBus = entry.file == "battle-bus";
        bool isBat = entry.file == "batmobile";
        bool isLow = entry.file == "lowrider";
        bool isHearse = entry.file == "hearse";
        bool isHunter = entry.file == "hunter-car";
        bool isTub = entry.file == "bathtub";
        bool isPolice = entry.file == "police-car";
        bool isEcto = entry.file == "ecto-1";
        bool isRick = entry.file == "rick-ship";
        bool isCustomExtra = isBus || isBat || isLow || isHearse || isHunter || isTub || isPolice || isEcto || isRick;
        bool isFormula = entry.file == "race-formula";
        bool isNovelty = isCart || isWalker;

        GameObject model;
        Bounds bodyBounds = new Bounds(new Vector3(0f, 0.45f, 0f), new Vector3(1.3f, 0.9f, 2.7f));

        if (entry.IsProcedural)
        {
            model = ProceduralCarBuilder.BuildProceduralVehicle(entry.file, s, out bodyBounds);
            model.transform.SetParent(chassis, false);
        }
        else
        {
            if (!entry.Prefab) { Debug.LogWarning("Hiányzó autómodell: " + entry.MeshResourceFile); return; }
            model = Object.Instantiate(entry.Prefab, chassis);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            var builtInSpoiler = FindDeep(model.transform, "spoiler");
            if (builtInSpoiler) builtInSpoiler.gameObject.SetActive(false);
            var builtInChar = FindDeep(model.transform, "character");
            if (builtInChar) builtInChar.gameObject.SetActive(false);
        }

        var mw = new Transform[4];
        for (int i = 0; i < 4; i++) mw[i] = FindDeep(model.transform, WheelNodes[i]);
        if (mw[0] == null || mw[2] == null) return;

        if (!entry.IsProcedural && Local(root, mw[0]).z < Local(root, mw[2]).z)
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        float wheelbase = Local(root, mw[0]).z - Local(root, mw[2]).z;
        float scale = 2.67f / Mathf.Max(0.05f, wheelbase);
        model.transform.localScale = Vector3.one * scale;

        var cc = car.GetComponent<CarController>();
        Vector3 target = Vector3.zero, center = Vector3.zero;
        for (int i = 0; i < 4; i++)
        {
            center += Local(root, mw[i]);
            target += (cc && cc.wheelPoints != null && cc.wheelPoints.Length > i)
                ? cc.wheelPoints[i].localPosition + new Vector3(0f, isNovelty ? -0.34f : -0.43f, 0f)
                : Vector3.zero;
        }
        model.transform.localPosition += (target - center) / 4f;

        if (!entry.IsProcedural)
        {
            var body = FindDeep(model.transform, "body") ?? model.transform;
            if (body)
            {
                bodyBounds = ComputeBoundsInSpace(model.transform, body);
                var bodyMf = body.GetComponent<MeshFilter>();
                Bounds liveryLocalBounds = (bodyMf && bodyMf.sharedMesh) ? bodyMf.sharedMesh.bounds : bodyBounds;

                foreach (var r in body.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    bool isMainBody = r.transform == body || r.gameObject.name.Contains("body");
                    ApplyLiveryRenderer(r, s, isMainBody, liveryLocalBounds);
                }
            }
            ProceduralCarBuilder.AttachClassBodykit(entry.file, model.transform, bodyBounds, s);
        }

        CarAccessories.Attach(root, model.transform, bodyBounds, s, false, isNovelty || isCustomExtra, isFormula);

        if (withSeatedDriver)
        {
            // Dinamikus sofőrméret és üléspozíció az adott autó valós (méretezett) karosszéria-arányaihoz igazítva!
            float bodyH = Mathf.Max(0.72f, bodyBounds.size.y * scale);
            float bodyW = Mathf.Max(1.00f, bodyBounds.size.x * scale);
            float bodyBotY = bodyBounds.min.y * scale + model.transform.localPosition.y;
            float sizeRatio = Mathf.Clamp(Mathf.Sqrt((bodyH / 1.38f) * (bodyW / 1.80f)), 0.74f, 1.12f);

            bool isClosedRoof = !isNovelty && !isFormula && !isLow && !isBat && !isTub && !isRick;
            float xOff = -0.28f * Mathf.Clamp(bodyW / 1.80f, 0.85f, 1.12f);
            bool centerSeat = isNovelty || isFormula || isTub || entry.MeshResourceFile.StartsWith("race");

            // Bevásárlókocsi és Babajáróka: a sofőr arányosan felnagyítva, hogy X/Y szélei kitöltsék a járművet!
            float cartScale = Mathf.Clamp((0.59f * scale) / 0.275f, 2.0f, 2.45f);
            float walkerScale = Mathf.Clamp((0.47f * scale) / 0.275f, 1.85f, 2.25f);

            Vector3 seatPos = isWalker
                ? new Vector3(0f, 0.79f, -0.14f)
                : (isCart
                    ? new Vector3(0f, 0.68f, -0.10f)
                    : (isBus
                        ? new Vector3(-0.34f, 0.90f, 0.82f)
                        : (isBat
                            ? new Vector3(-0.30f, 0.44f, -0.08f)
                            : (isLow
                                ? new Vector3(-0.34f, 0.42f, -0.02f)
                                : (isTub
                                    ? new Vector3(0f, 0.62f, -0.06f)
                                    : (isHearse
                                        ? new Vector3(xOff, 0.54f, 0.30f)
                                        : (isPolice
                                            ? new Vector3(xOff, 0.56f, 0.08f)
                                            : (isEcto
                                                ? new Vector3(xOff, 0.54f, 0.14f)
                                                : (isRick
                                                    ? new Vector3(-0.36f, 0.62f, -0.04f)
                                                    : (isHunter
                                                        ? new Vector3(xOff, 0.74f, 0.06f)
                                                        : (isFormula
                                                            ? new Vector3(0f, 0.30f, -0.06f)
                                                            : (centerSeat
                                                                ? new Vector3(0f, bodyBotY + bodyH * 0.24f, -0.08f)
                                                                : new Vector3(xOff, bodyBotY + bodyH * 0.30f, -0.04f)))))))))))));

            float drvScale = isCart ? cartScale
                           : (isWalker ? walkerScale
                           : (isFormula ? 0.78f
                           : (isBat ? 0.86f
                           : (isTub ? 0.90f
                           : Mathf.Clamp(sizeRatio * 0.92f, 0.76f, 1.08f)))));

            if (isClosedRoof)
            {
                float cabRoofLocal = isBus ? 2.02f : (isHunter ? 1.62f : (isHearse ? 1.44f : bodyBounds.max.y));
                float ceilingY = cabRoofLocal * scale + model.transform.localPosition.y - 0.06f;
                float maxHeadTop = ceilingY - 0.04f;
                float desiredSeatY = maxHeadTop - 0.76f * drvScale;
                float minFloorY = bodyBotY + 0.14f;
                seatPos.y = Mathf.Clamp(desiredSeatY, minFloorY, maxHeadTop - 0.48f);

                float avail = Mathf.Max(0.42f, maxHeadTop - seatPos.y);
                if (0.76f * drvScale > avail)
                    drvScale = Mathf.Clamp(avail / 0.76f, 0.64f, drvScale);
            }
            var drv = DriverRig.BuildSeated(chassis, s, seatPos, drvScale, !isNovelty && !isFormula && !isCustomExtra);
            if (isWalker && drv != null)
                ProceduralCarBuilder.BuildWalkerLegs(drv, s.suitColor.a > 0.05f ? s.suitColor : DriverAvatars.Get(s.avatar).suitColor);

            if (isBat)
            {
                var robin = ProceduralCarBuilder.BuildRobinPassenger(chassis, new Vector3(0.30f, 0.44f, -0.08f), 0.82f);
                var grapple = chassis.gameObject.AddComponent<BatRobinGrapple>();
                grapple.robin = robin.transform;
                grapple.gunTip = FindDeep(robin.transform, "GrappleTip");
                grapple.cape = FindDeep(robin.transform, "RobinCape");
            }
            if (isRick)
            {
                var morty = ProceduralCarBuilder.BuildMortyPassenger(chassis, new Vector3(0.36f, 0.62f, -0.04f), 0.84f);
                var mp = chassis.gameObject.AddComponent<MortyPortalEscape>();
                mp.morty = morty.transform;
                mp.doorPivot = FindDeep(model.transform, "RickDoorPivot");
                mp.portalGunTip = FindDeep(morty.transform, "PortalGunTip");
            }
        }

        if (isBus)
            chassis.gameObject.AddComponent<BattleBusDropper>();
        if (isTub)
            chassis.gameObject.AddComponent<BathtubDrain>();
        if (isLow)
            chassis.gameObject.AddComponent<LowriderMoneySpray>();

        // Méretarányos kerekek felrakása MINDKÉT oldalra (látható külső kiállás, whitewall/terep/alufelni!)
        float wheelSizeScale = Mathf.Clamp(s.wheelScale, 0.94f, 1.16f);
        float avgDiam = 0f;
        float bodyHalfW = bodyBounds.extents.x * scale;
        bool isSuv = entry.file == "suv" || entry.file == "suv-luxury" || isHunter;
        bool isSedanOrRally = !isNovelty && !isFormula && !isBus && !isBat && !isLow && !isHearse && !isSuv;
        bool hasWhitewall = isLow || isHearse || isEcto;
        float widthScale = isFormula ? 1.15f : (isBat ? 1.08f : (isSuv || isBus ? 1.02f : 0.94f));

        for (int i = 0; i < 4; i++)
        {
            if (!mw[i] || !piv[i]) continue;
            piv[i].localRotation = Quaternion.identity;
            Vector3 wl = Local(root, mw[i]);
            bool isLeft = wl.x < 0f;
            float baseH = isTub ? 0.76f : isFormula ? (i < 2 ? 0.74f : 0.80f)
                        : (isBat ? (i < 2 ? 0.78f : 0.90f)
                        : (isBus ? 0.90f
                        : (isHunter ? 0.86f
                        : (isSuv ? 0.80f
                        : (isHearse ? 0.76f
                        : (isLow ? 0.74f
                        : (isSedanOrRally ? Mathf.Max(0.72f, WorldHeight(mw[i])) : Mathf.Max(0.68f, WorldHeight(mw[i])))))))));
            float targetH = (isNovelty ? (isWalker ? 0.38f : 0.42f) : baseH) * wheelSizeScale;
            avgDiam += targetH * 0.25f;

            float tireHalfW = targetH * 0.24f * widthScale;
            float minTrackX = isNovelty ? Mathf.Abs(wl.x)
                            : (isFormula ? 0.98f : Mathf.Max(Mathf.Abs(wl.x) + 0.05f, bodyHalfW - tireHalfW * 0.35f));
            float desiredX = Mathf.Sign(wl.x == 0f ? (isLeft ? -1f : 1f) : wl.x) * minTrackX;
            Vector3 offset = new Vector3(desiredX - piv[i].localPosition.x, 0f, wl.z - piv[i].localPosition.z);
            Transform wheel;

            if (isNovelty)
            {
                var nw = BuildCasterWheel(targetH, isWalker ? s.accentColor : s.bodyColor);
                nw.transform.SetParent(piv[i], false);
                nw.transform.localPosition = Vector3.zero;
                Object.DestroyImmediate(mw[i].gameObject);
                wheel = nw.transform;
            }
            else
            {
                int styleIdx = isBat ? 0 : isFormula ? 1 : (isLow ? 3 : (isSuv ? 4 : s.wheelStyle));
                Color rimCol = (isBat || isTub || isEcto) ? new Color(0.92f, 0.94f, 0.97f) : (isRick ? new Color(0.36f, 0.38f, 0.42f) : (isFormula ? s.patternColor : (isLow ? new Color(0.96f, 0.78f, 0.18f) : s.wheelColor)));
                Color hubOverride = isBat ? new Color(0.92f, 0.08f, 0.06f) : Color.clear;
                var nw = BuildRealisticAlloyWheel(styleIdx, targetH, rimCol, isLeft, i < 2, widthScale, hasWhitewall, hubOverride);
                if (isLow)
                {
                    var dollar = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    dollar.name = "DollarEmblem";
                    dollar.transform.SetParent(nw.transform, false);
                    float outS = isLeft ? -1f : 1f;
                    dollar.transform.localPosition = new Vector3(outS * (targetH * 0.24f * widthScale * 1.06f), 0f, 0f);
                    dollar.transform.localRotation = Quaternion.Euler(0f, isLeft ? 90f : -90f, 0f);
                    dollar.transform.localScale = Vector3.one * (targetH * 0.46f);
                    Object.DestroyImmediate(dollar.GetComponent<Collider>());
                    var dMat = new Material(Shader.Find("Sprites/Default") ?? CarShader);
                    dMat.mainTexture = ProceduralTextures.DollarRimIcon();
                    dollar.GetComponent<MeshRenderer>().sharedMaterial = dMat;
                }
                nw.transform.SetParent(piv[i], false);
                nw.transform.localPosition = Vector3.zero;
                Object.DestroyImmediate(mw[i].gameObject);
                wheel = nw.transform;
            }

            wheel.localPosition = offset;
            Vector3 cLocal = piv[i].InverseTransformPoint(WheelCenter(wheel));
            wheel.localPosition += offset - cLocal;
            wheel.name = "MW_" + i;
        }
        if (cc != null && avgDiam > 0.1f)
        {
            cc.wheelRadius = Mathf.Clamp(avgDiam * 0.5f, 0.20f, 0.48f);
            float rideLift = Mathf.Max(0f, (avgDiam - 0.72f) * 0.36f);
            if (rideLift > 0.005f) model.transform.localPosition += Vector3.up * rideLift;
        }
    }

    static void DestroyChildIfExists(Transform parent, string name)
    {
        var ch = parent.Find(name);
        if (ch) Object.DestroyImmediate(ch.gameObject);
    }

    static GameObject BuildCasterWheel(float diameter, Color hubCol)
    {
        var root = new GameObject("CasterWheel");
        float width = diameter * 0.46f;
        var tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tire.transform.SetParent(root.transform, false);
        tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        tire.transform.localScale = new Vector3(diameter, width * 0.5f, diameter);
        Object.DestroyImmediate(tire.GetComponent<Collider>());
        SetupWheelPart(tire, new Color(0.13f, 0.13f, 0.15f), 2);

        var hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        hub.transform.SetParent(root.transform, false);
        hub.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        hub.transform.localScale = new Vector3(diameter * 0.62f, width * 0.55f, diameter * 0.62f);
        Object.DestroyImmediate(hub.GetComponent<Collider>());
        SetupWheelPart(hub, hubCol, 1);
        return root;
    }

    // Valósághű gumiabroncs + színezett küllős alufelni + féktárcsa mindkét oldalon!
    // Valódi nyitott közepű 3D abroncs-gyűrű (nincs teli fekete fedlap a felni előtt!)
    static readonly Dictionary<string, Mesh> ringMeshCache = new Dictionary<string, Mesh>();

    static Mesh GetHollowRingMesh(string key, float outerR, float innerR, float halfW, float bevelRatio)
    {
        if (ringMeshCache.TryGetValue(key, out var cached) && cached != null) return cached;
        const int segs = 32;
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var uv = new List<Vector2>();
        var tris = new List<int>();

        // 8 keresztmetszeti pont a gumi/felni profilhoz (X = szélesség, R = sugár)
        float bw = halfW * bevelRatio;
        float midR = Mathf.Lerp(outerR, innerR, 0.22f);
        float[] px = { -halfW, -halfW, -bw, halfW * 0f + bw, halfW, halfW, bw, -bw };
        float[] pr = { innerR, midR, outerR, outerR, midR, innerR, innerR * 1.02f, innerR * 1.02f };

        // Egyszerű 6-szegmenses zárt gyűrűprofil (külső futófelület + két váll + két oldalfal + belső perem)
        Vector2[] prof =
        {
            new Vector2(-bw, outerR),
            new Vector2(bw, outerR),
            new Vector2(halfW, midR),
            new Vector2(halfW, innerR),
            new Vector2(-halfW, innerR),
            new Vector2(-halfW, midR),
        };

        int pLen = prof.Length;
        for (int i = 0; i < segs; i++)
        {
            float a0 = i / (float)segs * Mathf.PI * 2f;
            float a1 = (i + 1) / (float)segs * Mathf.PI * 2f;
            float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
            float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

            for (int e = 0; e < pLen; e++)
            {
                int ne = (e + 1) % pLen;
                Vector2 q0 = prof[e], q1 = prof[ne];
                Vector3 v00 = new Vector3(q0.x, c0 * q0.y, s0 * q0.y);
                Vector3 v01 = new Vector3(q1.x, c0 * q1.y, s0 * q1.y);
                Vector3 v10 = new Vector3(q0.x, c1 * q0.y, s1 * q0.y);
                Vector3 v11 = new Vector3(q1.x, c1 * q1.y, s1 * q1.y);

                Vector2 d = q1 - q0;
                Vector2 out2D = new Vector2(-d.y, d.x).normalized;
                Vector3 n0 = new Vector3(out2D.x, c0 * out2D.y, s0 * out2D.y);
                Vector3 n1 = new Vector3(out2D.x, c1 * out2D.y, s1 * out2D.y);

                int idx = v.Count;
                v.Add(v00); v.Add(v01); v.Add(v10); v.Add(v11);
                n.Add(n0); n.Add(n0); n.Add(n1); n.Add(n1);
                uv.Add(new Vector2(i / (float)segs, e / (float)pLen));
                uv.Add(new Vector2(i / (float)segs, (e + 1) / (float)pLen));
                uv.Add(new Vector2((i + 1) / (float)segs, e / (float)pLen));
                uv.Add(new Vector2((i + 1) / (float)segs, (e + 1) / (float)pLen));
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
                tris.Add(idx + 2); tris.Add(idx + 3); tris.Add(idx + 1);
            }
        }

        var mesh = new Mesh { name = "Ring_" + key };
        mesh.SetVertices(v);
        mesh.SetNormals(n);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        ringMeshCache[key] = mesh;
        return mesh;
    }

    static GameObject BuildHollowRingGo(string name, Transform parent, string cacheKey, float outerR, float innerR, float halfW, float bevelRatio, Color col, int finish)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = GetHollowRingMesh(cacheKey, outerR, innerR, halfW, bevelRatio);
        go.AddComponent<MeshRenderer>();
        SetupWheelPart(go, col, finish);
        return go;
    }

    static GameObject BuildRealisticAlloyWheel(int style, float diameter, Color rimColor, bool isLeft, bool isFront, float widthScale = 1f, bool whitewall = false, Color hubOverride = default)
    {
        var root = new GameObject("AlloyWheel");
        float radius = diameter * 0.5f;
        float width = diameter * 0.48f * widthScale;
        float halfW = width * 0.5f;
        float outSign = isLeft ? -1f : 1f;

        Color rubberCol = new Color(0.11f, 0.11f, 0.12f);
        Color innerBarrel = new Color(0.14f, 0.15f, 0.17f);
        Color rotorCol = new Color(0.68f, 0.70f, 0.74f);
        Color caliperCol = new Color(0.88f, 0.12f, 0.10f);

        // 1. Üreges gumiabroncs-gyűrű mintázattal + opcionális fehér oldalfal (Lowrider / Hearse)
        int rKey = Mathf.RoundToInt(diameter * 100f) * 100 + Mathf.RoundToInt(widthScale * 50f);
        BuildHollowRingGo("TireRing", root.transform, $"tire_{rKey}", radius, radius * 0.66f, halfW, 0.80f, rubberCol, 2);
        if (whitewall)
            BuildHollowRingGo("WhitewallRing", root.transform, $"ww_{rKey}", radius * 0.76f, radius * 0.66f, halfW * 1.015f, 0.94f, new Color(0.95f, 0.95f, 0.93f), 0);

        // 2. Fém külső felnigyűrű (szimmetrikus külső és belső perem — mindkét oldalon pontosan ugyanolyan színes!)
        BuildHollowRingGo("RimLipRing", root.transform, $"lip_{rKey}", radius * 0.67f, radius * 0.58f, halfW * 0.96f, 0.94f, rimColor, 1);

        // Mélyen középre süllyesztett sötét belső felnidob (nem zárja le az oldalakat!)
        var dishCore = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        dishCore.name = "DishCore";
        dishCore.transform.SetParent(root.transform, false);
        dishCore.transform.localPosition = new Vector3(-outSign * halfW * 0.20f, 0f, 0f);
        dishCore.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        dishCore.transform.localScale = new Vector3(diameter * 0.59f, halfW * 0.34f, diameter * 0.59f);
        Object.DestroyImmediate(dishCore.GetComponent<Collider>());
        SetupWheelPart(dishCore, innerBarrel, 2);

        // 3. Ventilált acél féktárcsa + piros féknyereg tisztán láthatóan a küllők mögött
        var rotor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rotor.name = "BrakeRotor";
        rotor.transform.SetParent(root.transform, false);
        rotor.transform.localPosition = new Vector3(outSign * halfW * 0.24f, 0f, 0f);
        rotor.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        rotor.transform.localScale = new Vector3(diameter * 0.50f, halfW * 0.08f, diameter * 0.50f);
        Object.DestroyImmediate(rotor.GetComponent<Collider>());
        SetupWheelPart(rotor, rotorCol, 1);

        // 4. Stílus szerinti 3D küllők & felni-agy a nyitott külső síkon
        float spokeX = outSign * halfW * 0.72f;
        Color spokeCol = (style == 2) ? new Color(0.28f, 0.30f, 0.34f) : rimColor;
        Color hubCol = hubOverride.a > 0.05f ? hubOverride : ((style == 1 || style == 5) ? new Color(0.92f, 0.74f, 0.16f) : rimColor);

        if (style == 5) // Turbó-tárcsa
        {
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.transform.SetParent(root.transform, false);
            disc.transform.localPosition = new Vector3(spokeX, 0f, 0f);
            disc.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            disc.transform.localScale = new Vector3(diameter * 0.62f, halfW * 0.12f, diameter * 0.62f);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            SetupWheelPart(disc, rimColor, 1);

            for (int k = 0; k < 6; k++)
            {
                var fin = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fin.transform.SetParent(root.transform, false);
                fin.transform.localPosition = new Vector3(spokeX + outSign * halfW * 0.10f, 0f, 0f);
                fin.transform.localRotation = Quaternion.Euler(k * 30f, 0f, 0f);
                fin.transform.localScale = new Vector3(halfW * 0.12f, diameter * 0.042f, diameter * 0.56f);
                Object.DestroyImmediate(fin.GetComponent<Collider>());
                SetupWheelPart(fin, innerBarrel, 2);
            }
        }
        else if (style == 3) // Klasszikus tálcás + küllők
        {
            var classicDish = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            classicDish.transform.SetParent(root.transform, false);
            classicDish.transform.localPosition = new Vector3(spokeX, 0f, 0f);
            classicDish.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            classicDish.transform.localScale = new Vector3(diameter * 0.50f, halfW * 0.14f, diameter * 0.50f);
            Object.DestroyImmediate(classicDish.GetComponent<Collider>());
            SetupWheelPart(classicDish, rimColor, 1);
            hubCol = new Color(0.86f, 0.88f, 0.91f);
        }
        else
        {
            int spokes = style == 0 ? 5 : (style == 1 ? 6 : (style == 2 ? 10 : 6));
            float spokeThick = style == 2 ? 0.040f : (style == 4 ? 0.090f : 0.064f);
            for (int k = 0; k < spokes; k++)
            {
                float ang = k * (360f / spokes);
                float rad = ang * Mathf.Deg2Rad;
                float rDist = radius * 0.36f;
                var spk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                spk.name = "Spoke_" + k;
                spk.transform.SetParent(root.transform, false);
                spk.transform.localPosition = new Vector3(spokeX, Mathf.Sin(rad) * rDist, Mathf.Cos(rad) * rDist);
                spk.transform.localRotation = Quaternion.Euler(-ang, 0f, 0f);
                spk.transform.localScale = new Vector3(halfW * 0.18f, diameter * spokeThick, radius * 0.56f);
                Object.DestroyImmediate(spk.GetComponent<Collider>());
                SetupWheelPart(spk, spokeCol, 1);
            }

            if (style == 4) // Terep beadlock csavarok a peremen
            {
                for (int b = 0; b < 8; b++)
                {
                    float rad = b * (Mathf.PI * 2f / 8f);
                    float rB = radius * 0.65f;
                    var bolt = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bolt.transform.SetParent(root.transform, false);
                    bolt.transform.localPosition = new Vector3(outSign * halfW * 0.92f, Mathf.Sin(rad) * rB, Mathf.Cos(rad) * rB);
                    bolt.transform.localScale = Vector3.one * (diameter * 0.045f);
                    Object.DestroyImmediate(bolt.GetComponent<Collider>());
                    SetupWheelPart(bolt, new Color(0.88f, 0.88f, 0.90f), 1);
                }
            }
        }

        // Központi csavar / felni-agy és piros féknyereg
        var centerCap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        centerCap.name = "CenterCap";
        centerCap.transform.SetParent(root.transform, false);
        centerCap.transform.localPosition = new Vector3(outSign * halfW * 0.82f, 0f, 0f);
        centerCap.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        centerCap.transform.localScale = new Vector3(diameter * 0.19f, halfW * 0.16f, diameter * 0.19f);
        Object.DestroyImmediate(centerCap.GetComponent<Collider>());
        SetupWheelPart(centerCap, hubCol, 1);

        var cal = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cal.name = "BrakeCaliper";
        cal.transform.SetParent(root.transform, false);
        cal.transform.localPosition = new Vector3(outSign * halfW * 0.36f, radius * 0.28f, isFront ? -radius * 0.28f : radius * 0.28f);
        cal.transform.localScale = new Vector3(halfW * 0.18f, radius * 0.30f, radius * 0.22f);
        Object.DestroyImmediate(cal.GetComponent<Collider>());
        SetupWheelPart(cal, caliperCol, 0);

        return root;
    }

    static void SetupWheelPart(GameObject go, Color col, int finish)
    {
        var mr = go.GetComponent<MeshRenderer>();
        var mat = new Material(CarShader);
        mat.SetColor(BaseColorId, col);
        mat.SetFloat(FinishId, finish);
        mat.SetFloat(UseMaskId, 0f);
        mat.SetFloat(OutlineWidthId, 0f);
        if (go.name == "BrakeDisc")
        {
            mat.SetTexture(RoughMapId, ProceduralTextures.RustChromeRoughness());
            mat.SetFloat(UseRoughSplitId, 1f);
        }
        else if (go.name == "TireRing")
        {
            var tread = ProceduralTextures.TireTread();
            mat.mainTexture = tread;
            mat.SetTexture(MainTexId, tread);
            mat.SetTexture(BaseMapId, tread);
            mat.SetColor(BaseColorId, Color.white);
        }
        mat.SetFloat(RimPowerId, 2.8f);
        mat.SetFloat(RimIntId, 0.72f);
        mr.sharedMaterial = mat;
    }

    public static Material GetGlassMaterialPublic() => GlassMaterial;

    static readonly Dictionary<Mesh, (Mesh body, Mesh glass)> liveryMeshCache = new Dictionary<Mesh, (Mesh, Mesh)>();
    static Material glassMat;

    static Material GlassMaterial
    {
        get
        {
            if (glassMat != null) return glassMat;
            var s = Shader.Find("Universal Render Pipeline/Lit")
                 ?? Resources.Load<Material>("ShaderRefs/LitMat")?.shader
                 ?? Shader.Find("Standard");
            glassMat = new Material(s);
            glassMat.color = new Color(0.06f, 0.10f, 0.16f, 0.46f);
            if (glassMat.HasProperty("_BaseColor")) glassMat.SetColor("_BaseColor", new Color(0.06f, 0.10f, 0.16f, 0.46f));
            if (glassMat.HasProperty("_Smoothness")) glassMat.SetFloat("_Smoothness", 0.96f);
            if (glassMat.HasProperty("_Metallic")) glassMat.SetFloat("_Metallic", 0.2f);
            if (glassMat.HasProperty("_Surface"))
            {
                glassMat.SetFloat("_Surface", 1f);
                glassMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                glassMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                glassMat.SetFloat("_ZWrite", 0f);
                glassMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                glassMat.renderQueue = 3000;
            }
            return glassMat;
        }
    }

    static void ApplyLiveryRenderer(MeshRenderer r, CarStyle s, bool maskBody, Bounds bodyBounds)
    {
        var mf = r.GetComponent<MeshFilter>();
        if (!mf || !mf.sharedMesh || !r.sharedMaterial) return;
        var srcTex = r.sharedMaterial.mainTexture as Texture2D;

        if (maskBody && srcTex != null && srcTex.isReadable && mf.sharedMesh.isReadable)
        {
            var split = GetMaskedBodyMesh(mf.sharedMesh, srcTex);
            mf.sharedMesh = split.body;
            if (split.glass != null && split.glass.vertexCount > 0)
            {
                var glassGo = new GameObject("GlassMesh");
                glassGo.transform.SetParent(r.transform, false);
                glassGo.AddComponent<MeshFilter>().sharedMesh = split.glass;
                var gmr = glassGo.AddComponent<MeshRenderer>();
                gmr.sharedMaterial = GlassMaterial;
                gmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        var mat = new Material(CarShader);
        if (srcTex)
        {
            mat.mainTexture = srcTex;
            mat.SetTexture(MainTexId, srcTex);
            mat.SetTexture(BaseMapId, srcTex);
        }
        mat.SetColor(BaseColorId, s.bodyColor);
        mat.SetColor(PatternColorId, s.patternColor);
        mat.SetColor(AccentColorId, s.accentColor);
        mat.SetFloat(PatternId, s.pattern);
        mat.SetFloat(FinishId, s.paintFinish);
        mat.SetFloat(UseMaskId, maskBody ? 1f : 0f);
        mat.SetVector(BoundsMinId, bodyBounds.min);
        mat.SetVector(BoundsSizeId, bodyBounds.size);
        mat.SetFloat(OutlineWidthId, 0f);
        r.sharedMaterial = mat;
    }

    static (Mesh body, Mesh glass) GetMaskedBodyMesh(Mesh src, Texture2D tex)
    {
        if (liveryMeshCache.TryGetValue(src, out var cached) && cached.body != null) return cached;

        Color32 dom = DominantColor(src, tex, false);
        Color.RGBToHSV(dom, out float dh, out float ds, out _);
        bool domHue = ds > 0.22f;

        var oldV = src.vertices;
        var oldN = src.normals;
        var oldUv = src.uv;
        var tris = src.triangles;

        int triCount = tris.Length / 3;
        var bV = new List<Vector3>(tris.Length);
        var bN = new List<Vector3>(tris.Length);
        var bUv = new List<Vector2>(tris.Length);
        var bC = new List<Color32>(tris.Length);
        var bT = new List<int>(tris.Length);

        var gV = new List<Vector3>(256);
        var gN = new List<Vector3>(256);
        var gUv = new List<Vector2>(256);
        var gT = new List<int>(256);

        for (int t = 0; t < triCount; t++)
        {
            int i0 = tris[t * 3], i1 = tris[t * 3 + 1], i2 = tris[t * 3 + 2];
            Vector2 m = (i0 < oldUv.Length && i1 < oldUv.Length && i2 < oldUv.Length)
                ? (oldUv[i0] + oldUv[i1] + oldUv[i2]) / 3f : Vector2.zero;
            Color32 px = tex.GetPixelBilinear(m.x, m.y);

            Color.RGBToHSV(px, out float ph, out float ps, out float pv);
            bool isPaint;
            if (domHue)
            {
                float hd = Mathf.Abs(ph - dh); hd = Mathf.Min(hd, 1f - hd);
                isPaint = hd < 0.055f && ps > 0.22f;
            }
            else
            {
                isPaint = Mathf.Abs(px.r - dom.r) + Mathf.Abs(px.g - dom.g) + Mathf.Abs(px.b - dom.b) < 24;
            }

            if (!isPaint && px.r > 175 && px.g > 190 && px.b > 210 && ps < 0.35f)
            {
                int[] gIdx = { i0, i1, i2 };
                for (int k = 0; k < 3; k++)
                {
                    int sIdx = gIdx[k];
                    gT.Add(gV.Count);
                    gV.Add(oldV[sIdx]);
                    gN.Add(sIdx < oldN.Length ? oldN[sIdx] : Vector3.up);
                    gUv.Add(sIdx < oldUv.Length ? oldUv[sIdx] : Vector2.zero);
                }
                continue;
            }

            Color32 mask;
            if (isPaint) mask = new Color32(255, 0, 0, 0);
            else if (ps > 0.45f && pv > 0.55f && (ph < 0.16f || ph > 0.90f)) mask = new Color32(0, 0, 255, 0);
            else mask = new Color32(0, 0, 0, 255);

            int[] idx = { i0, i1, i2 };
            for (int k = 0; k < 3; k++)
            {
                int sIdx = idx[k];
                bT.Add(bV.Count);
                bV.Add(oldV[sIdx]);
                bN.Add(sIdx < oldN.Length ? oldN[sIdx] : Vector3.up);
                bUv.Add(sIdx < oldUv.Length ? oldUv[sIdx] : Vector2.zero);
                bC.Add(mask);
            }
        }

        var bodyMesh = new Mesh { name = src.name + "_Masked" };
        if (bV.Count > 65000) bodyMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        bodyMesh.SetVertices(bV);
        bodyMesh.SetNormals(bN);
        bodyMesh.SetUVs(0, bUv);
        bodyMesh.SetColors(bC);
        bodyMesh.SetTriangles(bT, 0);
        bodyMesh.RecalculateBounds();

        Mesh glassMesh = null;
        if (gV.Count > 0)
        {
            glassMesh = new Mesh { name = src.name + "_Glass" };
            glassMesh.SetVertices(gV);
            glassMesh.SetNormals(gN);
            glassMesh.SetUVs(0, gUv);
            glassMesh.SetTriangles(gT, 0);
            glassMesh.RecalculateBounds();
        }

        var res = (bodyMesh, glassMesh);
        liveryMeshCache[src] = res;
        return res;
    }

    public static Mesh GetOutlinedMesh(Mesh src) => src;

    static Color32 DominantColor(Mesh mesh, Texture2D tex, bool ignoreDark)
    {
        var satCounts = new Dictionary<int, (int n, Color32 c)>();
        var allCounts = new Dictionary<int, (int n, Color32 c)>();
        var uvs = mesh.uv;
        var tris = mesh.triangles;
        int step = Mathf.Max(1, tris.Length / 3 / 360) * 3;
        for (int t = 0; t + 2 < tris.Length; t += step)
        {
            Vector2 uv = (uvs[tris[t]] + uvs[tris[t + 1]] + uvs[tris[t + 2]]) / 3f;
            Color32 c = tex.GetPixelBilinear(uv.x, uv.y);
            if (ignoreDark && c.r < 75 && c.g < 75 && c.b < 75) continue;
            int key = ((c.r >> 4) << 8) | ((c.g >> 4) << 4) | (c.b >> 4);
            allCounts.TryGetValue(key, out var e);
            allCounts[key] = (e.n + 1, c);

            Color.RGBToHSV(c, out float ch, out float cs, out float cv);
            bool isGlassTint = c.r > 175 && c.g > 190 && c.b > 210 && cs < 0.35f;
            bool isLightBulb = cs > 0.45f && cv > 0.55f && (ch < 0.16f || ch > 0.90f);
            if (cs > 0.24f && cv > 0.24f && !isGlassTint && !isLightBulb)
            {
                satCounts.TryGetValue(key, out var se);
                satCounts[key] = (se.n + 1, c);
            }
        }
        var pool = satCounts.Count > 0 ? satCounts : allCounts;
        Color32 best = new Color32(180, 180, 180, 255);
        int bestN = -1;
        foreach (var e in pool.Values) if (e.n > bestN) { bestN = e.n; best = e.c; }
        return best;
    }

    public static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var r = FindDeep(t.GetChild(i), name);
            if (r) return r;
        }
        return null;
    }

    static Bounds ComputeBoundsInSpace(Transform spaceRoot, Transform target)
    {
        bool any = false;
        var b = new Bounds();
        foreach (var mf in target.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf || !mf.sharedMesh) continue;
            var verts = mf.sharedMesh.vertices;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = spaceRoot.InverseTransformPoint(mf.transform.TransformPoint(verts[i]));
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                else b.Encapsulate(p);
            }
        }
        return any ? b : new Bounds(new Vector3(0f, 0.45f, 0f), new Vector3(1.3f, 0.9f, 2.7f));
    }

    static Vector3 Local(Transform root, Transform t) => root.InverseTransformPoint(t.position);

    static float WorldHeight(Transform t)
    {
        var b = new Bounds(t.position, Vector3.zero);
        foreach (var r in t.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        return b.size.y;
    }

    static Vector3 WheelCenter(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return t.position;
        var b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b.center;
    }
}
