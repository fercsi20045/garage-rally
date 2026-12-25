using UnityEngine;

// Stilizált 3D rallycross pilóta karakter:
// - Megjelenik a Garázsban/Főmenüben az autó mellett állva (mint a Rallycross Legendsben)
// - És az autó belsejében ülve, mozgó kormánnyal és a felhasználó feltöltött arcképével!
public static class DriverRig
{
    static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
    static readonly int MainTex = Shader.PropertyToID("_MainTex");
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int OutlineW = Shader.PropertyToID("_OutlineWidth");

    static Shader propShader;
    static Shader PropShader
    {
        get
        {
            if (propShader == null) propShader = Shader.Find("RallyGame/RallyStylizedProp");
            if (propShader == null) propShader = Resources.Load<Material>("ShaderRefs/StylizedPropMat")?.shader;
            if (propShader == null) propShader = Shader.Find("Universal Render Pipeline/Lit");
            if (propShader == null) propShader = Shader.Find("Standard");
            return propShader;
        }
    }

    public static GameObject BuildStanding(Transform parent, CarStyle style)
    {
        var av = DriverAvatars.Get(style.avatar);
        var root = new GameObject("StandingDriver");
        root.transform.SetParent(parent, false);

        Color suit = style.suitColor.a > 0.05f ? style.suitColor : av.suitColor;
        Color accent = av.suitAccent;
        Color dark = new Color(0.11f, 0.12f, 0.14f);

        // Cipők & Nadrág
        Part(PrimitiveType.Cube, "BootL", root.transform, new Vector3(-0.11f, 0.06f, 0.04f), new Vector3(0.12f, 0.12f, 0.24f), dark);
        Part(PrimitiveType.Cube, "BootR", root.transform, new Vector3(0.11f, 0.06f, 0.04f), new Vector3(0.12f, 0.12f, 0.24f), dark);
        Part(PrimitiveType.Capsule, "LegL", root.transform, new Vector3(-0.11f, 0.48f, 0f), new Vector3(0.16f, 0.40f, 0.17f), suit);
        Part(PrimitiveType.Capsule, "LegR", root.transform, new Vector3(0.11f, 0.48f, 0f), new Vector3(0.16f, 0.40f, 0.17f), suit);
        // Öv
        Part(PrimitiveType.Cube, "Belt", root.transform, new Vector3(0f, 0.87f, 0f), new Vector3(0.38f, 0.07f, 0.24f), dark);

        // Törzs & Versenyoverall csíkok
        Part(PrimitiveType.Cube, "Torso", root.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.42f, 0.50f, 0.25f), suit);
        Part(PrimitiveType.Cube, "StripeL", root.transform, new Vector3(-0.11f, 1.16f, 0.005f), new Vector3(0.06f, 0.48f, 0.26f), accent);
        Part(PrimitiveType.Cube, "StripeR", root.transform, new Vector3(0.11f, 1.16f, 0.005f), new Vector3(0.06f, 0.48f, 0.26f), accent);
        Part(PrimitiveType.Cube, "Collar", root.transform, new Vector3(0f, 1.41f, 0f), new Vector3(0.24f, 0.08f, 0.22f), dark);

        // Karok & Kesztyűk (enyhén magabiztos állás)
        var armL = Part(PrimitiveType.Capsule, "ArmL", root.transform, new Vector3(-0.27f, 1.13f, 0.02f), new Vector3(0.13f, 0.25f, 0.13f), suit);
        armL.transform.localRotation = Quaternion.Euler(4f, 0f, -10f);
        var armR = Part(PrimitiveType.Capsule, "ArmR", root.transform, new Vector3(0.27f, 1.13f, 0.02f), new Vector3(0.13f, 0.25f, 0.13f), suit);
        armR.transform.localRotation = Quaternion.Euler(4f, 0f, 10f);
        Part(PrimitiveType.Sphere, "GloveL", root.transform, new Vector3(-0.31f, 0.87f, 0.04f), new Vector3(0.12f, 0.13f, 0.12f), dark);
        Part(PrimitiveType.Sphere, "GloveR", root.transform, new Vector3(0.31f, 0.87f, 0.04f), new Vector3(0.12f, 0.13f, 0.12f), dark);

