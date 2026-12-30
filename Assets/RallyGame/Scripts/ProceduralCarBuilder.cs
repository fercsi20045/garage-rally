using UnityEngine;

// Procedurális 3D járműépítő:
// - Teljes egyedi Bevásárlókocsi (drótkosár, piros fogantyú/ülés, forgó görgők, turbómotor!)
// - Teljes egyedi Formula Apex F1 versenyautó (első/hátsó szárny, Halo, oldaldobozok, lengőkarok)
// - Egyedi aero bodykit kiegészítők az új Rally, Drift és Verseny modellekhez
public static class ProceduralCarBuilder
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int PatternColorId = Shader.PropertyToID("_PatternColor");
    static readonly int AccentColorId = Shader.PropertyToID("_AccentColor");
    static readonly int PatternId = Shader.PropertyToID("_Pattern");
    static readonly int FinishId = Shader.PropertyToID("_Finish");
    static readonly int UseMaskId = Shader.PropertyToID("_UseVertexMask");
    static readonly int OutlineId = Shader.PropertyToID("_OutlineWidth");
    static readonly int MetallicId = Shader.PropertyToID("_Metallic");
    static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
    static readonly int RoughMapId = Shader.PropertyToID("_RoughnessMap");
    static readonly int UseRoughSplitId = Shader.PropertyToID("_UseRoughnessSplit");
    static readonly int RimPowerId = Shader.PropertyToID("_RimPower");
    static readonly int RimIntId = Shader.PropertyToID("_RimIntensity");

    public static GameObject BuildProceduralVehicle(string id, CarStyle s, out Bounds bodyBounds)
    {
        if (id == "shopping-cart")
            return BuildShoppingCart(s, out bodyBounds);
        if (id == "baby-walker")
            return BuildBabyWalker(s, out bodyBounds);
        if (id == "battle-bus")
            return BuildBattleBus(s, out bodyBounds);
        if (id == "batmobile")
            return BuildBatmobile(s, out bodyBounds);
        if (id == "lowrider")
            return BuildLowrider(s, out bodyBounds);
        if (id == "hearse")
            return BuildHearse(s, out bodyBounds);
        if (id == "hunter-car")
            return BuildHunterCar(s, out bodyBounds);
        if (id == "bathtub")
            return BuildBathtub(s, out bodyBounds);
        if (id == "police-car")
            return BuildPoliceCar(s, out bodyBounds);
        if (id == "ecto-1")
            return BuildEcto1(s, out bodyBounds);
        if (id == "rick-ship")
            return BuildRickShip(s, out bodyBounds);
        return BuildFormulaCar(s, out bodyBounds);
    }

    // 1. Batmobil — az 1966-os film/sorozat Batmobil (Lincoln Futura alapú):
    //    ívelt dupladudorú első sárvédők, piros denevér-orr beömlők, két íves szélvédő, középső targa-ív piros-fehér villogóval,
    //    hátsó ívelt denevérszárny-uszonyok piros csíkozással és 3 ferdén kiálló krómozott rakétacső!
    static GameObject BuildBatmobile(CarStyle s, out Bounds bodyBounds)
    {
        var model = new GameObject("Model");
        bodyBounds = new Bounds(new Vector3(0f, 0.58f, -0.04f), new Vector3(1.98f, 1.18f, 4.96f));

        bool defaultTone = (s.bodyColor.r > 0.72f && s.bodyColor.g < 0.25f)
            || (s.bodyColor.r < 0.20f && s.bodyColor.g < 0.20f && s.bodyColor.b < 0.22f);
        Color hull = defaultTone ? new Color(0.03f, 0.03f, 0.04f) : s.bodyColor;
        Color red = new Color(0.94f, 0.12f, 0.06f);
        Color chrome = new Color(0.92f, 0.94f, 0.97f);
        Color interior = new Color(0.06f, 0.06f, 0.07f);
        Color seatCol = new Color(0.09f, 0.09f, 0.11f);
        Color flame = new Color(1.0f, 0.44f, 0.08f);

        var body = new GameObject("body");
        body.transform.SetParent(model.transform, false);

        // Hosszú, kecses ívelt orr & gépháztető kerékjárati kivágásokkal (az eleje finoman lefelé kanyarodik!)
        var frontSecs = new[]
        {
            new ProceduralCarMesh.CarSection(0.42f, 0.92f, 0.96f, 0.80f, 0.18f, 0.62f, 0.70f, 0.72f),
            new ProceduralCarMesh.CarSection(1.12f, 0.92f, 0.97f, 0.78f, 0.18f, 0.60f, 0.69f, 0.71f),
            new ProceduralCarMesh.CarSection(1.64f, 0.88f, 0.92f, 0.72f, 0.19f, 0.56f, 0.65f, 0.67f),
            new ProceduralCarMesh.CarSection(2.08f, 0.78f, 0.84f, 0.64f, 0.20f, 0.50f, 0.59f, 0.60f),
            new ProceduralCarMesh.CarSection(2.38f, 0.66f, 0.72f, 0.48f, 0.24f, 0.40f, 0.47f, 0.46f),
        };
        MeshPart(ProceduralCarMesh.BuildCarShell("BatHullFront", frontSecs, 1.34f, -1.34f, 0.47f, 0.24f), "BatHullFront", body.transform, hull, 0, null, bodyBounds);

        // Középső középalagút + iker ívelt denevérszájú orrbeömlő osztással
        var hoodRidge = Part(PrimitiveType.Cube, "BatCenterRidge", body.transform, new Vector3(0f, 0.62f, 1.48f), new Vector3(0.14f, 0.06f, 1.72f), hull, 0);
        hoodRidge.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
        Strip(body.transform, new Vector3(0f, 0.67f, 0.68f), new Vector3(0f, 0.48f, 2.38f), 0.022f, red);
        Strip(body.transform, new Vector3(0f, 0.48f, 2.38f), new Vector3(0f, 0.22f, 2.36f), 0.026f, red);

        // Szobrászati első sárvédő-ív szemöldökök (nem szögletes deszka — áramvonalas dőlő gerinc + kúpív!)
        foreach (float sx in new[] { -1f, 1f })
        {
            var brow = MeshPart(ProceduralCarMesh.BuildBeveledAeroWing("BatBrowMesh", 0.30f, 1.78f, 0.13f, 0.18f, 0.58f), "BatFenderBrow", body.transform, hull, 0, null, bodyBounds, new Vector3(sx * 0.72f, 0.72f, 1.34f));
            brow.transform.localRotation = Quaternion.Euler(5f, sx * 4f, -sx * 78f);
            // Piros élcsík az első sárvédő gerincén és a kerékjáratok peremén
            Strip(body.transform, new Vector3(sx * 0.74f, 0.74f, 0.46f), new Vector3(sx * 0.66f, 0.77f, 1.42f), 0.022f, red);
            Strip(body.transform, new Vector3(sx * 0.66f, 0.77f, 1.42f), new Vector3(sx * 0.60f, 0.58f, 2.24f), 0.022f, red);
            Strip(body.transform, new Vector3(sx * 0.94f, 0.42f, 0.50f), new Vector3(sx * 0.78f, 0.40f, 2.22f), 0.022f, red);
            Strip(body.transform, new Vector3(sx * 0.94f, 0.42f, -0.56f), new Vector3(sx * 0.90f, 0.42f, -2.14f), 0.022f, red);

            // Iker denevérszájú orrbeömlő keretek + rácsok (jobb és bal oldal külön trapézban)
            var scoop = TexturedPart(PrimitiveType.Cube, "BatScoopGrille", body.transform, new Vector3(sx * 0.33f, 0.35f, 2.34f), new Vector3(0.48f, 0.19f, 0.04f), ProceduralTextures.GrilleMesh(), Color.white, 2);
            scoop.transform.localRotation = Quaternion.Euler(0f, sx * -12f, 0f);
            Strip(body.transform, new Vector3(0f, 0.46f, 2.39f), new Vector3(sx * 0.58f, 0.50f, 2.26f), 0.026f, red);
            Strip(body.transform, new Vector3(0f, 0.22f, 2.37f), new Vector3(sx * 0.58f, 0.24f, 2.24f), 0.026f, red);
            Strip(body.transform, new Vector3(sx * 0.58f, 0.24f, 2.24f), new Vector3(sx * 0.58f, 0.50f, 2.26f), 0.026f, red);
        }

        // Hátsó csomagtér + farok-kiterjesztés
        var rearSecs = new[]
        {
            new ProceduralCarMesh.CarSection(-2.36f, 0.72f, 0.80f, 0.58f, 0.22f, 0.58f, 0.68f, 0.68f),
            new ProceduralCarMesh.CarSection(-1.78f, 0.86f, 0.94f, 0.72f, 0.19f, 0.66f, 0.75f, 0.77f),
            new ProceduralCarMesh.CarSection(-1.02f, 0.92f, 0.97f, 0.78f, 0.18f, 0.68f, 0.76f, 0.78f),
            new ProceduralCarMesh.CarSection(-0.54f, 0.92f, 0.96f, 0.78f, 0.18f, 0.66f, 0.74f, 0.76f),
        };
        MeshPart(ProceduralCarMesh.BuildCarShell("BatHullRear", rearSecs, 1.34f, -1.34f, 0.47f, 0.24f), "BatHullRear", body.transform, hull, 0, null, bodyBounds);

        // Nyitott utastér: padló, ajtók, denevér embléma, műszerfal & ülések
        Part(PrimitiveType.Cube, "BatCockpitFloor", body.transform, new Vector3(0f, 0.24f, -0.05f), new Vector3(1.70f, 0.10f, 1.30f), interior, 2);
        foreach (float sx in new[] { -1f, 1f })
        {
            Part(PrimitiveType.Cube, "BatDoorBody", body.transform, new Vector3(sx * 0.90f, 0.46f, -0.05f), new Vector3(0.10f, 0.46f, 1.12f), hull, 0);
            Strip(body.transform, new Vector3(sx * 0.955f, 0.70f, -0.58f), new Vector3(sx * 0.955f, 0.70f, 0.50f), 0.022f, red);
            Strip(body.transform, new Vector3(sx * 0.955f, 0.25f, -0.58f), new Vector3(sx * 0.955f, 0.25f, 0.50f), 0.022f, red);
            AddBatEmblem(body.transform, new Vector3(sx * 0.957f, 0.47f, -0.05f), sx, red);

            TexturedPart(PrimitiveType.Cube, "BatSeatCushion", body.transform, new Vector3(sx * 0.30f, 0.34f, -0.08f), new Vector3(0.50f, 0.16f, 0.52f), ProceduralTextures.CarbonFiber(), seatCol, 2);
            Part(PrimitiveType.Cube, "BatSeatBack", body.transform, new Vector3(sx * 0.30f, 0.58f, -0.34f), new Vector3(0.50f, 0.46f, 0.12f), seatCol, 2).transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
        }
        Part(PrimitiveType.Cube, "BatDash", body.transform, new Vector3(0f, 0.60f, 0.44f), new Vector3(1.52f, 0.16f, 0.20f), interior, 2);
        Part(PrimitiveType.Cube, "BatDashRed", body.transform, new Vector3(0f, 0.69f, 0.44f), new Vector3(1.52f, 0.02f, 0.20f), red, 0);

        // Nyitott utastér üvegek és buborékkupola nélkül (Robin az anyósülésen!)
        // Középső targa roll-bar ív + ikonikus piros-fehér Bat-villogó felül
        Part(PrimitiveType.Cube, "BatTargaTop", body.transform, new Vector3(0f, 1.00f, -0.34f), new Vector3(1.38f, 0.08f, 0.16f), hull, 0);
        Strip(body.transform, new Vector3(-0.70f, 1.045f, -0.34f), new Vector3(0.70f, 1.045f, -0.34f), 0.022f, red);
        foreach (float sx in new[] { -0.72f, 0.72f })
        {
            Part(PrimitiveType.Cube, "BatTargaPillar", body.transform, new Vector3(sx, 0.84f, -0.38f), new Vector3(0.08f, 0.36f, 0.16f), hull, 0);
            Strip(body.transform, new Vector3(sx * 1.07f, 0.67f, -0.50f), new Vector3(sx * 1.07f, 0.67f, 0.66f), 0.026f, chrome);
            Strip(body.transform, new Vector3(sx * 1.02f, 0.68f, -1.50f), new Vector3(sx * 1.02f, 0.68f, -0.52f), 0.026f, chrome);
        }
        Part(PrimitiveType.Cylinder, "BatBeaconBase", body.transform, new Vector3(0f, 1.08f, -0.34f), new Vector3(0.18f, 0.055f, 0.18f), Color.white, 0);
        Part(PrimitiveType.Cylinder, "BatBeaconStripe1", body.transform, new Vector3(0f, 1.11f, -0.34f), new Vector3(0.185f, 0.015f, 0.185f), red, 0);
        Part(PrimitiveType.Cylinder, "BatBeaconStripe2", body.transform, new Vector3(0f, 1.14f, -0.34f), new Vector3(0.185f, 0.015f, 0.185f), Color.white, 0);
        Part(PrimitiveType.Sphere, "BatBeaconLamp", body.transform, new Vector3(0f, 1.18f, -0.34f), new Vector3(0.14f, 0.11f, 0.14f), new Color(1f, 0.12f, 0.06f), 0, true);

        // 3 db ferdén égnek meredő króm rakéta/kipufogó cső a hátsó kupola mögött
        for (int i = 0; i < 3; i++)
        {
            var tube = Part(PrimitiveType.Cylinder, "BatRocketTube_" + i, body.transform, new Vector3(0.12f + i * 0.16f, 0.96f, -1.10f), new Vector3(0.095f, 0.28f, 0.095f), chrome, 1);
            tube.transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);
        }

        // Hosszú ívelt hátsó denevérszárny-farokuszonyok piros szegéllyel
        foreach (float sx in new[] { -1f, 1f })
        {
            MeshPart(ProceduralCarMesh.BuildBeveledAeroWing("BatFinMesh", 0.78f, 1.48f, 0.055f, 0.44f, 0.30f), "BatTailFin", body.transform, hull, 0, null, bodyBounds, new Vector3(sx * 0.80f, 0.90f, -1.52f))
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Strip(body.transform, new Vector3(sx * 0.80f, 0.96f, -0.78f), new Vector3(sx * 0.80f, 1.24f, -2.50f), 0.024f, red);
            Strip(body.transform, new Vector3(sx * 0.80f, 0.76f, -2.36f), new Vector3(sx * 0.80f, 1.24f, -2.50f), 0.020f, red);
        }

        MeshPart(ProceduralCarMesh.BuildBeveledAeroWing("BatSplitter", 1.54f, 0.28f, 0.045f, 0.12f, 0.80f), "BatSplitter", body.transform, new Color(0.04f, 0.04f, 0.05f), 2, null, bodyBounds, new Vector3(0f, 0.17f, 2.26f));
        AddHeadlightCluster(body.transform, "BatHead", 2.08f, 0.50f, 0.62f, true, false);
        AddHeadlightCluster(body.transform, "BatTail", -2.35f, 0.56f, 0.58f, false, false);

        // Hátsó króm lökhárító + központi sugárhajtómű fúvóka
        Part(PrimitiveType.Cube, "BatBumperR", body.transform, new Vector3(0f, 0.28f, -2.36f), new Vector3(1.24f, 0.07f, 0.07f), chrome, 1);
        var exhaust = Part(PrimitiveType.Cylinder, "JetAfterburner", body.transform, new Vector3(0f, 0.44f, -2.36f), new Vector3(0.40f, 0.13f, 0.40f), new Color(0.32f, 0.34f, 0.38f), 1);
        exhaust.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var exhaustFlame = Part(PrimitiveType.Cylinder, "JetCore", body.transform, new Vector3(0f, 0.44f, -2.50f), new Vector3(0.26f, 0.03f, 0.26f), flame, 0, true);
        exhaustFlame.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        var hlAnchor = new GameObject("HeadlightAnchor").transform;
        hlAnchor.SetParent(model.transform, false);
        hlAnchor.localPosition = new Vector3(0f, 0.50f, 2.34f);

        CreateWheelNode(model.transform, "wheel-front-left", new Vector3(-0.88f, 0.39f, 1.34f), 0.78f, chrome);
        CreateWheelNode(model.transform, "wheel-front-right", new Vector3(0.88f, 0.39f, 1.34f), 0.78f, chrome);
        CreateWheelNode(model.transform, "wheel-back-left", new Vector3(-0.96f, 0.45f, -1.34f), 0.90f, chrome);
        CreateWheelNode(model.transform, "wheel-back-right", new Vector3(0.96f, 0.45f, -1.34f), 0.90f, chrome);

        return model;
    }

    // Piros denevér-embléma az ajtókon (kis kockákból) — sx: oldal iránya
    static void AddBatEmblem(Transform parent, Vector3 center, float sx, Color col)
    {
        var g = new GameObject("BatEmblem").transform;
        g.SetParent(parent, false);
        g.localPosition = center;
        Part(PrimitiveType.Cube, "BatLogoBody", g, new Vector3(0f, 0f, 0f), new Vector3(0.012f, 0.085f, 0.05f), col, 0);
        Part(PrimitiveType.Cube, "BatLogoEarA", g, new Vector3(0f, 0.065f, -0.016f), new Vector3(0.012f, 0.04f, 0.014f), col, 0);
        Part(PrimitiveType.Cube, "BatLogoEarB", g, new Vector3(0f, 0.065f, 0.016f), new Vector3(0.012f, 0.04f, 0.014f), col, 0);
        foreach (float wz in new[] { -1f, 1f })
        {
            Part(PrimitiveType.Cube, "BatLogoWing", g, new Vector3(0f, 0.012f, wz * 0.115f), new Vector3(0.012f, 0.05f, 0.20f), col, 0).transform.localRotation = Quaternion.Euler(wz * 22f, 0f, 0f);
            Part(PrimitiveType.Cube, "BatLogoWingTip", g, new Vector3(0f, 0.028f, wz * 0.225f), new Vector3(0.012f, 0.05f, 0.075f), col, 0).transform.localRotation = Quaternion.Euler(wz * 44f, 0f, 0f);
            for (int k = 0; k < 3; k++)
                Part(PrimitiveType.Cube, "BatLogoScallop", g, new Vector3(0f, -0.034f, wz * (0.05f + k * 0.06f)), new Vector3(0.012f, 0.036f, 0.044f), col, 0);
        }
    }

    // Vékony színes csík (cube) két pont között: élcsíkok, keretek
    static GameObject Strip(Transform parent, Vector3 a, Vector3 b, float thick, Color col)
    {
        var go = Part(PrimitiveType.Cube, "Strip", parent, (a + b) * 0.5f, new Vector3(thick, thick, Mathf.Max(0.01f, (b - a).magnitude)), col, 0);
        Vector3 dir = b - a;
        if (dir.sqrMagnitude > 1e-6f) go.transform.localRotation = Quaternion.LookRotation(dir.normalized);
        return go;
    }

    // Zuhanykád — fürdőkád kerekeken, tusoló a feje felett (a sofőr az egész verseny alatt zuhanyozik!)
    static GameObject BuildBathtub(CarStyle s, out Bounds bodyBounds)
    {
        var model = new GameObject("Model");
        bodyBounds = new Bounds(new Vector3(0f, 0.62f, 0f), new Vector3(1.84f, 1.10f, 3.64f));

        bool defaultTone = s.bodyColor.r > 0.72f && s.bodyColor.g < 0.25f;
        Color enamel = defaultTone ? new Color(0.95f, 0.96f, 0.98f) : s.bodyColor;
        Color chrome = new Color(0.92f, 0.94f, 0.97f);
        Color waterCol = new Color(0.46f, 0.80f, 0.96f);
        Color foam = new Color(0.98f, 0.99f, 1.0f);
        Color duck = new Color(1.0f, 0.82f, 0.10f);

        var body = new GameObject("body");
        body.transform.SetParent(model.transform, false);

        var secs = new[]
        {
            new ProceduralCarMesh.CarSection(-1.80f, 0.50f, 0.62f, 0.52f, 0.28f, 0.64f, 0.88f, 0.92f),
            new ProceduralCarMesh.CarSection(-1.40f, 0.70f, 0.84f, 0.74f, 0.22f, 0.64f, 0.90f, 0.94f),
            new ProceduralCarMesh.CarSection(-0.40f, 0.74f, 0.88f, 0.78f, 0.22f, 0.66f, 0.92f, 0.94f),
            new ProceduralCarMesh.CarSection( 0.60f, 0.74f, 0.88f, 0.78f, 0.22f, 0.66f, 0.92f, 0.94f),
            new ProceduralCarMesh.CarSection( 1.40f, 0.70f, 0.84f, 0.74f, 0.22f, 0.64f, 0.90f, 0.94f),
            new ProceduralCarMesh.CarSection( 1.80f, 0.50f, 0.62f, 0.52f, 0.28f, 0.64f, 0.88f, 0.92f),
        };
        MeshPart(ProceduralCarMesh.BuildCarShell("TubHull", secs, 1.34f, -1.34f, 0.44f, 0.22f), "TubHull", body.transform, enamel, 0, null, bodyBounds);

        // Kád-perem (kerek sarkokkal)
        Part(PrimitiveType.Cube, "TubRimL", body.transform, new Vector3(-0.72f, 0.965f, 0f), new Vector3(0.13f, 0.10f, 3.30f), enamel, 0);
        Part(PrimitiveType.Cube, "TubRimR", body.transform, new Vector3(0.72f, 0.965f, 0f), new Vector3(0.13f, 0.10f, 3.30f), enamel, 0);
        Part(PrimitiveType.Cube, "TubRimF", body.transform, new Vector3(0f, 0.965f, 1.66f), new Vector3(1.32f, 0.10f, 0.13f), enamel, 0);
        Part(PrimitiveType.Cube, "TubRimB", body.transform, new Vector3(0f, 0.965f, -1.66f), new Vector3(1.32f, 0.10f, 0.13f), enamel, 0);
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Part(PrimitiveType.Sphere, "TubRimCorner", body.transform, new Vector3(sx * 0.72f, 0.965f, sz * 1.66f), new Vector3(0.15f, 0.11f, 0.15f), enamel, 0);

        // Víz + habfelhők
        var water = Part(PrimitiveType.Cube, "TubWater", body.transform, new Vector3(0f, 0.945f, 0f), new Vector3(1.32f, 0.04f, 3.06f), waterCol, 0);
        var wmat = water.GetComponent<MeshRenderer>().sharedMaterial;
        if (wmat.HasProperty(SmoothnessId)) wmat.SetFloat(SmoothnessId, 0.96f);
        var rnd = new System.Random(77);
        for (int i = 0; i < 22; i++)
        {
            float fx = (float)(rnd.NextDouble() * 1.10 - 0.55);
            float fz = (float)(rnd.NextDouble() * 2.80 - 1.40);
            if (Mathf.Abs(fx + 0.0f) < 0.20f && Mathf.Abs(fz + 0.02f) < 0.34f) continue; // a sofőr körül hagyjunk helyet
            float fr = 0.07f + (float)rnd.NextDouble() * 0.10f;
            Part(PrimitiveType.Sphere, "TubFoam", body.transform, new Vector3(fx, 0.965f + fr * 0.3f, fz), new Vector3(fr * 2f, fr * 1.4f, fr * 2f), foam, 2);
        }

        // Csaptelep elöl
        Part(PrimitiveType.Cylinder, "TapBase", body.transform, new Vector3(0f, 1.08f, 1.50f), new Vector3(0.08f, 0.12f, 0.08f), chrome, 1);
        Part(PrimitiveType.Cylinder, "TapSpout", body.transform, new Vector3(0f, 1.22f, 1.40f), new Vector3(0.05f, 0.11f, 0.05f), chrome, 1).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(PrimitiveType.Sphere, "TapKnobHot", body.transform, new Vector3(-0.20f, 1.06f, 1.50f), new Vector3(0.09f, 0.09f, 0.09f), new Color(0.92f, 0.18f, 0.14f), 1);
        Part(PrimitiveType.Sphere, "TapKnobCold", body.transform, new Vector3(0.20f, 1.06f, 1.50f), new Vector3(0.09f, 0.09f, 0.09f), new Color(0.16f, 0.42f, 0.95f), 1);

        // Zuhanyrúd + kar + zuhanyfej (vízsugárral a sofőr feje fölött)
        Part(PrimitiveType.Cylinder, "ShowerPole", body.transform, new Vector3(0f, 1.46f, -1.60f), new Vector3(0.06f, 0.52f, 0.06f), chrome, 1);
        Part(PrimitiveType.Cylinder, "ShowerArm", body.transform, new Vector3(0f, 1.96f, -0.86f), new Vector3(0.05f, 0.78f, 0.05f), chrome, 1).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(PrimitiveType.Cylinder, "ShowerNeck", body.transform, new Vector3(0f, 1.91f, -0.10f), new Vector3(0.06f, 0.06f, 0.06f), chrome, 1);
        Part(PrimitiveType.Cylinder, "ShowerHead", body.transform, new Vector3(0f, 1.86f, -0.10f), new Vector3(0.34f, 0.025f, 0.34f), chrome, 1);
        // Folyamatos vízsugár szálak + részecske-permet a zuhanyrózsából a sofőrre (egész verseny alatt tusol!)
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * Mathf.PI * 2f;
            float rx = Mathf.Cos(a) * 0.09f;
            float rz = -0.10f + Mathf.Sin(a) * 0.09f;
            Part(PrimitiveType.Sphere, "ShowerNozzle", body.transform, new Vector3(rx, 1.842f, rz), new Vector3(0.025f, 0.012f, 0.025f), new Color(0.30f, 0.32f, 0.36f), 1);
            var jet = Part(PrimitiveType.Cylinder, "ShowerStreamThread", body.transform, new Vector3(rx * 1.1f, 1.40f, rz + (rz + 0.10f) * 0.10f), new Vector3(0.012f, 0.42f, 0.012f), new Color(0.68f, 0.88f, 1.0f), 0);
            jet.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 4f, 0f, -Mathf.Cos(a) * 4f);
            var jmat = new Material(CarModels.GetGlassMaterialPublic());
            jmat.color = new Color(0.72f, 0.90f, 1.0f, 0.58f);
            if (jmat.HasProperty(BaseColorId)) jmat.SetColor(BaseColorId, new Color(0.72f, 0.90f, 1.0f, 0.58f));
            jet.GetComponent<MeshRenderer>().sharedMaterial = jmat;
        }
        BuildShowerWater(body.transform, new Vector3(0f, 1.78f, -0.10f));

        // Gumikacsa a perem sarkán
        Part(PrimitiveType.Sphere, "DuckBody", body.transform, new Vector3(0.46f, 1.075f, 1.22f), new Vector3(0.20f, 0.15f, 0.22f), duck, 2);
        Part(PrimitiveType.Sphere, "DuckHead", body.transform, new Vector3(0.46f, 1.19f, 1.31f), new Vector3(0.12f, 0.12f, 0.12f), duck, 2);
        Part(PrimitiveType.Cube, "DuckBeak", body.transform, new Vector3(0.46f, 1.18f, 1.385f), new Vector3(0.07f, 0.025f, 0.06f), new Color(1.0f, 0.45f, 0.08f), 2);

        AddHeadlightCluster(body.transform, "TubHead", 1.78f, 0.50f, 0.46f, true, false);
        AddHeadlightCluster(body.transform, "TubTail", -1.80f, 0.54f, 0.46f, false, false);

        var hlAnchor = new GameObject("HeadlightAnchor").transform;
        hlAnchor.SetParent(model.transform, false);
        hlAnchor.localPosition = new Vector3(0f, 0.50f, 1.80f);

        CreateWheelNode(model.transform, "wheel-front-left", new Vector3(-0.88f, 0.38f, 1.34f), 0.76f, chrome);
        CreateWheelNode(model.transform, "wheel-front-right", new Vector3(0.88f, 0.38f, 1.34f), 0.76f, chrome);
        CreateWheelNode(model.transform, "wheel-back-left", new Vector3(-0.88f, 0.38f, -1.34f), 0.76f, chrome);
        CreateWheelNode(model.transform, "wheel-back-right", new Vector3(0.88f, 0.38f, -1.34f), 0.76f, chrome);

        return model;
    }

    // Folyamatos zuhanyvíz-sugár (a kocsival együtt mozog: Local szimulációs tér)
    static void BuildShowerWater(Transform parent, Vector3 pos)
    {
        var go = new GameObject("ShowerWater");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.prewarm = false;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = 0.21f;
        main.startSpeed = 3.8f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.032f, 0.062f);
        main.startColor = new Color(0.76f, 0.91f, 1f, 0.88f);
        main.gravityModifier = 0.35f;
        main.maxParticles = 600;
        var em = ps.emission; em.rateOverTime = 360f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 14f; sh.radius = 0.11f;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var sd = Shader.Find("Sprites/Default")
              ?? Resources.Load<Material>("ShaderRefs/SpritesDefaultMat")?.shader
              ?? Shader.Find("Universal Render Pipeline/Unlit")
              ?? Resources.Load<Material>("ShaderRefs/UnlitMat")?.shader;
        if (sd != null) rend.sharedMaterial = new Material(sd) { color = new Color(0.78f, 0.90f, 1f, 0.85f) };
        ps.Play();
    }

    // Hulla (laposan fekvő, arccal felfelé: +Z a fej) — a koporsóból esik ki 50% élet alatt
    static Transform BuildCorpse(Transform coffin)
    {
        var c = new GameObject("CargoCorpse").transform;
        c.SetParent(coffin, false);
        c.localPosition = new Vector3(0f, 0.20f, 0f);
        Color suit = new Color(0.07f, 0.07f, 0.09f);
        Color skin = new Color(0.72f, 0.78f, 0.70f);
        Color shirt = new Color(0.90f, 0.90f, 0.88f);
        Color hair = new Color(0.62f, 0.62f, 0.64f);
        Part(PrimitiveType.Cube, "CorpseTorso", c, new Vector3(0f, 0f, 0.02f), new Vector3(0.38f, 0.17f, 0.52f), suit, 2);
        Part(PrimitiveType.Cube, "CorpseShirt", c, new Vector3(0f, 0.088f, 0.14f), new Vector3(0.10f, 0.006f, 0.26f), shirt, 2);
        Part(PrimitiveType.Cube, "CorpseTie", c, new Vector3(0f, 0.092f, 0.12f), new Vector3(0.04f, 0.006f, 0.20f), new Color(0.55f, 0.06f, 0.08f), 2);
        Part(PrimitiveType.Sphere, "CorpseHead", c, new Vector3(0f, 0.03f, 0.42f), new Vector3(0.22f, 0.22f, 0.25f), skin, 2);
        Part(PrimitiveType.Sphere, "CorpseHair", c, new Vector3(0f, 0.02f, 0.35f), new Vector3(0.235f, 0.20f, 0.20f), hair, 2);
        foreach (float sx in new[] { -1f, 1f })
        {
            Part(PrimitiveType.Sphere, "CorpseEyeSocket", c, new Vector3(sx * 0.05f, 0.125f, 0.46f), new Vector3(0.045f, 0.02f, 0.04f), new Color(0.05f, 0.05f, 0.06f), 2);
            Part(PrimitiveType.Capsule, "CorpseLeg", c, new Vector3(sx * 0.09f, 0f, -0.52f), new Vector3(0.14f, 0.30f, 0.14f), suit, 2).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(PrimitiveType.Cube, "CorpseShoe", c, new Vector3(sx * 0.09f, -0.012f, -0.88f), new Vector3(0.12f, 0.08f, 0.20f), new Color(0.03f, 0.03f, 0.03f), 0);
            Part(PrimitiveType.Capsule, "CorpseArm", c, new Vector3(sx * 0.215f, 0.01f, 0.00f), new Vector3(0.10f, 0.26f, 0.10f), suit, 2).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(PrimitiveType.Sphere, "CorpseHand", c, new Vector3(sx * 0.215f, 0.01f, -0.30f), new Vector3(0.09f, 0.08f, 0.10f), skin, 2);
        }
        c.gameObject.SetActive(false);
        return c;
    }

    // 2. Stricis Lowrider — arany metál cabrio, krómlökhárítók, tigrismintás plüss ülések & dobókocka!
    static GameObject BuildLowrider(CarStyle s, out Bounds bodyBounds)
    {
        var model = new GameObject("Model");
        bodyBounds = new Bounds(new Vector3(0f, 0.58f, 0f), new Vector3(1.86f, 1.06f, 4.12f));

        Color metallicGold = new Color(0.96f, 0.74f, 0.16f);
        bool keepDefaultGold = (s.bodyColor.r > 0.72f && s.bodyColor.g < 0.25f)
            || (Mathf.Abs(s.bodyColor.r - 0.96f) < 0.08f && Mathf.Abs(s.bodyColor.g - 0.74f) < 0.12f);
        Color bodyGold = keepDefaultGold ? metallicGold : s.bodyColor;
        Color trimGold = new Color(1.00f, 0.84f, 0.24f);
        Color chrome = new Color(0.92f, 0.94f, 0.96f);
        Color cabinVelvet = new Color(0.14f, 0.10f, 0.07f);
        Texture2D tigerTex = ProceduralTextures.TigerPrint();
        Texture2D chicanoTex = ProceduralTextures.ChicanoEngraving();

        var body = new GameObject("body");
        body.transform.SetParent(model.transform, false);

        // Nyújtott, lágy ívű csikánó gravírozott cabrio gépháztető & hátfal + nyitható ajtók!
        var secsFront = new[]
        {
            new ProceduralCarMesh.CarSection(0.42f, 0.86f, 0.90f, 0.76f, 0.18f, 0.58f, 0.68f, 0.70f),
            new ProceduralCarMesh.CarSection(1.12f, 0.88f, 0.92f, 0.72f, 0.18f, 0.58f, 0.67f, 0.70f),
            new ProceduralCarMesh.CarSection(1.98f, 0.82f, 0.86f, 0.64f, 0.19f, 0.52f, 0.61f, 0.64f),
        };
        TexturedMeshPart(ProceduralCarMesh.BuildCarShell("LowFrontHull", secsFront, 1.34f, -1.34f, 0.43f, 0.24f), "LowFrontHull", body.transform, chicanoTex, Color.white, 1);

        var secsRear = new[]
        {
            new ProceduralCarMesh.CarSection(-2.02f, 0.82f, 0.86f, 0.66f, 0.19f, 0.52f, 0.64f, 0.64f),
            new ProceduralCarMesh.CarSection(-1.25f, 0.88f, 0.92f, 0.72f, 0.18f, 0.58f, 0.67f, 0.68f),
            new ProceduralCarMesh.CarSection(-0.56f, 0.86f, 0.90f, 0.74f, 0.18f, 0.58f, 0.68f, 0.69f),
        };
        TexturedMeshPart(ProceduralCarMesh.BuildCarShell("LowRearHull", secsRear, 1.34f, -1.34f, 0.43f, 0.24f), "LowRearHull", body.transform, chicanoTex, Color.white, 1);

        // Nyitott utastér alváz & NYITHATÓ bal/jobb gravírozott ajtók (30% HP-nként kiszálló bikinis utasok!)
        Part(PrimitiveType.Cube, "CabFloorPan", body.transform, new Vector3(0f, 0.24f, -0.06f), new Vector3(1.62f, 0.12f, 1.12f), cabinVelvet, 2);
        foreach (float sx in new[] { -1f, 1f })
        {
            var doorPivot = new GameObject(sx < 0 ? "LowDoorPivotL" : "LowDoorPivotR").transform;
            doorPivot.SetParent(body.transform, false);
            doorPivot.localPosition = new Vector3(sx * 0.81f, 0.44f, 0.46f);
            TexturedPart(PrimitiveType.Cube, "DoorSideLiner", doorPivot, new Vector3(0f, 0f, -0.52f), new Vector3(0.14f, 0.36f, 1.06f), chicanoTex, Color.white, 1);
            TexturedPart(PrimitiveType.Cube, "DoorTigerTrim", doorPivot, new Vector3(-sx * 0.08f, 0.02f, -0.52f), new Vector3(0.03f, 0.22f, 0.94f), tigerTex, Color.white, 2);
            Part(PrimitiveType.Cube, "DoorHandle", doorPivot, new Vector3(sx * 0.085f, 0.10f, -0.82f), new Vector3(0.035f, 0.04f, 0.18f), chrome, 1);

            Part(PrimitiveType.Cube, "ChromeSideSpear", body.transform, new Vector3(sx * 0.89f, 0.48f, -0.02f), new Vector3(0.03f, 0.055f, 3.74f), chrome, 1);
            TexturedPart(PrimitiveType.Cube, "TailFinGold", body.transform, new Vector3(sx * 0.77f, 0.71f, -1.56f), new Vector3(0.09f, 0.18f, 0.88f), chicanoTex, Color.white, 1);
            var tip = Part(PrimitiveType.Cylinder, "ChromePipe", body.transform, new Vector3(sx * 0.54f, 0.20f, -2.06f), new Vector3(0.09f, 0.18f, 0.09f), chrome, 1);
            tip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // 3 stilizált bikinis utas (elöl jobb + hátul bal + hátul jobb) — nincs ütköződobozuk!
        var lowPass = model.AddComponent<LowriderPassengers>();
        lowPass.passengers[0] = BuildBeachPassenger(body.transform, new Vector3( 0.34f, 0.50f,  0.02f), new Color(0.98f, 0.26f, 0.62f), new Color(0.18f, 0.10f, 0.06f), 0).transform;
        lowPass.passengers[1] = BuildBeachPassenger(body.transform, new Vector3(-0.34f, 0.52f, -0.46f), new Color(0.12f, 0.84f, 0.88f), new Color(0.92f, 0.76f, 0.30f), 1).transform;
        lowPass.passengers[2] = BuildBeachPassenger(body.transform, new Vector3( 0.34f, 0.52f, -0.46f), new Color(1.00f, 0.46f, 0.22f), new Color(0.14f, 0.08f, 0.06f), 2).transform;

        // TIGRISMINTÁS PLÜSS ÜLÉSEK (első sport-üléspad + hátsó pamlag + fejtámlák + kormány + tigris dobókocka!)
        foreach (float sx in new[] { -0.34f, 0.34f })
        {
            TexturedPart(PrimitiveType.Cube, "Seat_FrontCushion", body.transform, new Vector3(sx, 0.40f, 0.05f), new Vector3(0.56f, 0.16f, 0.54f), tigerTex, Color.white, 2);
            TexturedPart(PrimitiveType.Cube, "Seat_FrontBackrest", body.transform, new Vector3(sx, 0.64f, -0.17f), new Vector3(0.54f, 0.44f, 0.14f), tigerTex, Color.white, 2).transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            TexturedPart(PrimitiveType.Cube, "Seat_FrontHeadrest", body.transform, new Vector3(sx, 0.90f, -0.22f), new Vector3(0.28f, 0.16f, 0.10f), tigerTex, Color.white, 2);
        }
        TexturedPart(PrimitiveType.Cube, "Seat_RearCushion", body.transform, new Vector3(0f, 0.42f, -0.46f), new Vector3(1.30f, 0.16f, 0.38f), tigerTex, Color.white, 2);
        TexturedPart(PrimitiveType.Cube, "Seat_RearBackrest", body.transform, new Vector3(0f, 0.66f, -0.60f), new Vector3(1.28f, 0.40f, 0.14f), tigerTex, Color.white, 2).transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);

        // Arany láncos kormány + króm műszerfal + lógó tigrismintás dobókocka + döntött üvegszélvédő!
        Part(PrimitiveType.Cube, "LowDash", body.transform, new Vector3(0f, 0.62f, 0.52f), new Vector3(1.42f, 0.20f, 0.22f), cabinVelvet, 2);
        var wheelGold = Part(PrimitiveType.Cylinder, "GoldChainWheel", body.transform, new Vector3(-0.34f, 0.72f, 0.34f), new Vector3(0.32f, 0.025f, 0.32f), trimGold, 1);
        wheelGold.transform.localRotation = Quaternion.Euler(58f, 0f, 0f);
        var glassPane = Part(PrimitiveType.Cube, "LowWindshieldGlass", body.transform, new Vector3(0f, 0.86f, 0.58f), new Vector3(1.38f, 0.44f, 0.03f), chrome, 0);
        glassPane.transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);
        glassPane.GetComponent<MeshRenderer>().sharedMaterial = CarModels.GetGlassMaterialPublic();
        Part(PrimitiveType.Cube, "WindshieldFrameT", body.transform, new Vector3(0f, 1.04f, 0.48f), new Vector3(1.44f, 0.05f, 0.06f), chrome, 1);
        Part(PrimitiveType.Cube, "WindshieldL", body.transform, new Vector3(-0.70f, 0.86f, 0.58f), new Vector3(0.05f, 0.44f, 0.05f), chrome, 1).transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);
        Part(PrimitiveType.Cube, "WindshieldR", body.transform, new Vector3(0.70f, 0.86f, 0.58f), new Vector3(0.05f, 0.44f, 0.05f), chrome, 1).transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);
        TexturedPart(PrimitiveType.Cube, "FuzzyDie_Tiger", body.transform, new Vector3(0f, 0.94f, 0.49f), new Vector3(0.09f, 0.09f, 0.09f), tigerTex, Color.white, 2).transform.localRotation = Quaternion.Euler(20f, 35f, 15f);

        // Króm lökhárítók, hűtőrács és dupla klasszikus kör-lámpák
        Part(PrimitiveType.Cube, "ChromeBumperF", body.transform, new Vector3(0f, 0.25f, 2.02f), new Vector3(1.74f, 0.16f, 0.14f), chrome, 1);
        Part(PrimitiveType.Cube, "ChromeBumperR", body.transform, new Vector3(0f, 0.25f, -2.04f), new Vector3(1.74f, 0.16f, 0.14f), chrome, 1);
        TexturedPart(PrimitiveType.Cube, "LowGrille", body.transform, new Vector3(0f, 0.44f, 1.98f), new Vector3(1.06f, 0.20f, 0.05f), ProceduralTextures.GrilleMesh(), chrome, 1);
        AddHeadlightCluster(body.transform, "LowHead", 1.97f, 0.46f, 0.66f, true, true);
        AddHeadlightCluster(body.transform, "LowTail", -2.02f, 0.48f, 0.64f, false, false);

        var hlAnchor = new GameObject("HeadlightAnchor").transform;
        hlAnchor.SetParent(model.transform, false);
        hlAnchor.localPosition = new Vector3(0f, 0.46f, 2.02f);

        CreateWheelNode(model.transform, "wheel-front-left", new Vector3(-0.88f, 0.37f, 1.34f), 0.74f, trimGold);
        CreateWheelNode(model.transform, "wheel-front-right", new Vector3(0.88f, 0.37f, 1.34f), 0.74f, trimGold);
        CreateWheelNode(model.transform, "wheel-back-left", new Vector3(-0.88f, 0.37f, -1.34f), 0.74f, trimGold);
        CreateWheelNode(model.transform, "wheel-back-right", new Vector3(0.88f, 0.37f, -1.34f), 0.74f, trimGold);

        return model;
    }

    // 3. Halottaskocsi — ívelt fényes fekete kombi, króm oszlopok, üvegablakok & mahagóni koporsó!
    static GameObject BuildHearse(CarStyle s, out Bounds bodyBounds)
    {
        var model = new GameObject("Model");
        bodyBounds = new Bounds(new Vector3(0f, 0.76f, 0f), new Vector3(1.82f, 1.44f, 4.18f));

        Color blackLacquer = (s.bodyColor.r > 0.72f && s.bodyColor.g < 0.25f)
            ? new Color(0.06f, 0.06f, 0.08f) : Color.Lerp(s.bodyColor, Color.black, 0.72f);
        Color chrome = new Color(0.90f, 0.92f, 0.95f);
        Color woodCoffin = new Color(0.38f, 0.16f, 0.07f);
        Color brassGold = new Color(0.96f, 0.78f, 0.20f);
        Color velvetRed = new Color(0.54f, 0.08f, 0.10f);

        var body = new GameObject("body");
        body.transform.SetParent(model.transform, false);

        // Alsó szobrászati karosszéria kerékjárati kivágásokkal (így a 0.76m kerekek tisztán látszanak!)
        var secs = new[]
        {
            new ProceduralCarMesh.CarSection(-2.04f, 0.80f, 0.86f, 0.74f, 0.19f, 0.64f, 0.70f, 0.71f),
            new ProceduralCarMesh.CarSection(-1.25f, 0.86f, 0.90f, 0.78f, 0.18f, 0.68f, 0.72f, 0.73f),
            new ProceduralCarMesh.CarSection( 0.45f, 0.86f, 0.90f, 0.78f, 0.18f, 0.68f, 0.72f, 0.73f),
            new ProceduralCarMesh.CarSection( 1.25f, 0.84f, 0.88f, 0.74f, 0.18f, 0.66f, 0.70f, 0.72f),
            new ProceduralCarMesh.CarSection( 2.02f, 0.76f, 0.82f, 0.62f, 0.19f, 0.56f, 0.62f, 0.64f),
        };
        MeshPart(ProceduralCarMesh.BuildCarShell("HearseLowerHull", secs, 1.35f, -1.35f, 0.44f, 0.24f), "HearseLowerHull", body.transform, blackLacquer, 0, null, bodyBounds);

        // Emelt, ívelt kombi tető (1.46m!) & vékony acél tetőoszlopok + tiszta szélvédő & oldalüvegek
        var roofSecs = new[]
        {
            new ProceduralCarMesh.CarSection(-1.98f, 0.74f, 0.76f, 0.64f, 1.34f, 1.38f, 1.43f, 1.46f),
            new ProceduralCarMesh.CarSection(-0.60f, 0.76f, 0.78f, 0.68f, 1.36f, 1.40f, 1.45f, 1.48f),
            new ProceduralCarMesh.CarSection( 0.44f, 0.74f, 0.76f, 0.64f, 1.35f, 1.39f, 1.44f, 1.46f),
        };
        MeshPart(ProceduralCarMesh.BuildCarShell("HearseRoofHull", roofSecs, 99f, -99f, 0f, 0f), "HearseRoofHull", body.transform, blackLacquer, 0, null, bodyBounds);

        // Szélvédő és nagy kombi vitrin-üvegek a koporsóhoz
        var wfGlass = Part(PrimitiveType.Cube, "HearseWindshield", body.transform, new Vector3(0f, 1.04f, 0.64f), new Vector3(1.36f, 0.68f, 0.03f), chrome, 0);
        wfGlass.transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);
        wfGlass.GetComponent<MeshRenderer>().sharedMaterial = CarModels.GetGlassMaterialPublic();
        foreach (float sx in new[] { -0.74f, 0.74f })
        {
            var sg = Part(PrimitiveType.Cube, "CoachGlass", body.transform, new Vector3(sx, 1.02f, -0.74f), new Vector3(0.03f, 0.56f, 2.18f), chrome, 0);
            sg.GetComponent<MeshRenderer>().sharedMaterial = CarModels.GetGlassMaterialPublic();
            Part(PrimitiveType.Cube, "RoofRail", body.transform, new Vector3(sx * 0.84f, 1.50f, -0.78f), new Vector3(0.04f, 0.05f, 2.15f), chrome, 1);
            Part(PrimitiveType.Cube, "APillar", body.transform, new Vector3(sx, 1.04f, 0.64f), new Vector3(0.07f, 0.68f, 0.08f), blackLacquer, 0).transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);
            Part(PrimitiveType.Cube, "BPillar", body.transform, new Vector3(sx, 1.03f, -0.15f), new Vector3(0.07f, 0.64f, 0.10f), blackLacquer, 0);
            Part(PrimitiveType.Cube, "CPillar", body.transform, new Vector3(sx, 1.04f, -1.90f), new Vector3(0.09f, 0.66f, 0.15f), blackLacquer, 0);
            var landau = Part(PrimitiveType.Cube, "LandauBar", body.transform, new Vector3(sx * 1.04f, 1.03f, -1.78f), new Vector3(0.035f, 0.42f, 0.05f), chrome, 1);
            landau.transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
        }

        // Belső bársony ágy + MAHAGÓNI KOPORSÓ réz kereszttel és 6 fogantyúval
        Part(PrimitiveType.Cube, "BayCarpet", body.transform, new Vector3(0f, 0.72f, -0.82f), new Vector3(1.24f, 0.05f, 1.92f), velvetRed, 2);
        // A koporsó külön csoport: 50% élet alatt leesik, kinyílik és a hulla kiesik (CarCargo) — csak látvány, nincs ütközője
        var coffin = new GameObject("CargoCoffin").transform;
        coffin.SetParent(body.transform, false);
        coffin.localPosition = new Vector3(0f, 0.90f, -0.82f);
        Part(PrimitiveType.Cube, "CoffinLower", coffin, Vector3.zero, new Vector3(0.74f, 0.30f, 1.66f), woodCoffin, 0);
        Part(PrimitiveType.Cube, "CoffinLiner", coffin, new Vector3(0f, 0.152f, 0f), new Vector3(0.60f, 0.012f, 1.52f), new Color(0.86f, 0.80f, 0.70f), 2);
        var lidPivot = new GameObject("CoffinLidPivot").transform;
        lidPivot.SetParent(coffin, false);
        lidPivot.localPosition = new Vector3(-0.32f, 0.18f, 0f);
        Part(PrimitiveType.Cube, "CoffinLid", lidPivot, new Vector3(0.32f, 0f, 0f), new Vector3(0.64f, 0.10f, 1.56f), woodCoffin, 0);
        Part(PrimitiveType.Cube, "CoffinCrossV", lidPivot, new Vector3(0.32f, 0.06f, 0f), new Vector3(0.07f, 0.03f, 0.54f), brassGold, 1);
        Part(PrimitiveType.Cube, "CoffinCrossH", lidPivot, new Vector3(0.32f, 0.06f, 0.18f), new Vector3(0.30f, 0.03f, 0.07f), brassGold, 1);
        foreach (float sx in new[] { -0.39f, 0.39f })
            foreach (float cz in new[] { 0.52f, 0f, -0.52f })
                Part(PrimitiveType.Cube, "CoffinHandle", coffin, new Vector3(sx, 0.01f, cz), new Vector3(0.05f, 0.045f, 0.18f), brassGold, 1);

        var corpse = BuildCorpse(coffin);
        var hearseCargo = model.AddComponent<CarCargo>();
        hearseCargo.kind = CarCargo.Kind.Coffin;
        hearseCargo.cargo = coffin;
        hearseCargo.lidPivot = lidPivot;
        hearseCargo.corpse = corpse;

        Part(PrimitiveType.Cube, "HearseBumperF", body.transform, new Vector3(0f, 0.26f, 2.04f), new Vector3(1.72f, 0.16f, 0.14f), chrome, 1);
        Part(PrimitiveType.Cube, "HearseBumperR", body.transform, new Vector3(0f, 0.26f, -2.06f), new Vector3(1.72f, 0.16f, 0.14f), chrome, 1);
        TexturedPart(PrimitiveType.Cube, "HearseGrille", body.transform, new Vector3(0f, 0.48f, 2.01f), new Vector3(0.84f, 0.28f, 0.05f), ProceduralTextures.GrilleMesh(), chrome, 1);
        AddHeadlightCluster(body.transform, "HearseHead", 2.01f, 0.48f, 0.62f, true, true);
        AddHeadlightCluster(body.transform, "HearseTail", -2.03f, 0.52f, 0.64f, false, false);

        var hlAnchor = new GameObject("HeadlightAnchor").transform;
        hlAnchor.SetParent(model.transform, false);
        hlAnchor.localPosition = new Vector3(0f, 0.50f, 2.04f);

        CreateWheelNode(model.transform, "wheel-front-left", new Vector3(-0.87f, 0.38f, 1.35f), 0.76f, chrome);
        CreateWheelNode(model.transform, "wheel-front-right", new Vector3(0.87f, 0.38f, 1.35f), 0.76f, chrome);
        CreateWheelNode(model.transform, "wheel-back-left", new Vector3(-0.87f, 0.38f, -1.35f), 0.76f, chrome);
        CreateWheelNode(model.transform, "wheel-back-right", new Vector3(0.87f, 0.38f, -1.35f), 0.76f, chrome);

        return model;
    }

    // 4. Vadász Terepjáró — erdész 4x4 terepjáró, cső-gallytörő, tetőreflektor & motorháztetején ÉLETHŰ SZOBRÁSZATI ŐZBAK!
    static GameObject BuildHunterCar(CarStyle s, out Bounds bodyBounds)
    {
        var model = new GameObject("Model");
        bodyBounds = new Bounds(new Vector3(0f, 0.88f, 0f), new Vector3(1.90f, 1.66f, 4.12f));

        Color oliveHunt = (s.bodyColor.r > 0.72f && s.bodyColor.g < 0.25f)
            ? new Color(0.22f, 0.32f, 0.16f) : s.bodyColor;
        Color steel = new Color(0.18f, 0.20f, 0.22f);
        Color chrome = new Color(0.80f, 0.83f, 0.86f);

        var body = new GameObject("body");
        body.transform.SetParent(model.transform, false);

        // Robusztus terepjáró alsó karosszéria nagy kerékjárati ívekkel (0.86m off-road kerekekhez!)
        var lowerSecs = new[]
        {
            new ProceduralCarMesh.CarSection(-1.98f, 0.84f, 0.90f, 0.80f, 0.32f, 0.86f, 0.94f, 0.95f),
            new ProceduralCarMesh.CarSection(-0.68f, 0.88f, 0.94f, 0.84f, 0.30f, 0.90f, 0.96f, 0.97f),
            new ProceduralCarMesh.CarSection( 0.54f, 0.88f, 0.94f, 0.84f, 0.30f, 0.90f, 1.00f, 1.03f),
            new ProceduralCarMesh.CarSection( 1.92f, 0.82f, 0.88f, 0.72f, 0.34f, 0.84f, 0.96f, 1.00f),
        };
        MeshPart(ProceduralCarMesh.BuildCarShell("HunterLower", lowerSecs, 1.34f, -1.34f, 0.50f, 0.26f), "HunterLower", body.transform, oliveHunt, 2, null, bodyBounds);

        // Emelt terepjáró tető + masszív A/B/C oszlopok + tiszta szélvédő & oldalablakok
        var cabRoof = new[]
        {
            new ProceduralCarMesh.CarSection(-0.88f, 0.76f, 0.80f, 0.70f, 1.54f, 1.58f, 1.64f, 1.66f),
            new ProceduralCarMesh.CarSection( 0.42f, 0.76f, 0.80f, 0.68f, 1.54f, 1.58f, 1.64f, 1.66f),
        };
        MeshPart(ProceduralCarMesh.BuildCarShell("HunterCabRoof", cabRoof, 99f, -99f, 0f, 0f), "HunterCabRoof", body.transform, oliveHunt, 2, null, bodyBounds);

        var hw = Part(PrimitiveType.Cube, "HunterWindshield", body.transform, new Vector3(0f, 1.25f, 0.56f), new Vector3(1.44f, 0.62f, 0.03f), chrome, 0);
        hw.transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
        hw.GetComponent<MeshRenderer>().sharedMaterial = CarModels.GetGlassMaterialPublic();
        foreach (float sx in new[] { -0.76f, 0.76f })
        {
            Part(PrimitiveType.Cube, "CabPostF", body.transform, new Vector3(sx, 1.25f, 0.56f), new Vector3(0.08f, 0.64f, 0.09f), oliveHunt, 2).transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            Part(PrimitiveType.Cube, "CabPostB", body.transform, new Vector3(sx, 1.26f, -0.76f), new Vector3(0.11f, 0.62f, 0.14f), oliveHunt, 2);
            var sideWin = Part(PrimitiveType.Cube, "CabSideGlass", body.transform, new Vector3(sx * 0.99f, 1.25f, -0.10f), new Vector3(0.03f, 0.52f, 1.15f), chrome, 0);
            sideWin.GetComponent<MeshRenderer>().sharedMaterial = CarModels.GetGlassMaterialPublic();
            Part(PrimitiveType.Cube, "BedWall", body.transform, new Vector3(sx * 1.04f, 1.04f, -1.38f), new Vector3(0.10f, 0.24f, 1.12f), oliveHunt, 2);
            MeshPart(ProceduralCarMesh.BuildWheelArchFlare("HuntArchF", sx < 0, 0.45f, 0.08f, 0.035f), "HuntArchF", body.transform, steel, 2, null, bodyBounds, new Vector3(sx * 1.07f, 0.43f, 1.34f));
            MeshPart(ProceduralCarMesh.BuildWheelArchFlare("HuntArchR", sx < 0, 0.45f, 0.08f, 0.035f), "HuntArchR", body.transform, steel, 2, null, bodyBounds, new Vector3(sx * 1.07f, 0.43f, -1.34f));
        }

        // Ívelt cső gallytörő gallyrács + rácsos hűtőmaszk + kiegészítő reflektorok
        var bullPts = new[]
        {
            new Vector3(-0.74f, 0.48f, 1.98f), new Vector3(-0.68f, 0.92f, 2.02f),
            new Vector3(0f, 0.96f, 2.04f), new Vector3(0.68f, 0.92f, 2.02f), new Vector3(0.74f, 0.48f, 1.98f)
        };
        MeshPart(ProceduralCarMesh.BuildTubeChain("BullBarTube", bullPts, new[] { 0.04f, 0.04f, 0.04f, 0.04f, 0.04f }, new[] { 0.04f, 0.04f, 0.04f, 0.04f, 0.04f }, 10), "BullBarTube", body.transform, steel, 1, null, bodyBounds);
        Part(PrimitiveType.Cube, "HunterBumperF", body.transform, new Vector3(0f, 0.44f, 1.98f), new Vector3(1.74f, 0.22f, 0.16f), steel, 1);
        TexturedPart(PrimitiveType.Cube, "HunterGrille", body.transform, new Vector3(0f, 0.72f, 1.93f), new Vector3(0.92f, 0.30f, 0.05f), ProceduralTextures.GrilleMesh(), Color.white, 2);
        AddHeadlightCluster(body.transform, "HunterHead", 1.94f, 0.74f, 0.64f, true, true);
        AddHeadlightCluster(body.transform, "HunterTail", -1.98f, 0.72f, 0.68f, false, false);

        // Tető reflektorhíd 4 fényes szúrófénnyel + plató láda
        Part(PrimitiveType.Cube, "LightBarFrame", body.transform, new Vector3(0f, 1.70f, 0.34f), new Vector3(1.32f, 0.07f, 0.12f), steel, 1);
        for (int lx = -3; lx <= 3; lx += 2)
            Part(PrimitiveType.Cylinder, "RoofSpot", body.transform, new Vector3(lx * 0.18f, 1.74f, 0.40f), new Vector3(0.15f, 0.05f, 0.15f), new Color(1f, 0.90f, 0.32f), 0, true).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(PrimitiveType.Cube, "AmmoCrate", body.transform, new Vector3(-0.30f, 1.04f, -1.42f), new Vector3(0.68f, 0.24f, 0.56f), new Color(0.26f, 0.22f, 0.14f), 2);

        // --- ÉLETHŰ SZOBRÁSZATI ŐZBAK A MOTORHÁZTETŐN ---
        var deerGroup = BuildLifelikeRoeDeer(body.transform, new Vector3(0f, 1.01f, 1.24f));
        var deerCargo = model.AddComponent<CarCargo>();
        deerCargo.kind = CarCargo.Kind.Deer;
        deerCargo.cargo = deerGroup;

        var hlAnchor = new GameObject("HeadlightAnchor").transform;
        hlAnchor.SetParent(model.transform, false);
        hlAnchor.localPosition = new Vector3(0f, 0.74f, 1.98f);

        CreateWheelNode(model.transform, "wheel-front-left", new Vector3(-0.90f, 0.43f, 1.34f), 0.86f, steel);
        CreateWheelNode(model.transform, "wheel-front-right", new Vector3(0.90f, 0.43f, 1.34f), 0.86f, steel);
        CreateWheelNode(model.transform, "wheel-back-left", new Vector3(-0.90f, 0.43f, -1.34f), 0.86f, steel);
        CreateWheelNode(model.transform, "wheel-back-right", new Vector3(0.90f, 0.43f, -1.34f), 0.86f, steel);

        return model;
    }

    // Valósághű európai őzbak (Capreolus capreolus) procedurális szobrászati modellezése
    static Transform BuildLifelikeRoeDeer(Transform parent, Vector3 mountPos)
    {
        var deer = new GameObject("BoundRoeDeerOnHood").transform;
        deer.SetParent(parent, false);
        deer.localPosition = mountPos;
        deer.localRotation = Quaternion.Euler(0f, 22f, 0f);

        Texture2D coatTex = ProceduralTextures.RoeDeerCoat();
        Color whitePatch = new Color(0.95f, 0.93f, 0.87f);
        Color creamInner = new Color(0.86f, 0.74f, 0.58f);
        Color darkHoof = new Color(0.08f, 0.08f, 0.09f);
        Color antlerBase = new Color(0.42f, 0.31f, 0.21f);
        Color antlerTip = new Color(0.88f, 0.82f, 0.68f);
        Color ropeTan = new Color(0.74f, 0.61f, 0.39f);

        Vector3[] torsoPts =
        {
            new Vector3(-0.56f, 0.14f, -0.02f),
            new Vector3(-0.44f, 0.19f, -0.02f),
            new Vector3(-0.22f, 0.18f, -0.01f),
            new Vector3( 0.02f, 0.18f,  0.00f),
            new Vector3( 0.24f, 0.20f,  0.01f),
            new Vector3( 0.42f, 0.18f,  0.02f),
            new Vector3( 0.52f, 0.15f,  0.02f),
        };
        float[] torsoRx = { 0.09f, 0.17f, 0.18f, 0.17f, 0.19f, 0.15f, 0.09f };
        float[] torsoRy = { 0.10f, 0.19f, 0.18f, 0.17f, 0.21f, 0.16f, 0.10f };
        TexturedMeshPart(ProceduralCarMesh.BuildTubeChain("DeerTorsoMesh", torsoPts, torsoRx, torsoRy, 14), "DeerTorsoMesh", deer, coatTex, Color.white, 2);

        Vector3[] bellyPts = { new Vector3(-0.34f, 0.04f, -0.01f), new Vector3(0.02f, 0.03f, 0f), new Vector3(0.36f, 0.05f, 0.01f) };
        MeshPart(ProceduralCarMesh.BuildTubeChain("DeerBelly", bellyPts, new[] { 0.10f, 0.12f, 0.10f }, new[] { 0.04f, 0.05f, 0.04f }, 10), "DeerBelly", deer, creamInner, 2, null, new Bounds());

        var tukor = Part(PrimitiveType.Sphere, "DeerWhiteRumpPatch", deer, new Vector3(-0.52f, 0.17f, -0.02f), new Vector3(0.16f, 0.22f, 0.21f), whitePatch, 2);
        tukor.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);

        Vector3[] neckPts =
        {
            new Vector3(0.42f, 0.17f, 0.02f),
            new Vector3(0.54f, 0.27f, 0.04f),
            new Vector3(0.64f, 0.39f, 0.06f),
            new Vector3(0.71f, 0.48f, 0.07f),
        };
        TexturedMeshPart(ProceduralCarMesh.BuildTubeChain("DeerNeckMesh", neckPts, new[] { 0.12f, 0.10f, 0.085f, 0.078f }, new[] { 0.14f, 0.11f, 0.095f, 0.085f }, 12), "DeerNeckMesh", deer, coatTex, Color.white, 2);

        var headRoot = new GameObject("DeerHeadGroup").transform;
        headRoot.SetParent(deer, false);
        headRoot.localPosition = new Vector3(0.70f, 0.48f, 0.07f);
        headRoot.localRotation = Quaternion.Euler(0f, -16f, -8f);

        Vector3[] headPts =
        {
            new Vector3(-0.04f, 0.01f, 0f),
            new Vector3( 0.06f, 0.03f, 0f),
            new Vector3( 0.16f, 0.01f, 0f),
            new Vector3( 0.26f, -0.02f, 0f),
            new Vector3( 0.32f, -0.03f, 0f),
        };
        TexturedMeshPart(ProceduralCarMesh.BuildTubeChain("DeerSkullMesh", headPts, new[] { 0.075f, 0.088f, 0.066f, 0.042f, 0.028f }, new[] { 0.082f, 0.092f, 0.072f, 0.044f, 0.030f }, 12), "DeerSkullMesh", headRoot, coatTex, Color.white, 2);
        Part(PrimitiveType.Sphere, "DeerWetNose", headRoot, new Vector3(0.325f, -0.025f, 0f), new Vector3(0.052f, 0.044f, 0.048f), darkHoof, 0);
        Part(PrimitiveType.Sphere, "DeerChinPatch", headRoot, new Vector3(0.25f, -0.052f, 0f), new Vector3(0.11f, 0.03f, 0.055f), creamInner, 2);

        foreach (float sz in new[] { -1f, 1f })
        {
            // Oh Deer stílusú nagy, kifejező fehér szemek + apró fekete pupilla!
            Part(PrimitiveType.Sphere, "DeerEyeWhite", headRoot, new Vector3(0.125f, 0.042f, sz * 0.072f), new Vector3(0.068f, 0.066f, 0.046f), Color.white, 0);
            Part(PrimitiveType.Sphere, "DeerEye", headRoot, new Vector3(0.145f, 0.042f, sz * 0.090f), new Vector3(0.032f, 0.032f, 0.022f), darkHoof, 0);
            Vector3[] earPts = { new Vector3(-0.02f, 0.07f, sz * 0.05f), new Vector3(-0.06f, 0.16f, sz * 0.11f), new Vector3(-0.09f, 0.25f, sz * 0.14f) };
            TexturedMeshPart(ProceduralCarMesh.BuildTubeChain("DeerEarOuter", earPts, new[] { 0.025f, 0.044f, 0.012f }, new[] { 0.016f, 0.022f, 0.008f }, 8), "DeerEarOuter", headRoot, coatTex, Color.white, 2);
            Vector3[] earIn = { new Vector3(-0.01f, 0.07f, sz * 0.052f), new Vector3(-0.045f, 0.16f, sz * 0.105f), new Vector3(-0.075f, 0.23f, sz * 0.13f) };
            MeshPart(ProceduralCarMesh.BuildTubeChain("DeerEarInner", earIn, new[] { 0.016f, 0.028f, 0.008f }, new[] { 0.010f, 0.014f, 0.005f }, 8), "DeerEarInner", headRoot, creamInner, 2, null, new Bounds());

            Part(PrimitiveType.Cylinder, "AntlerBurr", headRoot, new Vector3(0.02f, 0.095f, sz * 0.042f), new Vector3(0.046f, 0.016f, 0.046f), antlerBase, 2);
            Vector3[] beamPts =
            {
                new Vector3(0.02f, 0.10f, sz * 0.042f),
                new Vector3(0.00f, 0.21f, sz * 0.075f),
                new Vector3(-0.05f, 0.32f, sz * 0.098f),
                new Vector3(-0.09f, 0.40f, sz * 0.090f),
            };
            MeshPart(ProceduralCarMesh.BuildTubeChain("AntlerBeam", beamPts, new[] { 0.020f, 0.016f, 0.013f, 0.005f }, new[] { 0.020f, 0.016f, 0.013f, 0.005f }, 8), "AntlerBeam", headRoot, antlerBase, 1, null, new Bounds());
            Vector3[] browPts = { new Vector3(-0.01f, 0.21f, sz * 0.075f), new Vector3(0.07f, 0.26f, sz * 0.092f), new Vector3(0.11f, 0.30f, sz * 0.088f) };
            MeshPart(ProceduralCarMesh.BuildTubeChain("AntlerBrowTine", browPts, new[] { 0.012f, 0.009f, 0.004f }, new[] { 0.012f, 0.009f, 0.004f }, 7), "AntlerBrowTine", headRoot, antlerTip, 1, null, new Bounds());
            Vector3[] backPts = { new Vector3(-0.04f, 0.28f, sz * 0.092f), new Vector3(-0.11f, 0.32f, sz * 0.112f), new Vector3(-0.15f, 0.36f, sz * 0.110f) };
            MeshPart(ProceduralCarMesh.BuildTubeChain("AntlerRearTine", backPts, new[] { 0.012f, 0.009f, 0.004f }, new[] { 0.012f, 0.009f, 0.004f }, 7), "AntlerRearTine", headRoot, antlerTip, 1, null, new Bounds());
        }

        foreach (float sz in new[] { -1f, 1f })
        {
            Vector3[] flPts = { new Vector3(0.32f, 0.14f, sz * 0.14f), new Vector3(0.46f, 0.04f, sz * 0.22f), new Vector3(0.26f, 0.02f, sz * 0.25f) };
            TexturedMeshPart(ProceduralCarMesh.BuildTubeChain("DeerFrontLeg", flPts, new[] { 0.045f, 0.026f, 0.020f }, new[] { 0.045f, 0.026f, 0.020f }, 8), "DeerFrontLeg", deer, coatTex, Color.white, 2);
            Part(PrimitiveType.Cube, "DeerHoofF", deer, new Vector3(0.24f, 0.02f, sz * 0.25f), new Vector3(0.055f, 0.036f, 0.042f), darkHoof, 0);

            Vector3[] rlPts = { new Vector3(-0.34f, 0.15f, sz * 0.15f), new Vector3(-0.48f, 0.05f, sz * 0.24f), new Vector3(-0.18f, 0.02f, sz * 0.28f) };
            TexturedMeshPart(ProceduralCarMesh.BuildTubeChain("DeerRearLeg", rlPts, new[] { 0.056f, 0.030f, 0.022f }, new[] { 0.064f, 0.030f, 0.022f }, 8), "DeerRearLeg", deer, coatTex, Color.white, 2);
            Part(PrimitiveType.Cube, "DeerHoofR", deer, new Vector3(-0.16f, 0.02f, sz * 0.28f), new Vector3(0.058f, 0.038f, 0.044f), darkHoof, 0);
        }

        Vector3[] ropeA =
        {
            new Vector3(-0.22f, 0.00f, -0.26f), new Vector3(-0.20f, 0.08f, -0.21f),
            new Vector3(-0.18f, 0.28f, -0.15f), new Vector3(-0.14f, 0.38f,  0.00f),
            new Vector3(-0.10f, 0.28f,  0.15f), new Vector3(-0.08f, 0.08f,  0.21f),
            new Vector3(-0.06f, 0.00f,  0.26f),
        };
        Vector3[] ropeB =
        {
            new Vector3(0.08f, 0.00f, -0.26f), new Vector3(0.11f, 0.08f, -0.20f),
            new Vector3(0.14f, 0.29f, -0.14f), new Vector3(0.17f, 0.39f,  0.00f),
            new Vector3(0.20f, 0.28f,  0.15f), new Vector3(0.22f, 0.08f,  0.21f),
            new Vector3(0.24f, 0.00f,  0.26f),
        };
        float[] ropeR = { 0.020f, 0.020f, 0.020f, 0.020f, 0.020f, 0.020f, 0.020f };
        MeshPart(ProceduralCarMesh.BuildTubeChain("DeerRopeA", ropeA, ropeR, ropeR, 8), "DeerRopeA", deer, ropeTan, 2, null, new Bounds());
        MeshPart(ProceduralCarMesh.BuildTubeChain("DeerRopeB", ropeB, ropeR, ropeR, 8), "DeerRopeB", deer, ropeTan, 2, null, new Bounds());
        return deer;
    }

    static GameObject BuildBattleBus(CarStyle s, out Bounds bodyBounds)
    {
        var model = new GameObject("Model");
        bodyBounds = new Bounds(new Vector3(0f, 1.45f, 0f), new Vector3(1.86f, 2.55f, 4.18f));

        Color busBlue = (s.bodyColor.r > 0.72f && s.bodyColor.g < 0.25f) ? new Color(0.11f, 0.38f, 0.82f) : s.bodyColor;
        Color balloonMain = new Color(0.09f, 0.28f, 0.64f);
        Color balloonStripe = s.accentColor;
        Color busYellow = new Color(0.96f, 0.76f, 0.14f);
        Color steel = new Color(0.68f, 0.72f, 0.76f);
        Color carbon = new Color(0.13f, 0.14f, 0.16f);
        int fin = s.paintFinish;

        var body = new GameObject("body");
        body.transform.SetParent(model.transform, false);

        var lowerSecs = new[]
        {
            new ProceduralCarMesh.CarSection(-2.02f, 0.82f, 0.86f, 0.82f, 0.36f, 1.04f, 1.12f, 1.12f),
            new ProceduralCarMesh.CarSection( 0.88f, 0.84f, 0.88f, 0.84f, 0.34f, 1.04f, 1.14f, 1.14f),
            new ProceduralCarMesh.CarSection( 1.24f, 0.82f, 0.86f, 0.76f, 0.34f, 0.98f, 1.08f, 1.10f),
            new ProceduralCarMesh.CarSection( 1.98f, 0.76f, 0.80f, 0.66f, 0.38f, 0.86f, 0.96f, 0.98f),
        };
        MeshPart(ProceduralCarMesh.BuildCarShell("BusLowerHull", lowerSecs, 1.34f, -1.34f, 0.52f, 0.26f), "BusLowerHull", body.transform, busBlue, fin, null, bodyBounds);

        var roofSecs = new[]
        {
            new ProceduralCarMesh.CarSection(-1.98f, 0.80f, 0.82f, 0.66f, 1.78f, 1.88f, 2.02f, 2.06f),
            new ProceduralCarMesh.CarSection( 0.92f, 0.80f, 0.82f, 0.66f, 1.78f, 1.88f, 2.02f, 2.06f),
        };
        MeshPart(ProceduralCarMesh.BuildCarShell("BusRoofHull", roofSecs, 99f, -99f, 0f, 0f), "BusRoofHull", body.transform, busBlue, fin, null, bodyBounds);

        var busWind = Part(PrimitiveType.Cube, "Windshield", body.transform, new Vector3(0f, 1.48f, 1.04f), new Vector3(1.48f, 0.72f, 0.04f), steel, 0);
        busWind.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
        busWind.GetComponent<MeshRenderer>().sharedMaterial = CarModels.GetGlassMaterialPublic();
        foreach (float sx in new[] { -1f, 1f })
        {
            Part(PrimitiveType.Cube, "SideStripe", body.transform, new Vector3(sx * 0.88f, 1.02f, -0.52f), new Vector3(0.03f, 0.14f, 2.94f), busYellow, 0);
            var sideGlass = Part(PrimitiveType.Cube, "SideBusGlass", body.transform, new Vector3(sx * 0.81f, 1.46f, -0.45f), new Vector3(0.03f, 0.58f, 2.75f), steel, 0);
            sideGlass.GetComponent<MeshRenderer>().sharedMaterial = CarModels.GetGlassMaterialPublic();
            MeshPart(ProceduralCarMesh.BuildWheelArchFlare("BusArchF", sx < 0, 0.46f, 0.08f, 0.035f), "BusArchF", body.transform, carbon, 2, null, bodyBounds, new Vector3(sx * 0.81f, 0.45f, 1.34f));
            MeshPart(ProceduralCarMesh.BuildWheelArchFlare("BusArchR", sx < 0, 0.46f, 0.08f, 0.035f), "BusArchR", body.transform, carbon, 2, null, bodyBounds, new Vector3(sx * 0.81f, 0.45f, -1.34f));
        }
        for (int p = 0; p < 5; p++)
        {
            float pz = Mathf.Lerp(-1.88f, 0.96f, p / 4f);
            Part(PrimitiveType.Cube, "WinPillarL_" + p, body.transform, new Vector3(-0.82f, 1.46f, pz), new Vector3(0.08f, 0.66f, 0.11f), busBlue, fin);
            Part(PrimitiveType.Cube, "WinPillarR_" + p, body.transform, new Vector3(0.82f, 1.46f, pz), new Vector3(0.08f, 0.66f, 0.11f), busBlue, fin);
        }
        // Hátsó nyitható ajtó (sötét belső nyílással mögötte — 10% HP-nként kinyílik, kiugrik az ember, becsukódik!)
        Part(PrimitiveType.Cube, "RearFrameL", body.transform, new Vector3(-0.68f, 1.24f, -1.97f), new Vector3(0.28f, 1.12f, 0.10f), busBlue, fin);
        Part(PrimitiveType.Cube, "RearFrameR", body.transform, new Vector3( 0.68f, 1.24f, -1.97f), new Vector3(0.28f, 1.12f, 0.10f), busBlue, fin);
        Part(PrimitiveType.Cube, "RearDoorwayDark", body.transform, new Vector3(0f, 1.22f, -1.90f), new Vector3(1.04f, 1.06f, 0.06f), new Color(0.03f, 0.04f, 0.06f), 2);
        var rearDoorPivot = new GameObject("BusRearDoorPivot").transform;
        rearDoorPivot.SetParent(body.transform, false);
        rearDoorPivot.localPosition = new Vector3(-0.52f, 1.24f, -2.00f);
        Part(PrimitiveType.Cube, "RearDoorPanel", rearDoorPivot, new Vector3(0.52f, 0f, 0f), new Vector3(1.04f, 1.08f, 0.09f), busBlue, fin);
        Part(PrimitiveType.Cube, "RearDoorStripe", rearDoorPivot, new Vector3(0.52f, -0.22f, -0.048f), new Vector3(1.02f, 0.14f, 0.02f), busYellow, 0);
        var rdGlass = Part(PrimitiveType.Cube, "RearDoorGlass", rearDoorPivot, new Vector3(0.52f, 0.22f, -0.05f), new Vector3(0.76f, 0.44f, 0.02f), steel, 0);
        rdGlass.GetComponent<MeshRenderer>().sharedMaterial = CarModels.GetGlassMaterialPublic();
        Part(PrimitiveType.Cube, "RearDoorHandle", rearDoorPivot, new Vector3(0.92f, -0.04f, -0.06f), new Vector3(0.06f, 0.16f, 0.04f), steel, 1);

        Part(PrimitiveType.Cube, "FrontBumper", body.transform, new Vector3(0f, 0.44f, 2.02f), new Vector3(1.64f, 0.22f, 0.18f), steel, 1);
        Part(PrimitiveType.Cube, "RearBumper", body.transform, new Vector3(0f, 0.44f, -2.04f), new Vector3(1.64f, 0.22f, 0.18f), steel, 1);
        var bPushPts = new[] { new Vector3(-0.50f, 0.50f, 2.08f), new Vector3(-0.46f, 0.92f, 2.12f), new Vector3(0.46f, 0.92f, 2.12f), new Vector3(0.50f, 0.50f, 2.08f) };
        MeshPart(ProceduralCarMesh.BuildTubeChain("BusPushBar", bPushPts, new[] { 0.038f, 0.038f, 0.038f, 0.038f }, new[] { 0.038f, 0.038f, 0.038f, 0.038f }, 8), "BusPushBar", body.transform, steel, 1, null, bodyBounds);
        TexturedPart(PrimitiveType.Cube, "FrontGrille", body.transform, new Vector3(0f, 0.72f, 1.98f), new Vector3(0.92f, 0.38f, 0.05f), ProceduralTextures.GrilleMesh(), steel, 1);
        AddHeadlightCluster(body.transform, "BusHead", 1.98f, 0.70f, 0.62f, true, true);
        AddHeadlightCluster(body.transform, "BusTail", -2.02f, 0.76f, 0.62f, false, false);

        Part(PrimitiveType.Cylinder, "StopSign", body.transform, new Vector3(-0.88f, 1.24f, 0.85f), new Vector3(0.28f, 0.03f, 0.28f), new Color(0.86f, 0.12f, 0.10f), 0).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        foreach (float sx in new[] { -0.44f, 0.44f })
        {
            var jet = Part(PrimitiveType.Cylinder, "TurboJet", body.transform, new Vector3(sx, 0.92f, -2.08f), new Vector3(0.32f, 0.24f, 0.32f), steel, 1);
            jet.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var glow = Part(PrimitiveType.Cylinder, "JetGlow", body.transform, new Vector3(sx, 0.92f, -2.28f), new Vector3(0.22f, 0.04f, 0.22f), new Color(0.22f, 0.78f, 1.0f), 0, true);
            glow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        Part(PrimitiveType.Cube, "RoofRack", body.transform, new Vector3(0f, 2.12f, -0.45f), new Vector3(1.26f, 0.07f, 2.25f), steel, 1);
        foreach (float bx in new[] { -0.44f, 0.44f })
            foreach (float bz in new[] { -1.20f, 0.30f })
                Part(PrimitiveType.Cube, "BalloonStrut", body.transform, new Vector3(bx, 2.54f, bz), new Vector3(0.055f, 0.84f, 0.055f), steel, 1);
        Part(PrimitiveType.Cube, "Burner", body.transform, new Vector3(0f, 2.38f, -0.45f), new Vector3(0.34f, 0.22f, 0.34f), carbon, 2);
        Part(PrimitiveType.Sphere, "BurnerFlame", body.transform, new Vector3(0f, 2.62f, -0.45f), new Vector3(0.28f, 0.38f, 0.28f), new Color(0.25f, 0.82f, 1.0f), 0, true);
        Part(PrimitiveType.Cylinder, "BalloonNeck", body.transform, new Vector3(0f, 3.00f, -0.45f), new Vector3(0.75f, 0.24f, 0.75f), balloonMain, 0);
        Part(PrimitiveType.Sphere, "BattleBalloon", body.transform, new Vector3(0f, 4.02f, -0.45f), new Vector3(2.35f, 2.15f, 2.65f), balloonMain, 0);
        Part(PrimitiveType.Sphere, "BalloonBelt", body.transform, new Vector3(0f, 4.02f, -0.45f), new Vector3(2.40f, 0.62f, 2.70f), balloonStripe, 0);
        Part(PrimitiveType.Sphere, "BalloonCrown", body.transform, new Vector3(0f, 4.82f, -0.45f), new Vector3(1.45f, 0.52f, 1.65f), steel, 1);

        var hlAnchor = new GameObject("HeadlightAnchor").transform;
        hlAnchor.SetParent(model.transform, false);
        hlAnchor.localPosition = new Vector3(0f, 0.72f, 2.04f);

        CreateWheelNode(model.transform, "wheel-front-left", new Vector3(-0.90f, 0.45f, 1.34f), 0.90f, steel);
        CreateWheelNode(model.transform, "wheel-front-right", new Vector3(0.90f, 0.45f, 1.34f), 0.90f, steel);
        CreateWheelNode(model.transform, "wheel-back-left", new Vector3(-0.90f, 0.45f, -1.34f), 0.90f, steel);
        CreateWheelNode(model.transform, "wheel-back-right", new Vector3(0.90f, 0.45f, -1.34f), 0.90f, steel);

        return model;
    }

    static GameObject BuildBabyWalker(CarStyle s, out Bounds bodyBounds)
    {
        var model = new GameObject("Model");
        bodyBounds = new Bounds(new Vector3(0f, 0.72f, 0f), new Vector3(1.55f, 1.05f, 2.70f));

        Color shellCol = s.bodyColor;        // Járóka fő műanyag váz
        Color seatCol = s.patternColor;      // Felső tálca és textil ülés szegély
        Color toyCol = s.accentColor;        // Játékív és színes gombok
        Color whiteTube = new Color(0.92f, 0.93f, 0.95f);
        Color darkPad = new Color(0.24f, 0.28f, 0.36f);

        var body = new GameObject("body");
        body.transform.SetParent(model.transform, false);

        // --- Alsó kerekített ütközőgyűrű (jellegzetes babajáróka alap!) ---
        const int segs = 16;
        float rx = 0.78f, rz = 1.24f;
        for (int i = 0; i < segs; i++)
        {
            float a0 = i / (float)segs * Mathf.PI * 2f;
            float a1 = (i + 1) / (float)segs * Mathf.PI * 2f;
            float am = (a0 + a1) * 0.5f;
            Vector3 p0 = new Vector3(Mathf.Sin(a0) * rx, 0.30f, Mathf.Cos(a0) * rz);
            Vector3 p1 = new Vector3(Mathf.Sin(a1) * rx, 0.30f, Mathf.Cos(a1) * rz);
            Vector3 mid = (p0 + p1) * 0.5f;
            float len = Vector3.Distance(p0, p1) + 0.08f;
            var ring = Part(PrimitiveType.Cube, $"BaseRing_{i}", body.transform, mid, new Vector3(0.20f, 0.14f, len), shellCol, 0);
            ring.transform.localRotation = Quaternion.LookRotation((p1 - p0).normalized);
        }
        // Elülső és hátsó lábtartó/merevítő lap az alsó gyűrűn belül
        Part(PrimitiveType.Cube, "BaseCrossF", body.transform, new Vector3(0f, 0.28f, 0.52f), new Vector3(1.18f, 0.06f, 0.32f), whiteTube, 0);
        Part(PrimitiveType.Cube, "BaseCrossB", body.transform, new Vector3(0f, 0.28f, -0.58f), new Vector3(1.18f, 0.06f, 0.32f), whiteTube, 0);

        // --- 4 ferde teleszkópos tartóláb az alsó gyűrűtől a felső tálcáig ---
        float[] legAngles = { 0.42f, -0.42f, Mathf.PI - 0.42f, Mathf.PI + 0.42f };
        for (int l = 0; l < 4; l++)
        {
            float a = legAngles[l];
            Vector3 bot = new Vector3(Mathf.Sin(a) * (rx * 0.86f), 0.32f, Mathf.Cos(a) * (rz * 0.86f));
            Vector3 top = new Vector3(Mathf.Sin(a) * 0.54f, 0.98f, Mathf.Cos(a) * 0.78f);
            Vector3 mid = (bot + top) * 0.5f;
            var leg = Part(PrimitiveType.Cylinder, $"WalkerLeg_{l}", body.transform, mid, new Vector3(0.08f, Vector3.Distance(bot, top) * 0.5f, 0.08f), whiteTube, 0);
            leg.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (top - bot).normalized);
        }

        // --- Felső babajáróka tálca, háttámla és textil ülőke ---
        float trayY = 0.98f;
        const int topSegs = 14;
        for (int i = 0; i < topSegs; i++)
        {
            float a0 = i / (float)topSegs * Mathf.PI * 2f;
            float a1 = (i + 1) / (float)topSegs * Mathf.PI * 2f;
            Vector3 p0 = new Vector3(Mathf.Sin(a0) * 0.56f, trayY, Mathf.Cos(a0) * 0.82f);
            Vector3 p1 = new Vector3(Mathf.Sin(a1) * 0.56f, trayY, Mathf.Cos(a1) * 0.82f);
            Vector3 mid = (p0 + p1) * 0.5f;
            float len = Vector3.Distance(p0, p1) + 0.06f;
            var rim = Part(PrimitiveType.Cube, $"TopRim_{i}", body.transform, mid, new Vector3(0.22f, 0.12f, len), seatCol, 0);
            rim.transform.localRotation = Quaternion.LookRotation((p1 - p0).normalized);
        }

        // Széles elülső játéktálca + magas kerekített háttámla
        Part(PrimitiveType.Cube, "PlayTray", body.transform, new Vector3(0f, trayY + 0.02f, 0.58f), new Vector3(0.98f, 0.10f, 0.52f), shellCol, 0);
        Part(PrimitiveType.Cube, "SeatBackrest", body.transform, new Vector3(0f, trayY + 0.16f, -0.72f), new Vector3(0.84f, 0.34f, 0.16f), seatCol, 0);
        Part(PrimitiveType.Cube, "SeatSling", body.transform, new Vector3(0f, 0.66f, -0.10f), new Vector3(0.54f, 0.12f, 0.62f), darkPad, 2);

        // --- Színes golyóvezető játékív és dudáló játékok a tálcán elöl! ---
        Part(PrimitiveType.Cube, "ToyBarL", body.transform, new Vector3(-0.36f, trayY + 0.18f, 0.58f), new Vector3(0.05f, 0.28f, 0.05f), toyCol, 0);
        Part(PrimitiveType.Cube, "ToyBarR", body.transform, new Vector3(0.36f, trayY + 0.18f, 0.58f), new Vector3(0.05f, 0.28f, 0.05f), toyCol, 0);
        Part(PrimitiveType.Cube, "ToyBarTop", body.transform, new Vector3(0f, trayY + 0.32f, 0.58f), new Vector3(0.76f, 0.05f, 0.05f), whiteTube, 1);

        Color[] beadCols = { new Color(0.95f, 0.18f, 0.16f), new Color(1f, 0.84f, 0.12f), new Color(0.16f, 0.80f, 0.96f), new Color(0.28f, 0.84f, 0.24f), new Color(0.95f, 0.35f, 0.72f) };
        for (int b = 0; b < 5; b++)
        {
            float bx = Mathf.Lerp(-0.24f, 0.24f, b / 4f);
            Part(PrimitiveType.Sphere, $"Bead_{b}", body.transform, new Vector3(bx, trayY + 0.32f, 0.58f), Vector3.one * 0.12f, beadCols[b], 0);
        }
        // Színes nyomógombok a tálcán
        Part(PrimitiveType.Cube, "ToyBtn1", body.transform, new Vector3(-0.24f, trayY + 0.08f, 0.48f), new Vector3(0.14f, 0.04f, 0.12f), new Color(1f, 0.82f, 0.12f), 0);
        Part(PrimitiveType.Cube, "ToyBtn2", body.transform, new Vector3(0.24f, trayY + 0.08f, 0.48f), new Vector3(0.14f, 0.04f, 0.12f), new Color(0.18f, 0.82f, 0.96f), 0);
        Part(PrimitiveType.Cylinder, "ToyHornCenter", body.transform, new Vector3(0f, trayY + 0.08f, 0.42f), new Vector3(0.16f, 0.04f, 0.16f), new Color(0.95f, 0.20f, 0.16f), 0);

        // Két kis vidám fényszóró az elülső szoknyán
        Part(PrimitiveType.Cylinder, "WalkerLightL", body.transform, new Vector3(-0.36f, 0.30f, rz + 0.06f), new Vector3(0.14f, 0.04f, 0.14f), new Color(1f, 0.96f, 0.75f), 0, true).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(PrimitiveType.Cylinder, "WalkerLightR", body.transform, new Vector3(0.36f, 0.30f, rz + 0.06f), new Vector3(0.14f, 0.04f, 0.14f), new Color(1f, 0.96f, 0.75f), 0, true).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // 4 pici bolygókerék az alsó gyűrű sarkai alatt
        CreateWheelNode(model.transform, "wheel-front-left", new Vector3(-0.62f, 0.18f, 1.12f), 0.34f, toyCol);
        CreateWheelNode(model.transform, "wheel-front-right", new Vector3(0.62f, 0.18f, 1.12f), 0.34f, toyCol);
        CreateWheelNode(model.transform, "wheel-back-left", new Vector3(-0.62f, 0.18f, -1.12f), 0.34f, toyCol);
        CreateWheelNode(model.transform, "wheel-back-right", new Vector3(0.62f, 0.18f, -1.12f), 0.34f, toyCol);

        return model;
    }

    static GameObject BuildShoppingCart(CarStyle s, out Bounds bodyBounds)
    {
        var model = new GameObject("Model");
        bodyBounds = new Bounds(new Vector3(0f, 0.72f, 0f), new Vector3(1.15f, 1.15f, 2.75f));

        Color chromeCol = new Color(0.84f, 0.86f, 0.89f);
        Color plasticCol = s.bodyColor; // Fő szín: kosár perem, tolókar fogantyú és gyerekülés!
        Color accentCol = s.patternColor;
        Color darkSteel = new Color(0.18f, 0.19f, 0.22f);

        // Jelképes "body" node a bounds és a színezhető alkatrészek köré
        var body = new GameObject("body");
        body.transform.SetParent(model.transform, false);

        // --- Alsó csőváz (szélesség ~1.25m, hossz ~2.7m hogy tökéletesen illeszkedjen a keréktávhoz) ---
        float ax = 0.56f;
        Part(PrimitiveType.Cube, "FrameL", body.transform, new Vector3(-ax, 0.30f, 0f), new Vector3(0.06f, 0.06f, 2.55f), chromeCol, 1);
        Part(PrimitiveType.Cube, "FrameR", body.transform, new Vector3(ax, 0.30f, 0f), new Vector3(0.06f, 0.06f, 2.55f), chromeCol, 1);
        Part(PrimitiveType.Cube, "FrameF", body.transform, new Vector3(0f, 0.30f, 1.24f), new Vector3(ax * 2f + 0.06f, 0.06f, 0.07f), chromeCol, 1);
        Part(PrimitiveType.Cube, "FrameB", body.transform, new Vector3(0f, 0.30f, -1.24f), new Vector3(ax * 2f + 0.06f, 0.06f, 0.07f), chromeCol, 1);
        Part(PrimitiveType.Cube, "TrayCross1", body.transform, new Vector3(0f, 0.29f, 0.4f), new Vector3(ax * 2f, 0.035f, 0.06f), chromeCol, 1);
        Part(PrimitiveType.Cube, "TrayCross2", body.transform, new Vector3(0f, 0.29f, -0.4f), new Vector3(ax * 2f, 0.035f, 0.06f), chromeCol, 1);

        // Hátsó ferde tartólábak a kosárhoz és tolókarhoz
        var legL = Part(PrimitiveType.Cylinder, "LegL", body.transform, new Vector3(-ax, 0.92f, -1.10f), new Vector3(0.065f, 0.72f, 0.065f), chromeCol, 1);
        legL.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
        var legR = Part(PrimitiveType.Cylinder, "LegR", body.transform, new Vector3(ax, 0.92f, -1.10f), new Vector3(0.065f, 0.72f, 0.065f), chromeCol, 1);
        legR.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
        var diagL = Part(PrimitiveType.Cylinder, "DiagL", body.transform, new Vector3(-ax * 0.95f, 0.48f, -0.15f), new Vector3(0.055f, 0.48f, 0.055f), chromeCol, 1);
        diagL.transform.localRotation = Quaternion.Euler(52f, 0f, 0f);
        var diagR = Part(PrimitiveType.Cylinder, "DiagR", body.transform, new Vector3(ax * 0.95f, 0.48f, -0.15f), new Vector3(0.055f, 0.48f, 0.055f), chromeCol, 1);
        diagR.transform.localRotation = Quaternion.Euler(52f, 0f, 0f);

        // --- Hálós drótkosár (alul zárva, oldalról/felülről átlátszó drótrács!) ---
        float botY = 0.62f, topY = 1.48f;
        float wBot = 0.56f, wTop = 0.66f;
        float zF = 1.24f, zB = -1.04f;

        // Kosár alsó és felső vázgyűrűk
        for (int row = 0; row < 5; row++)
        {
            float t = row / 4f;
            float y = Mathf.Lerp(botY, topY, t);
            float w = Mathf.Lerp(wBot, wTop, t);
            float fz = Mathf.Lerp(zF * 0.92f, zF, t);
            float bz = Mathf.Lerp(zB * 0.96f, zB, t);
            float wire = (row == 4 || row == 0) ? 0.045f : 0.024f;
            Part(PrimitiveType.Cube, $"WireL_{row}", body.transform, new Vector3(-w, y, (fz + bz) * 0.5f), new Vector3(wire, wire, fz - bz), chromeCol, 1);
            Part(PrimitiveType.Cube, $"WireR_{row}", body.transform, new Vector3(w, y, (fz + bz) * 0.5f), new Vector3(wire, wire, fz - bz), chromeCol, 1);
            Part(PrimitiveType.Cube, $"WireF_{row}", body.transform, new Vector3(0f, y, fz), new Vector3(w * 2f + wire, wire, wire), chromeCol, 1);
            Part(PrimitiveType.Cube, $"WireB_{row}", body.transform, new Vector3(0f, y, bz), new Vector3(w * 2f + wire, wire, wire), chromeCol, 1);
        }

        // Függőleges drótpálcák az oldalakon és az elején/hátulján
        int sideBars = 9;
        for (int i = 0; i <= sideBars; i++)
        {
            float u = i / (float)sideBars;
            float z = Mathf.Lerp(zB, zF, u);
            float ym = (botY + topY) * 0.5f;
            float wm = (wBot + wTop) * 0.5f;
            float h = topY - botY;
            var bl = Part(PrimitiveType.Cube, $"VBarL_{i}", body.transform, new Vector3(-wm, ym, z), new Vector3(0.022f, h, 0.022f), chromeCol, 1);
            bl.transform.localRotation = Quaternion.Euler(0f, 0f, -6f);
            var br = Part(PrimitiveType.Cube, $"VBarR_{i}", body.transform, new Vector3(wm, ym, z), new Vector3(0.022f, h, 0.022f), chromeCol, 1);
            br.transform.localRotation = Quaternion.Euler(0f, 0f, 6f);
        }
        int endBars = 6;
        for (int i = 1; i < endBars; i++)
        {
            float u = i / (float)endBars * 2f - 1f;
            float ym = (botY + topY) * 0.5f;
            float h = topY - botY;
            Part(PrimitiveType.Cube, $"FBar_{i}", body.transform, new Vector3(u * wBot, ym, zF - 0.03f), new Vector3(0.022f, h, 0.022f), chromeCol, 1);
            Part(PrimitiveType.Cube, $"BBar_{i}", body.transform, new Vector3(u * wBot, ym, zB + 0.02f), new Vector3(0.022f, h, 0.022f), chromeCol, 1);
        }
        // Kosár alja drótrács
        for (int i = -4; i <= 4; i++)
            Part(PrimitiveType.Cube, $"FloorWireZ_{i}", body.transform, new Vector3(i * 0.12f, botY, (zF + zB) * 0.5f), new Vector3(0.022f, 0.022f, zF - zB - 0.1f), chromeCol, 1);
        for (int i = 0; i < 8; i++)
        {
            float z = Mathf.Lerp(zB + 0.1f, zF - 0.1f, i / 7f);
            Part(PrimitiveType.Cube, $"FloorWireX_{i}", body.transform, new Vector3(0f, botY, z), new Vector3(wBot * 2f, 0.022f, 0.022f), chromeCol, 1);
        }

        // --- Színezhető műanyag tolókar, sarokvédők és lehajtható gyerekülés ---
        var handle = Part(PrimitiveType.Cylinder, "PushHandle", body.transform, new Vector3(0f, 1.58f, -1.28f), new Vector3(0.11f, wTop + 0.08f, 0.11f), plasticCol, 0);
        handle.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Part(PrimitiveType.Cube, "HandleBracketL", body.transform, new Vector3(-wTop, 1.52f, -1.16f), new Vector3(0.06f, 0.07f, 0.28f), plasticCol, 0);
        Part(PrimitiveType.Cube, "HandleBracketR", body.transform, new Vector3(wTop, 1.52f, -1.16f), new Vector3(0.06f, 0.07f, 0.28f), plasticCol, 0);
        Part(PrimitiveType.Cube, "CornerFL", body.transform, new Vector3(-wTop, topY + 0.01f, zF), new Vector3(0.10f, 0.10f, 0.12f), plasticCol, 0);
        Part(PrimitiveType.Cube, "CornerFR", body.transform, new Vector3(wTop, topY + 0.01f, zF), new Vector3(0.10f, 0.10f, 0.12f), plasticCol, 0);
        Part(PrimitiveType.Cube, "ChildSeatBack", body.transform, new Vector3(0f, 1.16f, -0.78f), new Vector3(wBot * 1.75f, 0.36f, 0.05f), accentCol, 0).transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
        Part(PrimitiveType.Cube, "FrontTrim", body.transform, new Vector3(0f, topY - 0.05f, zF + 0.01f), new Vector3(wTop * 1.85f, 0.10f, 0.04f), plasticCol, 0);

        // --- Kis turbó motor + benzintank az alvázon + hátsó dupla kipufogó a Nitro lángokhoz ---
        Part(PrimitiveType.Cube, "EngineBlock", body.transform, new Vector3(0f, 0.44f, -0.72f), new Vector3(0.46f, 0.26f, 0.44f), darkSteel, 1);
        var turbo = Part(PrimitiveType.Cylinder, "EngineHead", body.transform, new Vector3(0f, 0.56f, -0.70f), new Vector3(0.24f, 0.09f, 0.24f), plasticCol, 0);
        turbo.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);

        // Első lámpák a kosár elején
        Part(PrimitiveType.Cylinder, "CartLightL", body.transform, new Vector3(-0.38f, 1.44f, zF + 0.04f), new Vector3(0.13f, 0.04f, 0.13f), new Color(1f, 0.96f, 0.75f), 0, true).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(PrimitiveType.Cylinder, "CartLightR", body.transform, new Vector3(0.38f, 1.44f, zF + 0.04f), new Vector3(0.13f, 0.04f, 0.13f), new Color(1f, 0.96f, 0.75f), 0, true).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // Kerék csomópontok & forgó görgővillák (pontosan 2.67m tengelytáv, CarModels.Apply felrakja a kerekeket!)
        CreateWheelNode(model.transform, "wheel-front-left", new Vector3(-0.62f, 0.19f, 1.24f), 0.36f, plasticCol);
        CreateWheelNode(model.transform, "wheel-front-right", new Vector3(0.62f, 0.19f, 1.24f), 0.36f, plasticCol);
        CreateWheelNode(model.transform, "wheel-back-left", new Vector3(-0.62f, 0.19f, -1.24f), 0.36f, plasticCol);
        CreateWheelNode(model.transform, "wheel-back-right", new Vector3(0.62f, 0.19f, -1.24f), 0.36f, plasticCol);

        // Villák a kosár alváza alatt a 4 görgő fölött
        foreach (float sx in new[] { -0.62f, 0.62f })
            foreach (float sz in new[] { 1.24f, -1.24f })
                Part(PrimitiveType.Cube, "CasterFork", body.transform, new Vector3(sx, 0.25f, sz - 0.04f), new Vector3(0.14f, 0.14f, 0.14f), chromeCol, 1);

        return model;
    }

    static GameObject BuildFormulaCar(CarStyle s, out Bounds bodyBounds)
    {
        var model = new GameObject("Model");
        bodyBounds = new Bounds(new Vector3(0f, 0.45f, 0f), new Vector3(1.55f, 0.85f, 3.20f));

        Color main = s.bodyColor;
        Color sec = s.patternColor;
        Color acc = s.accentColor;
        Color carbon = new Color(0.11f, 0.12f, 0.14f);
        int fin = s.paintFinish;

        var body = new GameObject("body");
        body.transform.SetParent(model.transform, false);

        // Alacsony monocoque + keskeny orrkúp
        Part(PrimitiveType.Cube, "FloorPlank", body.transform, new Vector3(0f, 0.16f, -0.10f), new Vector3(1.38f, 0.06f, 2.55f), carbon, 2);
        Part(PrimitiveType.Cube, "Monocoque", body.transform, new Vector3(0f, 0.38f, 0.25f), new Vector3(0.64f, 0.36f, 1.50f), main, fin);
        var nose = Part(PrimitiveType.Cube, "NoseCone", body.transform, new Vector3(0f, 0.32f, 1.28f), new Vector3(0.42f, 0.24f, 1.05f), main, fin);
        nose.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
        Part(PrimitiveType.Cube, "NoseStripe", body.transform, new Vector3(0f, 0.41f, 1.24f), new Vector3(0.18f, 0.12f, 1.02f), sec, fin);

        // Első több-elemes F1 szárny
        Part(PrimitiveType.Cube, "FrontWingMain", body.transform, new Vector3(0f, 0.18f, 1.72f), new Vector3(1.66f, 0.05f, 0.38f), carbon, 2);
        Part(PrimitiveType.Cube, "FrontWingFlap", body.transform, new Vector3(0f, 0.23f, 1.66f), new Vector3(1.60f, 0.045f, 0.22f), sec, fin).transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
        Part(PrimitiveType.Cube, "FWEndL", body.transform, new Vector3(-0.83f, 0.26f, 1.70f), new Vector3(0.05f, 0.22f, 0.44f), main, fin);
        Part(PrimitiveType.Cube, "FWEndR", body.transform, new Vector3(0.83f, 0.26f, 1.70f), new Vector3(0.05f, 0.22f, 0.44f), main, fin);

        // Oldaldobozok (sidepods) & hűtőbemenetek
        Part(PrimitiveType.Cube, "SidepodL", body.transform, new Vector3(-0.56f, 0.36f, -0.25f), new Vector3(0.46f, 0.30f, 1.28f), main, fin);
        Part(PrimitiveType.Cube, "SidepodR", body.transform, new Vector3(0.56f, 0.36f, -0.25f), new Vector3(0.46f, 0.30f, 1.28f), main, fin);
        Part(PrimitiveType.Cube, "PodTrimL", body.transform, new Vector3(-0.79f, 0.38f, -0.25f), new Vector3(0.04f, 0.12f, 1.22f), acc, fin);
        Part(PrimitiveType.Cube, "PodTrimR", body.transform, new Vector3(0.79f, 0.38f, -0.25f), new Vector3(0.04f, 0.12f, 1.22f), acc, fin);
        Part(PrimitiveType.Cube, "IntakeL", body.transform, new Vector3(-0.56f, 0.37f, 0.39f), new Vector3(0.36f, 0.20f, 0.06f), carbon, 2);
        Part(PrimitiveType.Cube, "IntakeR", body.transform, new Vector3(0.56f, 0.37f, 0.39f), new Vector3(0.36f, 0.20f, 0.06f), carbon, 2);

        // Motorburkolat, felső légbeömlő, cápauszony & HALO védelem
        Part(PrimitiveType.Cube, "Airbox", body.transform, new Vector3(0f, 0.72f, -0.45f), new Vector3(0.34f, 0.32f, 0.75f), main, fin);
        Part(PrimitiveType.Cube, "AirboxHole", body.transform, new Vector3(0f, 0.78f, -0.08f), new Vector3(0.24f, 0.18f, 0.05f), carbon, 2);
        Part(PrimitiveType.Cube, "SharkFin", body.transform, new Vector3(0f, 0.66f, -0.95f), new Vector3(0.05f, 0.42f, 0.88f), sec, fin);
        Part(PrimitiveType.Cube, "EngineRear", body.transform, new Vector3(0f, 0.38f, -0.95f), new Vector3(0.56f, 0.34f, 0.95f), main, fin);

        // Sima ívelt F1 Halo cockpit + karbon lengőkarok + hátsó szárny & diffúzor
        var haloPts = new[] { new Vector3(-0.26f, 0.58f, -0.22f), new Vector3(-0.22f, 0.68f, 0.08f), new Vector3(0f, 0.62f, 0.36f), new Vector3(0.22f, 0.68f, 0.08f), new Vector3(0.26f, 0.58f, -0.22f) };
        MeshPart(ProceduralCarMesh.BuildTubeChain("HaloRingMesh", haloPts, new[] { 0.032f, 0.032f, 0.032f, 0.032f, 0.032f }, new[] { 0.032f, 0.032f, 0.032f, 0.032f, 0.032f }, 8), "HaloRingMesh", body.transform, carbon, 2, null, bodyBounds);
        Part(PrimitiveType.Cube, "HaloPillar", body.transform, new Vector3(0f, 0.50f, 0.32f), new Vector3(0.05f, 0.22f, 0.07f), carbon, 2);
        Part(PrimitiveType.Cube, "Airbox", body.transform, new Vector3(0f, 0.72f, -0.45f), new Vector3(0.32f, 0.30f, 0.74f), main, fin);
        Part(PrimitiveType.Cube, "AirboxHole", body.transform, new Vector3(0f, 0.78f, -0.08f), new Vector3(0.22f, 0.16f, 0.05f), carbon, 2);
        Part(PrimitiveType.Cube, "SharkFin", body.transform, new Vector3(0f, 0.66f, -0.95f), new Vector3(0.045f, 0.40f, 0.86f), sec, fin);
        Part(PrimitiveType.Cube, "EngineRear", body.transform, new Vector3(0f, 0.38f, -0.95f), new Vector3(0.54f, 0.32f, 0.92f), main, fin);
        foreach (float sz in new[] { 1.32f, -1.32f })
        {
            Part(PrimitiveType.Cube, "WishboneT_" + sz, body.transform, new Vector3(0f, 0.34f, sz), new Vector3(1.56f, 0.035f, 0.12f), carbon, 2);
            Part(PrimitiveType.Cube, "WishboneB_" + sz, body.transform, new Vector3(0f, 0.22f, sz), new Vector3(1.56f, 0.035f, 0.12f), carbon, 2);
        }
        MeshPart(ProceduralCarMesh.BuildBeveledAeroWing("RearF1Wing", 1.78f, 0.38f, 0.06f, 0.06f, 0.90f), "RearF1Wing", body.transform, main, fin, null, bodyBounds, new Vector3(0f, 0.94f, -1.58f));
        Part(PrimitiveType.Cube, "Diffuser", body.transform, new Vector3(0f, 0.17f, -1.52f), new Vector3(1.08f, 0.12f, 0.30f), carbon, 2);
        Part(PrimitiveType.Cube, "RainLight", body.transform, new Vector3(0f, 0.30f, -1.66f), new Vector3(0.10f, 0.14f, 0.05f), new Color(1f, 0.15f, 0.1f), 0, true);

        CreateWheelNode(model.transform, "wheel-front-left", new Vector3(-0.88f, 0.38f, 1.33f), 0.76f, sec);
        CreateWheelNode(model.transform, "wheel-front-right", new Vector3(0.88f, 0.38f, 1.33f), 0.76f, sec);
        CreateWheelNode(model.transform, "wheel-back-left", new Vector3(-0.90f, 0.41f, -1.33f), 0.82f, sec);
        CreateWheelNode(model.transform, "wheel-back-right", new Vector3(0.90f, 0.41f, -1.33f), 0.82f, sec);

        return model;
    }

    public static void AttachClassBodykit(string fileId, Transform modelRoot, Bounds bodyBounds, CarStyle s)
    {
        if (fileId != "wrc-rally1" && fileId != "safari-rally" && fileId != "drift-s15"
            && fileId != "drift-coupe" && fileId != "drift-muscle" && fileId != "race-tcr" && fileId != "race" && fileId != "race-gt3")
            return;

        var kit = new GameObject("ClassBodykit").transform;
        kit.SetParent(modelRoot, false);

        Vector3 min = bodyBounds.min, max = bodyBounds.max;
        float w = bodyBounds.size.x;
        Color carbon = new Color(0.12f, 0.13f, 0.15f);
        Color chrome = new Color(0.84f, 0.87f, 0.90f);

        // Ívelt, karcsú karbon/fényezett küszöbpenge kockák helyett!
        if (fileId == "wrc-rally1" || fileId == "drift-s15" || fileId == "race-tcr" || fileId == "drift-muscle")
        {
            foreach (float sx in new[] { -1f, 1f })
            {
                var sk = MeshPart(ProceduralCarMesh.BuildBeveledAeroWing("SideSkirtMesh", bodyBounds.size.z * 0.40f, 0.06f, 0.025f, 0.01f, 0.88f),
                    "SideSkirt", kit, carbon, 2, null, bodyBounds, new Vector3(sx * (w * 0.47f), min.y + 0.03f, (min.z + max.z) * 0.5f));
                sk.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }
        }

        if (fileId == "drift-s15")
        {
            TexturedPart(PrimitiveType.Cube, "Intercooler", kit, new Vector3(0f, min.y + 0.12f, max.z - 0.03f), new Vector3(w * 0.36f, 0.09f, 0.03f), ProceduralTextures.GrilleMesh(), chrome, 1);
            MeshPart(ProceduralCarMesh.BuildBeveledAeroWing("DiffuserWing", w * 0.72f, 0.10f, 0.03f, 0.02f, 0.90f), "RearDiffuser", kit, carbon, 2, null, bodyBounds, new Vector3(0f, min.y + 0.04f, min.z + 0.03f));
        }
        else if (fileId == "drift-coupe")
        {
            Part(PrimitiveType.Cube, "HoodVentL", kit, new Vector3(-w * 0.18f, Mathf.Lerp(min.y, max.y, 0.60f), Mathf.Lerp(min.z, max.z, 0.78f)), new Vector3(0.14f, 0.02f, 0.24f), carbon, 2);
            Part(PrimitiveType.Cube, "HoodVentR", kit, new Vector3(w * 0.18f, Mathf.Lerp(min.y, max.y, 0.60f), Mathf.Lerp(min.z, max.z, 0.78f)), new Vector3(0.14f, 0.02f, 0.24f), carbon, 2);
        }
        else if (fileId == "drift-muscle")
        {
            float hoodY = Mathf.Lerp(min.y, max.y, 0.60f);
            float hoodZ = Mathf.Lerp(min.z, max.z, 0.74f);
            Part(PrimitiveType.Cube, "V8Blower", kit, new Vector3(0f, hoodY + 0.09f, hoodZ), new Vector3(0.24f, 0.15f, 0.34f), chrome, 1);
            Part(PrimitiveType.Cylinder, "BlowerScoopL", kit, new Vector3(-0.06f, hoodY + 0.17f, hoodZ + 0.04f), new Vector3(0.08f, 0.11f, 0.08f), new Color(0.88f, 0.12f, 0.10f), 0).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(PrimitiveType.Cylinder, "BlowerScoopR", kit, new Vector3(0.06f, hoodY + 0.17f, hoodZ + 0.04f), new Vector3(0.08f, 0.11f, 0.08f), new Color(0.88f, 0.12f, 0.10f), 0).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        else if (fileId == "safari-rally")
        {
            var bPts = new[] { new Vector3(-w * 0.35f, min.y + 0.14f, max.z + 0.02f), new Vector3(-w * 0.31f, min.y + 0.34f, max.z + 0.03f), new Vector3(w * 0.31f, min.y + 0.34f, max.z + 0.03f), new Vector3(w * 0.35f, min.y + 0.14f, max.z + 0.02f) };
            MeshPart(ProceduralCarMesh.BuildTubeChain("SafariBullBar", bPts, new[] { 0.024f, 0.024f, 0.024f, 0.024f }, new[] { 0.024f, 0.024f, 0.024f, 0.024f }, 8), "BullBarTube", kit, carbon, 2, null, bodyBounds);
            Part(PrimitiveType.Cube, "RoofRack", kit, new Vector3(0f, max.y + 0.025f, Mathf.Lerp(min.z, max.z, 0.42f)), new Vector3(w * 0.56f, 0.03f, 0.68f), carbon, 2);
            Part(PrimitiveType.Cylinder, "RoofSpare", kit, new Vector3(0f, max.y + 0.08f, Mathf.Lerp(min.z, max.z, 0.38f)), new Vector3(0.42f, 0.07f, 0.42f), new Color(0.10f, 0.10f, 0.12f), 2);
        }
        else if (fileId == "wrc-rally1")
        {
            foreach (float sx in new[] { -1f, 1f })
                MeshPart(ProceduralCarMesh.BuildBeveledAeroWing("WrcCanard", 0.09f, 0.16f, 0.018f, 0.02f, 0.72f), "Diveplane", kit, s.accentColor, 0, null, bodyBounds, new Vector3(sx * w * 0.48f, min.y + 0.15f, max.z - 0.04f)).transform.localRotation = Quaternion.Euler(10f, 0f, -sx * 16f);
            MeshPart(ProceduralCarMesh.BuildBeveledAeroWing("WrcDiff", w * 0.76f, 0.10f, 0.03f, 0.02f, 0.90f), "WRCDiffuser", kit, carbon, 2, null, bodyBounds, new Vector3(0f, min.y + 0.04f, min.z + 0.02f));
        }
        else if (fileId == "race-tcr" || fileId == "race" || fileId == "race-gt3")
        {
            MeshPart(ProceduralCarMesh.BuildBeveledAeroWing("EnduranceDiff", w * 0.78f, 0.11f, 0.03f, 0.02f, 0.90f), "EnduranceDiffuser", kit, carbon, 2, null, bodyBounds, new Vector3(0f, min.y + 0.04f, min.z + 0.02f));
        }
    }

    static void AddHeadlightCluster(Transform parent, string prefix, float zPos, float yPos, float halfW, bool isFront, bool dualRound)
    {
        Color bezel = new Color(0.14f, 0.15f, 0.17f);
        Color glow = isFront ? new Color(1.0f, 0.96f, 0.86f) : new Color(0.95f, 0.12f, 0.09f);
        Color amber = new Color(1.0f, 0.62f, 0.10f);
        float dirZ = isFront ? 1f : -1f;
        foreach (float sx in new[] { -1f, 1f })
        {
            if (dualRound && isFront)
            {
                for (int r = 0; r < 2; r++)
                {
                    float lx = sx * (halfW - r * 0.18f);
                    Part(PrimitiveType.Cylinder, $"{prefix}_Bezel_{r}", parent, new Vector3(lx, yPos, zPos), new Vector3(0.16f, 0.03f, 0.16f), bezel, 1).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Part(PrimitiveType.Cylinder, $"{prefix}_Lens_{r}", parent, new Vector3(lx, yPos, zPos + dirZ * 0.02f), new Vector3(0.12f, 0.02f, 0.12f), glow, 0, true).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
            }
            else
            {
                Part(PrimitiveType.Cube, $"{prefix}_Bezel", parent, new Vector3(sx * halfW, yPos, zPos), new Vector3(0.28f, 0.10f, 0.05f), bezel, 1);
                Part(PrimitiveType.Cube, $"{prefix}_Main", parent, new Vector3(sx * (halfW - 0.03f), yPos, zPos + dirZ * 0.025f), new Vector3(0.20f, 0.065f, 0.03f), glow, 0, true);
                Part(PrimitiveType.Cube, $"{prefix}_Ind", parent, new Vector3(sx * (halfW + 0.09f), yPos, zPos + dirZ * 0.025f), new Vector3(0.065f, 0.065f, 0.03f), amber, 0, true);
            }
        }
    }

    static GameObject MeshPart(Mesh mesh, string name, Transform parent, Color color, int finish, CarStyle livery, Bounds bodyBounds, Vector3? localPos = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        if (localPos.HasValue) go.transform.localPosition = localPos.Value;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        var mat = new Material(CarModels.CarShader);
        mat.SetColor(BaseColorId, color);
        mat.SetFloat(PatternId, livery != null ? livery.pattern : 0f);
        if (livery != null)
        {
            mat.SetColor(PatternColorId, livery.patternColor);
            mat.SetColor(AccentColorId, livery.accentColor);
            mat.SetVector("_CarBoundsMin", bodyBounds.min);
            mat.SetVector("_CarBoundsSize", bodyBounds.size);
        }
        mat.SetFloat(FinishId, finish);
        mat.SetFloat(UseMaskId, livery != null ? 1f : 0f);
        mat.SetFloat(OutlineId, 0f);
        if (mat.HasProperty(MetallicId)) mat.SetFloat(MetallicId, finish == 1 ? 0.86f : 0.14f);
        if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, finish == 2 ? 0.24f : 0.84f);
        mr.sharedMaterial = mat;
        return go;
    }

    static GameObject TexturedPart(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Texture2D tex, Color tint, int finish)
    {
        var go = Part(type, name, parent, pos, scale, tint, finish);
        var mat = go.GetComponent<MeshRenderer>().sharedMaterial;
        mat.mainTexture = tex;
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        return go;
    }

    static GameObject TexturedMeshPart(Mesh mesh, string name, Transform parent, Texture2D tex, Color tint, int finish)
    {
        var go = MeshPart(mesh, name, parent, tint, finish, null, new Bounds());
        var mat = go.GetComponent<MeshRenderer>().sharedMaterial;
        mat.mainTexture = tex;
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        return go;
    }

    static void CreateWheelNode(Transform parent, string name, Vector3 pos, float size, Color hubCol)
    {
        var w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        w.name = name;
        w.transform.SetParent(parent, false);
        w.transform.localPosition = pos;
        w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        w.transform.localScale = new Vector3(size, size * 0.28f, size);
        Object.DestroyImmediate(w.GetComponent<Collider>());
        var mr = w.GetComponent<MeshRenderer>();
        var s = CarModels.CarShader;
        var mat = new Material(s);
        mat.SetColor(BaseColorId, hubCol);
        mat.SetFloat(UseMaskId, 0f);
        mat.SetFloat(OutlineId, 0f);
        mr.sharedMaterial = mat;
    }

    // 5. Rendőrautó (fekete-fehér interceptor szedán + tető fényhíd szirénával 50% HP alatt!)
    static GameObject BuildPoliceCar(CarStyle s, out Bounds bodyBounds)
    {
        var model = new GameObject("Model");
        bodyBounds = new Bounds(new Vector3(0f, 0.72f, 0f), new Vector3(1.88f, 1.48f, 4.18f));

        Color copBlack = new Color(0.06f, 0.07f, 0.09f);
        Color copWhite = new Color(0.95f, 0.96f, 0.98f);
        Color steel = new Color(0.24f, 0.27f, 0.30f);
        Color chrome = new Color(0.84f, 0.86f, 0.90f);
        Color badgeGold = new Color(0.98f, 0.78f, 0.16f);

        var body = new GameObject("body");
        body.transform.SetParent(model.transform, false);

        var secs = new[]
        {
            new ProceduralCarMesh.CarSection(-2.06f, 0.82f, 0.86f, 0.74f, 0.20f, 0.64f, 0.74f, 0.76f),
            new ProceduralCarMesh.CarSection(-1.25f, 0.88f, 0.92f, 0.78f, 0.19f, 0.68f, 0.76f, 0.78f),
            new ProceduralCarMesh.CarSection( 0.55f, 0.88f, 0.92f, 0.78f, 0.19f, 0.68f, 0.76f, 0.78f),
            new ProceduralCarMesh.CarSection( 1.32f, 0.86f, 0.90f, 0.74f, 0.19f, 0.64f, 0.74f, 0.76f),
            new ProceduralCarMesh.CarSection( 2.02f, 0.78f, 0.84f, 0.64f, 0.20f, 0.56f, 0.65f, 0.66f),
        };
        MeshPart(ProceduralCarMesh.BuildCarShell("PoliceHull", secs, 1.34f, -1.34f, 0.44f, 0.24f), "PoliceHull", body.transform, copBlack, 0, null, bodyBounds);

        // Fehér ajtópanelek + arany rendőrjelvény + fehér tető (klasszikus járőrautó festés!)
        foreach (float sx in new[] { -1f, 1f })
        {
            Part(PrimitiveType.Cube, "PoliceDoorW", body.transform, new Vector3(sx * 0.92f, 0.50f, -0.06f), new Vector3(0.03f, 0.46f, 1.62f), copWhite, 0);
            Part(PrimitiveType.Cylinder, "PoliceBadge", body.transform, new Vector3(sx * 0.94f, 0.53f, 0.24f), new Vector3(0.18f, 0.015f, 0.18f), badgeGold, 1).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Part(PrimitiveType.Cube, "PoliceStripe", body.transform, new Vector3(sx * 0.935f, 0.34f, -0.06f), new Vector3(0.025f, 0.055f, 1.62f), new Color(0.12f, 0.38f, 0.92f), 0);
        }

        // Felső kabin + fehér tető + üvegek
        var roofSecs = new[]
        {
            new ProceduralCarMesh.CarSection(-1.05f, 0.70f, 0.72f, 0.64f, 1.26f, 1.32f, 1.38f, 1.40f),
            new ProceduralCarMesh.CarSection( 0.45f, 0.70f, 0.72f, 0.64f, 1.26f, 1.32f, 1.38f, 1.40f),
        };
        MeshPart(ProceduralCarMesh.BuildCarShell("PoliceRoof", roofSecs, 99f, -99f, 0f, 0f), "PoliceRoof", body.transform, copWhite, 0, null, bodyBounds);

        var wf = Part(PrimitiveType.Cube, "PoliceWindshield", body.transform, new Vector3(0f, 1.02f, 0.66f), new Vector3(1.36f, 0.64f, 0.03f), steel, 0);
        wf.transform.localRotation = Quaternion.Euler(-34f, 0f, 0f);
        wf.GetComponent<MeshRenderer>().sharedMaterial = CarModels.GetGlassMaterialPublic();
        var wr = Part(PrimitiveType.Cube, "PoliceRearGlass", body.transform, new Vector3(0f, 1.02f, -1.24f), new Vector3(1.36f, 0.62f, 0.03f), steel, 0);
        wr.transform.localRotation = Quaternion.Euler(36f, 0f, 0f);
        wr.GetComponent<MeshRenderer>().sharedMaterial = CarModels.GetGlassMaterialPublic();
        foreach (float sx in new[] { -0.71f, 0.71f })
        {
            var sg = Part(PrimitiveType.Cube, "PoliceSideGlass", body.transform, new Vector3(sx, 1.02f, -0.30f), new Vector3(0.03f, 0.48f, 1.42f), steel, 0);
            sg.GetComponent<MeshRenderer>().sharedMaterial = CarModels.GetGlassMaterialPublic();
            Part(PrimitiveType.Cube, "PoliceBPillar", body.transform, new Vector3(sx, 1.02f, -0.22f), new Vector3(0.06f, 0.56f, 0.09f), copBlack, 0);
            Part(PrimitiveType.Cube, "PoliceAPillar", body.transform, new Vector3(sx, 1.02f, 0.66f), new Vector3(0.06f, 0.64f, 0.07f), copBlack, 0).transform.localRotation = Quaternion.Euler(-34f, 0f, 0f);
            Part(PrimitiveType.Cube, "PoliceCPillar", body.transform, new Vector3(sx, 1.02f, -1.24f), new Vector3(0.07f, 0.62f, 0.12f), copBlack, 0).transform.localRotation = Quaternion.Euler(36f, 0f, 0f);
        }

        // Acél első gallytörő (pushbar), antenna & hátsó dupla kipufogó
        var pBar = new[] { new Vector3(-0.46f, 0.24f, 2.08f), new Vector3(-0.42f, 0.72f, 2.12f), new Vector3(0.42f, 0.72f, 2.12f), new Vector3(0.46f, 0.24f, 2.08f) };
        MeshPart(ProceduralCarMesh.BuildTubeChain("PolicePushBar", pBar, new[] { 0.035f, 0.035f, 0.035f, 0.035f }, new[] { 0.035f, 0.035f, 0.035f, 0.035f }, 8), "PolicePushBar", body.transform, steel, 1, null, bodyBounds);
        Part(PrimitiveType.Cube, "PolicePushCross", body.transform, new Vector3(0f, 0.48f, 2.12f), new Vector3(0.88f, 0.055f, 0.055f), steel, 1);
        Part(PrimitiveType.Cylinder, "PoliceAntenna", body.transform, new Vector3(0.50f, 1.18f, -1.78f), new Vector3(0.015f, 0.46f, 0.015f), steel, 1);
        TexturedPart(PrimitiveType.Cube, "PoliceGrille", body.transform, new Vector3(0f, 0.48f, 2.01f), new Vector3(0.92f, 0.22f, 0.05f), ProceduralTextures.GrilleMesh(), chrome, 1);
        AddHeadlightCluster(body.transform, "PoliceHead", 2.01f, 0.50f, 0.64f, true, true);
        AddHeadlightCluster(body.transform, "PoliceTail", -2.05f, 0.54f, 0.64f, false, false);

        // LED tető-fényhíd piros + kék villogóval + valódi Point Light (50% HP alatt folyamatosan villog!)
        Part(PrimitiveType.Cube, "LightbarBase", body.transform, new Vector3(0f, 1.44f, -0.14f), new Vector3(1.16f, 0.07f, 0.24f), steel, 1);
        Part(PrimitiveType.Cube, "LightbarMid", body.transform, new Vector3(0f, 1.49f, -0.14f), new Vector3(0.24f, 0.09f, 0.22f), copWhite, 0);
        var redPod = Part(PrimitiveType.Cube, "SirenRed", body.transform, new Vector3(-0.38f, 1.49f, -0.14f), new Vector3(0.42f, 0.11f, 0.22f), new Color(0.95f, 0.10f, 0.08f), 0, true);
        var bluePod = Part(PrimitiveType.Cube, "SirenBlue", body.transform, new Vector3( 0.38f, 1.49f, -0.14f), new Vector3(0.42f, 0.11f, 0.22f), new Color(0.10f, 0.45f, 1.0f), 0, true);
        var rLightGo = new GameObject("SirenLightRed");
        rLightGo.transform.SetParent(redPod.transform, false);
        rLightGo.transform.localPosition = new Vector3(0f, 0.8f, 0f);
        var rl = rLightGo.AddComponent<Light>();
        rl.type = LightType.Point; rl.color = new Color(1f, 0.12f, 0.08f); rl.range = 15f; rl.intensity = 0f;
        var bLightGo = new GameObject("SirenLightBlue");
        bLightGo.transform.SetParent(bluePod.transform, false);
        bLightGo.transform.localPosition = new Vector3(0f, 0.8f, 0f);
        var bl = bLightGo.AddComponent<Light>();
        bl.type = LightType.Point; bl.color = new Color(0.12f, 0.48f, 1f); bl.range = 15f; bl.intensity = 0f;

        var siren = model.AddComponent<PoliceSiren>();
        siren.beaconRed = redPod.GetComponent<Renderer>();
        siren.beaconBlue = bluePod.GetComponent<Renderer>();
        siren.lightRed = rl;
        siren.lightBlue = bl;

        var gSh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
        var hr = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hr.name = "SirenHaloRed";
        hr.transform.SetParent(redPod.transform, false);
        hr.transform.localScale = new Vector3(1.5f, 3.0f, 2.2f);
        Object.DestroyImmediate(hr.GetComponent<Collider>());
        hr.GetComponent<MeshRenderer>().sharedMaterial = new Material(gSh) { color = new Color(1f, 0.14f, 0.10f, 0.46f) };
        hr.SetActive(false);
        var hb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hb.name = "SirenHaloBlue";
        hb.transform.SetParent(bluePod.transform, false);
        hb.transform.localScale = new Vector3(1.5f, 3.0f, 2.2f);
        Object.DestroyImmediate(hb.GetComponent<Collider>());
        hb.GetComponent<MeshRenderer>().sharedMaterial = new Material(gSh) { color = new Color(0.14f, 0.56f, 1f, 0.46f) };
        hb.SetActive(false);
        siren.haloRed = hr;
        siren.haloBlue = hb;

        var hlAnchor = new GameObject("HeadlightAnchor").transform;
        hlAnchor.SetParent(model.transform, false);
        hlAnchor.localPosition = new Vector3(0f, 0.50f, 2.04f);

        CreateWheelNode(model.transform, "wheel-front-left", new Vector3(-0.88f, 0.38f, 1.34f), 0.76f, chrome);
        CreateWheelNode(model.transform, "wheel-front-right", new Vector3(0.88f, 0.38f, 1.34f), 0.76f, chrome);
        CreateWheelNode(model.transform, "wheel-back-left", new Vector3(-0.88f, 0.38f, -1.34f), 0.76f, chrome);
        CreateWheelNode(model.transform, "wheel-back-right", new Vector3(0.88f, 0.38f, -1.34f), 0.76f, chrome);
        return model;
    }

    // Stilizált bikinis strandruhás utas (Lowrider) — csak vizuális elem, ütköződoboz nélkül
    public static GameObject BuildBeachPassenger(Transform parent, Vector3 pos, Color bikiniCol, Color hairCol, int idx)
    {
        var root = new GameObject("LowriderPassenger_" + idx);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = pos;
        root.transform.localScale = Vector3.one * 0.80f;

        Color skin = idx == 1 ? new Color(0.96f, 0.80f, 0.66f) : new Color(0.84f, 0.62f, 0.44f);
        Color dark = new Color(0.06f, 0.06f, 0.08f);

        // Alsó test & lábak
        Part(PrimitiveType.Cube, "Hips", root.transform, new Vector3(0f, 0.0f, 0f), new Vector3(0.28f, 0.14f, 0.20f), bikiniCol, 0);
        Part(PrimitiveType.Capsule, "LegL", root.transform, new Vector3(-0.09f, -0.06f, 0.18f), new Vector3(0.10f, 0.18f, 0.10f), skin, 0).transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
        Part(PrimitiveType.Capsule, "LegR", root.transform, new Vector3( 0.09f, -0.06f, 0.18f), new Vector3(0.10f, 0.18f, 0.10f), skin, 0).transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
        // Derék & bikini felsőrész
        Part(PrimitiveType.Cube, "Midriff", root.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.24f, 0.16f, 0.16f), skin, 0);
        Part(PrimitiveType.Cube, "TopBand", root.transform, new Vector3(0f, 0.28f, 0.01f), new Vector3(0.28f, 0.11f, 0.19f), bikiniCol, 0);
        Part(PrimitiveType.Cube, "Shoulders", root.transform, new Vector3(0f, 0.36f, 0f), new Vector3(0.30f, 0.08f, 0.16f), skin, 0);
        // Karok
        Part(PrimitiveType.Capsule, "ArmL", root.transform, new Vector3(-0.19f, 0.26f, 0.06f), new Vector3(0.08f, 0.16f, 0.08f), skin, 0).transform.localRotation = Quaternion.Euler(26f, 0f, 18f);
        Part(PrimitiveType.Capsule, "ArmR", root.transform, new Vector3( 0.19f, 0.26f, 0.06f), new Vector3(0.08f, 0.16f, 0.08f), skin, 0).transform.localRotation = Quaternion.Euler(26f, 0f, -18f);
        // Fej, hosszú haj & napszemüveg
        var head = new GameObject("Head").transform;
        head.SetParent(root.transform, false);
        head.localPosition = new Vector3(0f, 0.54f, 0.01f);
        Part(PrimitiveType.Sphere, "Skull", head, Vector3.zero, new Vector3(0.24f, 0.26f, 0.22f), skin, 0);
        Part(PrimitiveType.Sphere, "HairTop", head, new Vector3(0f, 0.06f, -0.02f), new Vector3(0.27f, 0.21f, 0.25f), hairCol, 0);
        Part(PrimitiveType.Cube, "HairBack", head, new Vector3(0f, -0.10f, -0.11f), new Vector3(0.26f, 0.34f, 0.08f), hairCol, 0);
        Part(PrimitiveType.Cube, "Shades", head, new Vector3(0f, 0.02f, 0.105f), new Vector3(0.20f, 0.06f, 0.04f), dark, 1);
        return root;
    }

    // Lábbal hajtott járóka láb-animáció csuklópontjai
    public static void BuildWalkerLegs(Transform driverRoot, Color suitColor)
    {
        Color shoeCol = new Color(0.14f, 0.16f, 0.20f);
        var ctrl = driverRoot.gameObject.AddComponent<BabyWalkerLegs>();
        for (int i = 0; i < 2; i++)
        {
            float sx = i == 0 ? -0.11f : 0.11f;
            var piv = new GameObject(i == 0 ? "WalkerLegPivotL" : "WalkerLegPivotR").transform;
            piv.SetParent(driverRoot, false);
            piv.localPosition = new Vector3(sx, -0.02f, 0.04f);
            Part(PrimitiveType.Capsule, "LegMesh", piv, new Vector3(0f, -0.15f, 0.02f), new Vector3(0.13f, 0.15f, 0.13f), suitColor, 0);
            Part(PrimitiveType.Cube, "Shoe", piv, new Vector3(0f, -0.29f, 0.07f), new Vector3(0.13f, 0.08f, 0.20f), shoeCol, 0);
            if (i == 0) ctrl.legL = piv; else ctrl.legR = piv;
        }
    }

    public static GameObject BuildRobinPassenger(Transform parent, Vector3 seatLocalPos, float scale = 0.82f)
    {
        var root = new GameObject("RobinPassenger");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = seatLocalPos;
        root.transform.localScale = Vector3.one * scale;

        Color red = new Color(0.84f, 0.11f, 0.10f);
        Color green = new Color(0.12f, 0.60f, 0.22f);
        Color yellow = new Color(0.98f, 0.82f, 0.12f);
        Color black = new Color(0.05f, 0.05f, 0.07f);
        Color skin = new Color(0.94f, 0.76f, 0.62f);
        Color steel = new Color(0.76f, 0.80f, 0.86f);

        // Törzs, zöld ujjak/kesztyű, sárga öv és hátraomló köpeny
        Part(PrimitiveType.Cube, "RobinTorso", root.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.36f, 0.38f, 0.22f), red, 0);
        Part(PrimitiveType.Cube, "RobinBelt", root.transform, new Vector3(0f, 0.02f, 0.01f), new Vector3(0.37f, 0.07f, 0.23f), yellow, 0);
        Part(PrimitiveType.Cube, "RobinLogo", root.transform, new Vector3(0.08f, 0.26f, 0.115f), new Vector3(0.08f, 0.08f, 0.02f), yellow, 0);
        Part(PrimitiveType.Cube, "RobinCollar", root.transform, new Vector3(0f, 0.38f, 0f), new Vector3(0.22f, 0.06f, 0.20f), green, 0);
        var cape = Part(PrimitiveType.Cube, "RobinCape", root.transform, new Vector3(0f, 0.16f, -0.15f), new Vector3(0.42f, 0.46f, 0.04f), yellow, 2);
        cape.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);

        // Karok (jobb kézben a horogpisztollyal!)
        var armL = Part(PrimitiveType.Capsule, "RobinArmL", root.transform, new Vector3(-0.21f, 0.24f, 0.16f), new Vector3(0.10f, 0.19f, 0.10f), green, 0);
        armL.transform.localRotation = Quaternion.Euler(55f, 12f, 0f);
        var armR = Part(PrimitiveType.Capsule, "RobinArmR", root.transform, new Vector3(0.21f, 0.30f, 0.18f), new Vector3(0.10f, 0.20f, 0.10f), green, 0);
        armR.transform.localRotation = Quaternion.Euler(86f, -6f, 0f);

        // Horogpisztoly a jobb kézben
        var gun = new GameObject("GrappleGun").transform;
        gun.SetParent(root.transform, false);
        gun.localPosition = new Vector3(0.22f, 0.34f, 0.36f);
        Part(PrimitiveType.Cube, "GunGrip", gun, new Vector3(0f, -0.06f, -0.02f), new Vector3(0.055f, 0.12f, 0.07f), black, 1);
        Part(PrimitiveType.Cube, "GunBody", gun, new Vector3(0f, 0.01f, 0.06f), new Vector3(0.065f, 0.075f, 0.22f), new Color(0.22f, 0.24f, 0.28f), 1);
        var barrel = Part(PrimitiveType.Cylinder, "GunBarrel", gun, new Vector3(0f, 0.02f, 0.20f), new Vector3(0.036f, 0.09f, 0.036f), steel, 1);
        barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var tip = new GameObject("GrappleTip").transform;
        tip.SetParent(gun, false);
        tip.localPosition = new Vector3(0f, 0.02f, 0.30f);
        Part(PrimitiveType.Cube, "HookProngL", tip, new Vector3(-0.03f, 0f, 0f), new Vector3(0.02f, 0.02f, 0.07f), yellow, 1).transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
        Part(PrimitiveType.Cube, "HookProngR", tip, new Vector3(0.03f, 0f, 0f), new Vector3(0.02f, 0.02f, 0.07f), yellow, 1).transform.localRotation = Quaternion.Euler(0f, -35f, 0f);

        // Fej + fekete dominó maszk + sötét haj
        var head = new GameObject("RobinHead").transform;
        head.SetParent(root.transform, false);
        head.localPosition = new Vector3(0f, 0.54f, 0.02f);
        Part(PrimitiveType.Sphere, "Skull", head, Vector3.zero, new Vector3(0.25f, 0.27f, 0.23f), skin, 0);
        Part(PrimitiveType.Cube, "DominoMask", head, new Vector3(0f, 0.02f, 0.105f), new Vector3(0.21f, 0.068f, 0.045f), black, 1);
        Part(PrimitiveType.Sphere, "Hair", head, new Vector3(0f, 0.095f, -0.02f), new Vector3(0.265f, 0.16f, 0.24f), black, 0);
        return root;
    }

    public static GameObject BuildFortniteJumper(int variantIdx)
    {
        Color[] outfits =
        {
            new Color(0.16f, 0.58f, 0.96f),
            new Color(0.95f, 0.42f, 0.10f),
            new Color(0.62f, 0.24f, 0.90f),
            new Color(0.18f, 0.80f, 0.44f),
            new Color(0.95f, 0.22f, 0.52f),
        };
        Color suit = outfits[Mathf.Abs(variantIdx) % outfits.Length];
        Color gliderCol = outfits[Mathf.Abs(variantIdx + 2) % outfits.Length];
        Color dark = new Color(0.12f, 0.13f, 0.16f);
        Color skin = new Color(0.94f, 0.77f, 0.64f);

        // Buszhoz képest kicsi, méretarányos (~0.46m magas) Fortnite ejtőernyős karakter
        var root = new GameObject("FortniteJumper_" + variantIdx);
        Part(PrimitiveType.Cube, "Torso", root.transform, new Vector3(0f, 0.06f, 0f), new Vector3(0.18f, 0.22f, 0.11f), suit, 0);
        Part(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.15f, 0.15f, 0.15f), skin, 0);
        Part(PrimitiveType.Sphere, "Cap", root.transform, new Vector3(0f, 0.29f, -0.01f), new Vector3(0.16f, 0.09f, 0.16f), dark, 0);
        Part(PrimitiveType.Capsule, "LegL", root.transform, new Vector3(-0.06f, -0.14f, 0f), new Vector3(0.07f, 0.13f, 0.07f), dark, 0).transform.localRotation = Quaternion.Euler(14f, 0f, -12f);
        Part(PrimitiveType.Capsule, "LegR", root.transform, new Vector3(0.06f, -0.14f, 0f), new Vector3(0.07f, 0.13f, 0.07f), dark, 0).transform.localRotation = Quaternion.Euler(-14f, 0f, 12f);
        Part(PrimitiveType.Capsule, "ArmL", root.transform, new Vector3(-0.14f, 0.14f, 0f), new Vector3(0.06f, 0.12f, 0.06f), suit, 0).transform.localRotation = Quaternion.Euler(0f, 0f, 145f);
        Part(PrimitiveType.Capsule, "ArmR", root.transform, new Vector3(0.14f, 0.14f, 0f), new Vector3(0.06f, 0.12f, 0.06f), suit, 0).transform.localRotation = Quaternion.Euler(0f, 0f, -145f);

        // Mini V-szárnyú Fortnite glider (kezdéskor rejtve, ugrás után 0.28s múlva kinyílik!)
        var glider = new GameObject("Glider").transform;
        glider.SetParent(root.transform, false);
        glider.localPosition = new Vector3(0f, 0.44f, 0f);
        Part(PrimitiveType.Cube, "GliderCenter", glider, new Vector3(0f, 0.12f, 0f), new Vector3(0.32f, 0.04f, 0.30f), gliderCol, 0);
        Part(PrimitiveType.Cube, "GliderWingL", glider, new Vector3(-0.28f, 0.08f, -0.02f), new Vector3(0.34f, 0.035f, 0.24f), gliderCol, 0).transform.localRotation = Quaternion.Euler(0f, 12f, 16f);
        Part(PrimitiveType.Cube, "GliderWingR", glider, new Vector3(0.28f, 0.08f, -0.02f), new Vector3(0.34f, 0.035f, 0.24f), gliderCol, 0).transform.localRotation = Quaternion.Euler(0f, -12f, -16f);
        Part(PrimitiveType.Cylinder, "StrutL", glider, new Vector3(-0.11f, -0.06f, 0f), new Vector3(0.02f, 0.18f, 0.02f), dark, 1);
        Part(PrimitiveType.Cylinder, "StrutR", glider, new Vector3(0.11f, -0.06f, 0f), new Vector3(0.02f, 0.18f, 0.02f), dark, 1);
        glider.gameObject.SetActive(false);
        return root;
    }

    // Szellemirtók Ecto-1 (1959 Cadillac Miller-Meteor): fehér hosszú karosszéria, piros farokuszonyok,
    // króm tetőcsomagtartó műszerekkel és kék/piros fényhíddal, No-Ghost logó az ajtókon!
    static GameObject BuildEcto1(CarStyle s, out Bounds bodyBounds)
    {
        var model = new GameObject("Model");
        bodyBounds = new Bounds(new Vector3(0f, 0.86f, -0.05f), new Vector3(2.04f, 1.72f, 5.20f));

        Color white = new Color(0.95f, 0.96f, 0.97f);
        Color red = new Color(0.88f, 0.10f, 0.08f);
        Color chrome = new Color(0.92f, 0.94f, 0.96f);
        Color glass = new Color(0.16f, 0.24f, 0.34f);
        Color dark = new Color(0.12f, 0.13f, 0.15f);
        Color blue = new Color(0.10f, 0.44f, 0.98f);
        Color yellow = new Color(0.96f, 0.82f, 0.14f);
        Color green = new Color(0.20f, 0.82f, 0.30f);

        var body = new GameObject("body");
        body.transform.SetParent(model.transform, false);

        // Hosszú Cadillac kombi/mentő karosszéria + gömbölyded orr és magas hátsó fülke
        var hullSecs = new[]
        {
            new ProceduralCarMesh.CarSection(-2.52f, 0.82f, 0.92f, 0.78f, 0.22f, 0.68f, 0.84f, 0.86f),
            new ProceduralCarMesh.CarSection(-1.60f, 0.94f, 1.00f, 0.88f, 0.20f, 0.74f, 0.92f, 0.94f),
            new ProceduralCarMesh.CarSection( 0.80f, 0.94f, 1.00f, 0.88f, 0.20f, 0.74f, 0.90f, 0.92f),
            new ProceduralCarMesh.CarSection( 2.15f, 0.90f, 0.96f, 0.82f, 0.22f, 0.68f, 0.82f, 0.84f),
            new ProceduralCarMesh.CarSection( 2.52f, 0.78f, 0.86f, 0.70f, 0.26f, 0.56f, 0.68f, 0.70f),
        };
        MeshPart(ProceduralCarMesh.BuildCarShell("EctoHull", hullSecs, 1.48f, -1.44f, 0.46f, 0.24f), "EctoHull", body.transform, white, 0, null, bodyBounds);

        // Magas fehér felső kabintető + sötétkék üvegezés körben
        Part(PrimitiveType.Cube, "EctoCabin", body.transform, new Vector3(0f, 1.24f, -0.68f), new Vector3(1.76f, 0.68f, 3.30f), white, 0);
        Part(PrimitiveType.Cube, "EctoRoofCap", body.transform, new Vector3(0f, 1.60f, -0.68f), new Vector3(1.70f, 0.12f, 3.22f), white, 0);
        Part(PrimitiveType.Cube, "EctoWindshield", body.transform, new Vector3(0f, 1.26f, 0.99f), new Vector3(1.62f, 0.52f, 0.08f), glass, 1).transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
        Part(PrimitiveType.Cube, "EctoRearGlass", body.transform, new Vector3(0f, 1.26f, -2.35f), new Vector3(1.56f, 0.48f, 0.06f), glass, 1);

        // Ikonikus hatalmas 1959-es piros farokuszonyok + oldalsó piros díszcsík + króm lökhárítók
        foreach (float sx in new[] { -1f, 1f })
        {
            Part(PrimitiveType.Cube, "EctoSideGlass", body.transform, new Vector3(sx * 0.89f, 1.26f, -0.68f), new Vector3(0.05f, 0.48f, 3.00f), glass, 1);
            var fin = Part(PrimitiveType.Cube, "EctoTailFin", body.transform, new Vector3(sx * 0.92f, 1.02f, -2.02f), new Vector3(0.11f, 0.44f, 1.28f), red, 0);
            fin.transform.localRotation = Quaternion.Euler(14f, 0f, -sx * 10f);
            Strip(body.transform, new Vector3(sx * 0.99f, 0.68f, 2.24f), new Vector3(sx * 0.99f, 0.68f, -2.42f), 0.065f, red);
            Part(PrimitiveType.Sphere, "EctoTailLight", body.transform, new Vector3(sx * 0.86f, 0.72f, -2.52f), new Vector3(0.18f, 0.28f, 0.14f), red, 0, true);
            // Króm lökhárító "lövedék" kúpok elöl
            Part(PrimitiveType.Sphere, "EctoBulletF", body.transform, new Vector3(sx * 0.60f, 0.36f, 2.66f), new Vector3(0.20f, 0.22f, 0.30f), chrome, 1);
            // Szellemirtók No-Ghost logó az első ajtókon!
            var logo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            logo.name = "GhostbustersLogoDoor";
            Object.DestroyImmediate(logo.GetComponent<Collider>());
            logo.transform.SetParent(body.transform, false);
            logo.transform.localPosition = new Vector3(sx * 1.02f, 0.66f, 0.12f);
            logo.transform.localRotation = Quaternion.Euler(0f, sx > 0 ? -90f : 90f, 0f);
            logo.transform.localScale = Vector3.one * 0.56f;
            var lMat = new Material(Shader.Find("Sprites/Default") ?? CarModels.CarShader) { mainTexture = ProceduralTextures.GhostbustersLogo() };
            logo.GetComponent<MeshRenderer>().sharedMaterial = lMat;
        }
        // Hátsó No-Ghost logó
        var backLogo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        backLogo.name = "GhostbustersLogoBack";
        Object.DestroyImmediate(backLogo.GetComponent<Collider>());
        backLogo.transform.SetParent(body.transform, false);
        backLogo.transform.localPosition = new Vector3(0f, 0.70f, -2.55f);
        backLogo.transform.localRotation = Quaternion.identity;
        backLogo.transform.localScale = Vector3.one * 0.44f;
        backLogo.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Sprites/Default") ?? CarModels.CarShader) { mainTexture = ProceduralTextures.GhostbustersLogo() };

        // Króm lökhárítók, hűtőrács & iker kerek fényszórók
        Part(PrimitiveType.Cube, "EctoBumperF", body.transform, new Vector3(0f, 0.34f, 2.58f), new Vector3(1.94f, 0.24f, 0.20f), chrome, 1);
        Part(PrimitiveType.Cube, "EctoBumperR", body.transform, new Vector3(0f, 0.36f, -2.56f), new Vector3(1.96f, 0.24f, 0.20f), chrome, 1);
        TexturedPart(PrimitiveType.Cube, "EctoGrille", body.transform, new Vector3(0f, 0.56f, 2.52f), new Vector3(1.38f, 0.22f, 0.08f), ProceduralTextures.GrilleMesh(), chrome, 1);
        AddHeadlightCluster(body.transform, "EctoHead", 2.52f, 0.62f, 0.72f, true, true);

        // Oldalsó króm létra bal oldalon
        Strip(body.transform, new Vector3(-0.98f, 0.46f, -1.62f), new Vector3(-0.98f, 1.72f, -1.62f), 0.03f, chrome);
        Strip(body.transform, new Vector3(-0.98f, 0.46f, -1.28f), new Vector3(-0.98f, 1.72f, -1.28f), 0.03f, chrome);
        for (int r = 0; r < 5; r++)
            Strip(body.transform, new Vector3(-0.98f, 0.60f + r * 0.26f, -1.62f), new Vector3(-0.98f, 0.60f + r * 0.26f, -1.28f), 0.025f, chrome);

        // Tetőcsomagtartó: kék/piros fényhíd, proton tartályok, sárga kábel, radar parabola, zöld műszerhenger!
        Part(PrimitiveType.Cube, "EctoRackBase", body.transform, new Vector3(0f, 1.70f, -0.78f), new Vector3(1.48f, 0.08f, 2.48f), chrome, 1);
        Part(PrimitiveType.Cube, "EctoLightBarF", body.transform, new Vector3(0f, 1.80f, 0.55f), new Vector3(1.44f, 0.16f, 0.24f), blue, 0, true);
        Part(PrimitiveType.Sphere, "EctoSirenF", body.transform, new Vector3(0f, 1.80f, 0.55f), new Vector3(0.28f, 0.20f, 0.26f), Color.white, 0, true);
        Part(PrimitiveType.Cube, "EctoLightBarR", body.transform, new Vector3(0f, 1.80f, -1.96f), new Vector3(1.26f, 0.16f, 0.20f), red, 0, true);
        Part(PrimitiveType.Cylinder, "EctoTankL", body.transform, new Vector3(-0.42f, 1.88f, -0.58f), new Vector3(0.32f, 0.72f, 0.32f), dark, 1).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(PrimitiveType.Cylinder, "EctoTankR", body.transform, new Vector3( 0.42f, 1.88f, -0.58f), new Vector3(0.30f, 0.68f, 0.30f), chrome, 1).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(PrimitiveType.Cylinder, "EctoGreenCan", body.transform, new Vector3(0.02f, 1.86f, -1.26f), new Vector3(0.26f, 0.44f, 0.26f), green, 1).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Part(PrimitiveType.Cylinder, "EctoHose", body.transform, new Vector3(-0.56f, 1.84f, -1.25f), new Vector3(0.14f, 0.56f, 0.14f), yellow, 0).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(PrimitiveType.Cylinder, "EctoDish", body.transform, new Vector3(0.26f, 2.02f, -0.02f), new Vector3(0.46f, 0.05f, 0.46f), white, 1).transform.localRotation = Quaternion.Euler(65f, -20f, 0f);

        CreateWheelNode(model.transform, "wheel-front-left",  new Vector3(-0.92f, 0.38f,  1.48f), 0.76f, chrome);
        CreateWheelNode(model.transform, "wheel-front-right", new Vector3( 0.92f, 0.38f,  1.48f), 0.76f, chrome);
        CreateWheelNode(model.transform, "wheel-back-left",   new Vector3(-0.92f, 0.38f, -1.44f), 0.76f, chrome);
        CreateWheelNode(model.transform, "wheel-back-right",  new Vector3( 0.92f, 0.38f, -1.44f), 0.76f, chrome);
        return model;
    }

    // Rick & Morty: Rick űrhajója — összetákolt fém csészealj, kukákból készült hátsó hajtóművek,
    // átlátszó üvegkupola, nyitható jobb oldali ajtóval (RickDoorPivot) Morty szökéséhez!
    static GameObject BuildRickShip(CarStyle s, out Bounds bodyBounds)
    {
        var model = new GameObject("Model");
        bodyBounds = new Bounds(new Vector3(0f, 0.85f, 0f), new Vector3(3.10f, 1.70f, 3.60f));

        Color hullGrey = new Color(0.56f, 0.58f, 0.60f);
        Color patchOlive = new Color(0.46f, 0.48f, 0.38f);
        Color scrapDark = new Color(0.32f, 0.34f, 0.36f);
        Color tape = new Color(0.76f, 0.77f, 0.78f);
        Color trashCan = new Color(0.64f, 0.66f, 0.70f);
        Color cyanGlow = new Color(0.28f, 0.94f, 1.0f);
        Color seatBrown = new Color(0.34f, 0.24f, 0.16f);

        var body = new GameObject("body");
        body.transform.SetParent(model.transform, false);

        // Széles, lapos csészealj alap + fémszegély + összetákolt ragasztószalag & foltok
        Part(PrimitiveType.Cylinder, "RickSaucerBase", body.transform, new Vector3(0f, 0.50f, 0f), new Vector3(2.90f, 0.26f, 3.30f), hullGrey, 1);
        Part(PrimitiveType.Sphere, "RickSaucerBelly", body.transform, new Vector3(0f, 0.34f, 0f), new Vector3(2.65f, 0.42f, 3.00f), scrapDark, 1);
        Part(PrimitiveType.Cube, "RickPatchL", body.transform, new Vector3(-1.02f, 0.68f, 0.35f), new Vector3(0.52f, 0.14f, 0.74f), patchOlive, 2);
        Part(PrimitiveType.Cube, "RickPatchF", body.transform, new Vector3( 0.22f, 0.72f, 1.15f), new Vector3(0.84f, 0.12f, 0.44f), patchOlive, 2);
        Part(PrimitiveType.Cube, "RickDuctTape1", body.transform, new Vector3(-0.66f, 0.76f, 0.98f), new Vector3(0.18f, 0.04f, 0.62f), tape, 2).transform.localRotation = Quaternion.Euler(0f, 24f, 0f);
        Part(PrimitiveType.Cube, "RickDuctTape2", body.transform, new Vector3( 0.72f, 0.76f, -0.78f), new Vector3(0.18f, 0.04f, 0.56f), tape, 2).transform.localRotation = Quaternion.Euler(0f, -32f, 0f);

        // Műszerfal és belső ülések (bal: sofőr, jobb: Morty)
        Part(PrimitiveType.Cube, "RickConsole", body.transform, new Vector3(0f, 0.82f, 0.72f), new Vector3(1.56f, 0.24f, 0.36f), scrapDark, 1);
        foreach (float sx in new[] { -0.44f, 0.44f })
        {
            Part(PrimitiveType.Cube, "RickSeat", body.transform, new Vector3(sx, 0.66f, -0.05f), new Vector3(0.56f, 0.16f, 0.58f), seatBrown, 2);
            Part(PrimitiveType.Cube, "RickSeatBack", body.transform, new Vector3(sx, 0.94f, -0.32f), new Vector3(0.54f, 0.48f, 0.12f), seatBrown, 2);
        }

        // Két ikonikus szemeteskuka-sugárhajtómű hátul két oldalt, világító cián fúvókával!
        foreach (float sx in new[] { -1.16f, 1.16f })
        {
            Part(PrimitiveType.Cylinder, "RickTrashThruster", body.transform, new Vector3(sx, 0.76f, -1.12f), new Vector3(0.76f, 0.64f, 0.76f), trashCan, 1).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(PrimitiveType.Cylinder, "RickThrusterRib", body.transform, new Vector3(sx, 0.76f, -0.96f), new Vector3(0.82f, 0.06f, 0.82f), scrapDark, 1).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(PrimitiveType.Cylinder, "RickThrusterRib2", body.transform, new Vector3(sx, 0.76f, -1.28f), new Vector3(0.82f, 0.06f, 0.82f), scrapDark, 1).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(PrimitiveType.Cylinder, "RickPlasmaGlow", body.transform, new Vector3(sx, 0.76f, -1.78f), new Vector3(0.56f, 0.06f, 0.56f), cyanGlow, 0, true).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Első fényszórók konzolon kétoldalt
            Part(PrimitiveType.Cube, "RickLampBracket", body.transform, new Vector3(sx * 0.68f, 0.66f, 1.48f), new Vector3(0.14f, 0.14f, 0.34f), scrapDark, 1);
            Part(PrimitiveType.Sphere, "RickHeadlight", body.transform, new Vector3(sx * 0.68f, 0.68f, 1.66f), new Vector3(0.36f, 0.32f, 0.22f), new Color(1f, 0.96f, 0.72f), 0, true);
        }

        // Átlátszó üvegkupola tetőív (hogy a sofőr és Morty jól látszódjon belül!)
        var canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        canopy.name = "RickBubbleCanopy";
        Object.DestroyImmediate(canopy.GetComponent<Collider>());
        canopy.transform.SetParent(body.transform, false);
        canopy.transform.localPosition = new Vector3(0f, 0.96f, -0.02f);
        canopy.transform.localScale = new Vector3(2.05f, 1.42f, 2.25f);
        var gSh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
        canopy.GetComponent<MeshRenderer>().sharedMaterial = new Material(gSh) { color = new Color(0.58f, 0.88f, 0.98f, 0.24f) };

        // Jobb oldali nyitható ajtó (Morty menekülésekor kinyílik, majd becsukódik!)
        var doorPivot = new GameObject("RickDoorPivot").transform;
        doorPivot.SetParent(body.transform, false);
        doorPivot.localPosition = new Vector3(0.98f, 0.84f, 0.56f);
        Part(PrimitiveType.Cube, "RickRightDoorPanel", doorPivot, new Vector3(0.05f, 0.0f, -0.52f), new Vector3(0.10f, 0.54f, 1.04f), hullGrey, 1);
        Part(PrimitiveType.Cube, "RickDoorGlass", doorPivot, new Vector3(0.06f, 0.28f, -0.52f), new Vector3(0.06f, 0.30f, 0.90f), new Color(0.58f, 0.88f, 0.98f), 1);

        // Alsó lebegő támasztógörgők (jól arányosak, a csészealj alján)
        CreateWheelNode(model.transform, "wheel-front-left",  new Vector3(-1.02f, 0.34f,  1.05f), 0.68f, scrapDark);
        CreateWheelNode(model.transform, "wheel-front-right", new Vector3( 1.02f, 0.34f,  1.05f), 0.68f, scrapDark);
        CreateWheelNode(model.transform, "wheel-back-left",   new Vector3(-1.02f, 0.34f, -1.05f), 0.68f, scrapDark);
        CreateWheelNode(model.transform, "wheel-back-right",  new Vector3( 1.02f, 0.34f, -1.05f), 0.68f, scrapDark);
        return model;
    }

    // Morty Smith az anyósülésen (sárga póló, kék farmer, barna göndör haj, portálpisztoly a kezében!)
    public static GameObject BuildMortyPassenger(Transform parent, Vector3 localPos, float scale)
    {
        Color shirtYellow = new Color(0.98f, 0.90f, 0.20f);
        Color jeansBlue = new Color(0.18f, 0.38f, 0.72f);
        Color skin = new Color(0.95f, 0.80f, 0.66f);
        Color hairBrown = new Color(0.42f, 0.24f, 0.12f);
        Color white = Color.white;
        Color black = new Color(0.06f, 0.06f, 0.08f);
        Color portalGreen = new Color(0.32f, 1.0f, 0.22f);

        var root = new GameObject("MortyPassenger");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localPos;
        root.transform.localScale = Vector3.one * scale;

        Part(PrimitiveType.Cube, "MortyTorso", root.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.34f, 0.38f, 0.20f), shirtYellow, 2);
        Part(PrimitiveType.Capsule, "MortyLegL", root.transform, new Vector3(-0.09f, 0.02f, 0.18f), new Vector3(0.13f, 0.20f, 0.13f), jeansBlue, 2).transform.localRotation = Quaternion.Euler(84f, 0f, 0f);
        Part(PrimitiveType.Capsule, "MortyLegR", root.transform, new Vector3( 0.09f, 0.02f, 0.18f), new Vector3(0.13f, 0.20f, 0.13f), jeansBlue, 2).transform.localRotation = Quaternion.Euler(84f, 0f, 0f);
        Part(PrimitiveType.Capsule, "MortyArmL", root.transform, new Vector3(-0.22f, 0.22f, 0.12f), new Vector3(0.10f, 0.18f, 0.10f), shirtYellow, 2).transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
        Part(PrimitiveType.Capsule, "MortyArmR", root.transform, new Vector3( 0.22f, 0.26f, 0.18f), new Vector3(0.10f, 0.18f, 0.10f), shirtYellow, 2).transform.localRotation = Quaternion.Euler(86f, 22f, 0f);

        // Rick portálpisztolya a jobb kezében (világító zöld csúccsal!)
        var gun = new GameObject("PortalGun").transform;
        gun.SetParent(root.transform, false);
        gun.localPosition = new Vector3(0.28f, 0.30f, 0.34f);
        gun.localRotation = Quaternion.Euler(0f, 38f, 0f);
        Part(PrimitiveType.Cube, "PGunBody", gun, Vector3.zero, new Vector3(0.08f, 0.10f, 0.22f), white, 0);
        Part(PrimitiveType.Cylinder, "PGunBulb", gun, new Vector3(0f, 0.08f, 0.02f), new Vector3(0.07f, 0.06f, 0.07f), portalGreen, 0, true);
        var tip = new GameObject("PortalGunTip").transform;
        tip.SetParent(gun, false);
        tip.localPosition = new Vector3(0f, 0.01f, 0.14f);
        Part(PrimitiveType.Sphere, "PGunGlow", tip, Vector3.zero, Vector3.one * 0.06f, portalGreen, 0, true);

        // Kerek fej, nagy fehér szemek, barna göndör haj
        var head = new GameObject("MortyHead").transform;
        head.SetParent(root.transform, false);
        head.localPosition = new Vector3(0f, 0.50f, 0.02f);
        Part(PrimitiveType.Sphere, "MortySkull", head, Vector3.zero, new Vector3(0.30f, 0.32f, 0.28f), skin, 0);
        Part(PrimitiveType.Sphere, "MortyHair", head, new Vector3(0f, 0.09f, -0.02f), new Vector3(0.34f, 0.20f, 0.30f), hairBrown, 2);
        foreach (float sx in new[] { -0.065f, 0.065f })
        {
            Part(PrimitiveType.Sphere, "MortyEyeW", head, new Vector3(sx, 0.02f, 0.13f), new Vector3(0.085f, 0.085f, 0.04f), white, 0);
            Part(PrimitiveType.Sphere, "MortyPupil", head, new Vector3(sx, 0.02f, 0.15f), new Vector3(0.026f, 0.026f, 0.02f), black, 0);
        }
        return root;
    }

    static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Color color, int finish, bool emissive = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());

        var mr = go.GetComponent<MeshRenderer>();
        Material mat;
        if (emissive)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? CarModels.CarShader);
            mat.color = color;
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, color);
        }
        else
        {
            mat = new Material(CarModels.CarShader);
            mat.SetColor(BaseColorId, color);
            mat.SetFloat(PatternId, 0f);
            mat.SetFloat(FinishId, finish);
            mat.SetFloat(UseMaskId, 0f);
            mat.SetFloat(OutlineId, 0f);
            if (mat.HasProperty(MetallicId)) mat.SetFloat(MetallicId, finish == 1 ? 0.85f : 0.1f);
            if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, finish == 2 ? 0.22f : 0.78f);
            if (name.Contains("Fin") || name.Contains("Antler") || name.Contains("Wing") || name.Contains("Spike"))
            {
                if (mat.HasProperty(RimPowerId)) mat.SetFloat(RimPowerId, 2.2f);
                if (mat.HasProperty(RimIntId)) mat.SetFloat(RimIntId, 1.35f);
            }
            if (name.Contains("Pipe") || name.Contains("Afterburner") || name.Contains("BullBar"))
            {
                if (mat.HasProperty(RoughMapId)) mat.SetTexture(RoughMapId, ProceduralTextures.RustChromeRoughness());
                if (mat.HasProperty(UseRoughSplitId)) mat.SetFloat(UseRoughSplitId, 1f);
            }
        }
        mr.sharedMaterial = mat;
        return go;
    }
}