        // Fej + feltöltött arckép + egyedi kiegészítő / nyitott sisak
        var headRoot = new GameObject("Head").transform;
        headRoot.SetParent(root.transform, false);
        headRoot.localPosition = new Vector3(0f, 1.62f, 0f);
        BuildHead(headRoot, style, av, 0.40f);

        return root;
    }

    public static Transform BuildSeated(Transform parent, CarStyle style, Vector3 seatLocalPos, float driverScale = 1f, bool withCabin = true)
    {
        var av = DriverAvatars.Get(style.avatar);
        var root = new GameObject("SeatedDriver");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = seatLocalPos;
        root.transform.localScale = Vector3.one * driverScale;

        Color suit = style.suitColor.a > 0.05f ? style.suitColor : av.suitColor;
        Color accent = av.suitAccent;
        Color dark = new Color(0.11f, 0.12f, 0.14f);

        if (withCabin)
        {
            // Belső tér: műszerfal alacsonyan tartva (hogy magasabb üléspozíciónál se lógjon a szélvédő közepébe)
            float invS = 1f / Mathf.Max(0.5f, driverScale);
            float dashY = Mathf.Clamp((0.50f - seatLocalPos.y) * invS, -0.26f, 0.14f);
            Part(PrimitiveType.Cube, "CabinFloor", root.transform, new Vector3(0.30f, -0.22f, 0.05f), new Vector3(1.38f, 0.08f, 1.50f), new Color(0.08f, 0.08f, 0.10f));
            Part(PrimitiveType.Cube, "Dashboard", root.transform, new Vector3(0.30f, dashY, 0.48f), new Vector3(1.26f, 0.20f, 0.30f), new Color(0.10f, 0.11f, 0.13f));
            Part(PrimitiveType.Cube, "SeatBack", root.transform, new Vector3(0f, 0.25f, -0.14f), new Vector3(0.42f, 0.62f, 0.10f), dark);
            // Bukócső rudak (Rallycross Legends stílus: piros vagy minta színű X-merevítő hátul)
            Color cageCol = new Color(0.86f, 0.14f, 0.12f);
            var barL = Part(PrimitiveType.Cylinder, "RollBarL", root.transform, new Vector3(-0.22f, 0.36f, -0.45f), new Vector3(0.06f, 0.45f, 0.06f), cageCol);
            barL.transform.localRotation = Quaternion.Euler(20f, 0f, -38f);
            var barR = Part(PrimitiveType.Cylinder, "RollBarR", root.transform, new Vector3(0.66f, 0.36f, -0.45f), new Vector3(0.06f, 0.45f, 0.06f), cageCol);
            barR.transform.localRotation = Quaternion.Euler(20f, 0f, 38f);
            Part(PrimitiveType.Cylinder, "RollCross", root.transform, new Vector3(0.30f, 0.62f, -0.30f), new Vector3(0.055f, 0.56f, 0.055f), cageCol).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        // Törzs & Vállak (ablakon / szélvédőn át látszik)
        Part(PrimitiveType.Cube, "Torso", root.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.38f, 0.38f, 0.22f), suit);
        Part(PrimitiveType.Cube, "Stripe", root.transform, new Vector3(0f, 0.19f, 0.005f), new Vector3(0.08f, 0.36f, 0.23f), accent);
        Part(PrimitiveType.Cube, "Collar", root.transform, new Vector3(0f, 0.38f, 0f), new Vector3(0.22f, 0.07f, 0.20f), dark);

        // Karok a kormány felé
        var armL = Part(PrimitiveType.Capsule, "ArmL", root.transform, new Vector3(-0.22f, 0.24f, 0.18f), new Vector3(0.11f, 0.20f, 0.11f), suit);
        armL.transform.localRotation = Quaternion.Euler(68f, 15f, 0f);
        var armR = Part(PrimitiveType.Capsule, "ArmR", root.transform, new Vector3(0.22f, 0.24f, 0.18f), new Vector3(0.11f, 0.20f, 0.11f), suit);
        armR.transform.localRotation = Quaternion.Euler(68f, -15f, 0f);

        // Kormánykerék (CarController vagy DriverSteering forgatja)
        var wheelPivot = new GameObject("SteeringWheel").transform;
        wheelPivot.SetParent(root.transform, false);
        wheelPivot.localPosition = new Vector3(0f, 0.25f, 0.34f);
        wheelPivot.localRotation = Quaternion.Euler(22f, 0f, 0f);
        Part(PrimitiveType.Cylinder, "RimTop", wheelPivot, new Vector3(0f, 0.12f, 0f), new Vector3(0.22f, 0.025f, 0.03f), dark).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(PrimitiveType.Cube, "RimBar", wheelPivot, Vector3.zero, new Vector3(0.24f, 0.04f, 0.03f), dark);
        Part(PrimitiveType.Cube, "RimL", wheelPivot, new Vector3(-0.11f, 0f, 0f), new Vector3(0.035f, 0.24f, 0.035f), dark);
        Part(PrimitiveType.Cube, "RimR", wheelPivot, new Vector3(0.11f, 0f, 0f), new Vector3(0.035f, 0.24f, 0.035f), dark);
        Part(PrimitiveType.Cube, "RimBot", wheelPivot, new Vector3(0f, -0.11f, 0f), new Vector3(0.22f, 0.035f, 0.035f), dark);
        Part(PrimitiveType.Cube, "CenterStripe", wheelPivot, new Vector3(0f, 0.12f, 0.005f), new Vector3(0.035f, 0.045f, 0.045f), new Color(1f, 0.8f, 0.1f));

        // Fej + feltöltött arckép
        var headRoot = new GameObject("Head").transform;
        headRoot.SetParent(root.transform, false);
        headRoot.localPosition = new Vector3(0f, 0.54f, 0.02f);
        BuildHead(headRoot, style, av, 0.27f);

        return root.transform;
    }

    static void BuildHead(Transform headRoot, CarStyle style, DriverAvatars.Avatar av, float size)
    {
        float r = size;
        // Alap fej gömb (kissé lapított elöl, hogy a fényképpanel tisztán látszódjon)
        Part(PrimitiveType.Sphere, "Skull", headRoot, new Vector3(0f, 0f, -r * 0.08f), new Vector3(r * 0.96f, r * 1.06f, r * 0.84f), av.skin);

        // Elülső arckép-panel (a felhasználó feltöltött fényképéből, jól látható méretben)
        var faceQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        faceQuad.name = "FacePhoto";
        faceQuad.transform.SetParent(headRoot, false);
        faceQuad.transform.localPosition = new Vector3(0f, 0.02f, r * 0.42f);
        faceQuad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        faceQuad.transform.localScale = new Vector3(r * 0.84f, r * 0.96f, 1f);
        Object.DestroyImmediate(faceQuad.GetComponent<Collider>());
        var faceMr = faceQuad.GetComponent<MeshRenderer>();
        var faceMat = MakeFaceMat(av.Face);
        faceMr.sharedMaterial = faceMat;

        // Nyitott rallycross sisak VAGY karakteres haj / kiegészítő
        if (style.helmet)
        {
            Color hCol = style.helmetColor;
            Color hpCol = style.helmetPatternColor;
            // Sisak külső héj hátrébb tolva és magasabban, hogy elől az egész arc szabadon látszódjon
            Part(PrimitiveType.Sphere, "HelmetShell", headRoot, new Vector3(0f, r * 0.14f, -r * 0.22f), new Vector3(r * 1.20f, r * 1.16f, r * 0.98f), hCol);
            Part(PrimitiveType.Cube, "HelmetStripe", headRoot, new Vector3(0f, r * 0.48f, -r * 0.22f), new Vector3(r * 0.22f, r * 0.54f, r * 0.96f), hpCol);
            // Ellenző magasan fent, ne takarja a szemeket
            var peak = Part(PrimitiveType.Cube, "HelmetPeak", headRoot, new Vector3(0f, r * 0.58f, r * 0.28f), new Vector3(r * 0.92f, r * 0.06f, r * 0.28f), new Color(0.10f, 0.10f, 0.12f));
            peak.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
        }
        else
        {
            // Sisak nélküli egyedi kinézet — az eredeti arc teljes egészében látszik!
            switch (av.accessory)
            {
                case DriverAvatars.AccessoryType.MossCrown:
                    Part(PrimitiveType.Sphere, "MossCap", headRoot, new Vector3(0f, r * 0.44f, -r * 0.04f), new Vector3(r * 1.08f, r * 0.42f, r * 0.95f), new Color(0.32f, 0.62f, 0.14f));
                    break;
                case DriverAvatars.AccessoryType.BandanaShades:
                    Part(PrimitiveType.Cylinder, "Bandana", headRoot, new Vector3(0f, r * 0.38f, -r * 0.05f), new Vector3(r * 1.02f, r * 0.14f, r * 0.96f), Color.white);
                    break;
                case DriverAvatars.AccessoryType.WinterGoggles:
                    Part(PrimitiveType.Sphere, "WinterHood", headRoot, new Vector3(0f, r * 0.14f, -r * 0.18f), new Vector3(r * 1.18f, r * 1.18f, r * 0.98f), new Color(0.85f, 0.87f, 0.92f));
                    Part(PrimitiveType.Cube, "EarL", headRoot, new Vector3(-r * 0.45f, r * 0.62f, -r * 0.08f), new Vector3(r * 0.24f, r * 0.26f, r * 0.16f), new Color(0.22f, 0.24f, 0.28f));
                    Part(PrimitiveType.Cube, "EarR", headRoot, new Vector3(r * 0.45f, r * 0.62f, -r * 0.08f), new Vector3(r * 0.24f, r * 0.26f, r * 0.16f), new Color(0.22f, 0.24f, 0.28f));
                    break;
                default:
                    Part(PrimitiveType.Sphere, "Hair", headRoot, new Vector3(0f, r * 0.32f, -r * 0.12f), new Vector3(r * 1.02f, r * 0.66f, r * 0.94f), av.hair);
                    break;
            }
        }
    }

    static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());

        var mr = go.GetComponent<MeshRenderer>();
        var mat = new Material(PropShader);
        mat.SetColor(BaseColor, color);
        mat.color = color;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
        if (mat.HasProperty(OutlineW)) mat.SetFloat(OutlineW, 0f);
        mr.sharedMaterial = mat;
        return go;
    }

    static Material MakeFaceMat(Texture2D faceTex)
    {
        var s = Shader.Find("RallyGame/RallyFaceOval")
             ?? Resources.Load<Material>("ShaderRefs/FaceOvalMat")?.shader
             ?? Shader.Find("Universal Render Pipeline/Unlit")
             ?? Shader.Find("Unlit/Texture")
             ?? PropShader;
        var m = new Material(s);
        if (faceTex)
        {
            m.mainTexture = faceTex;
            if (m.HasProperty(BaseMap)) m.SetTexture(BaseMap, faceTex);
            if (m.HasProperty(MainTex)) m.SetTexture(MainTex, faceTex);
        }
        m.color = Color.white;
        if (m.HasProperty(BaseColor)) m.SetColor(BaseColor, Color.white);
        return m;
    }
}
