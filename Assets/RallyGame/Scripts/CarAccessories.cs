using UnityEngine;

// Egyedileg választható 3D autóalkatrészek:
// - 6 féle hátsó spoiler / tetőlégbeömlő + lámpasor
// - Első splitter, sárfogók, dupla kipufogó és fényszóró kúp (Bevásárlókocsi és Formula kivétellel!)
public static class CarAccessories
{
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int Pattern = Shader.PropertyToID("_Pattern");
    static readonly int UseMask = Shader.PropertyToID("_UseVertexMask");
    static readonly int OutlineW = Shader.PropertyToID("_OutlineWidth");
    static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    static Shader carShader;
    static Shader CarShader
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

    public static void Attach(Transform root, Transform modelRoot, Bounds bodyLocalBounds, CarStyle s, bool isKart, bool isCart = false, bool isFormula = false)
    {
        var accRoot = new GameObject("Accessories").transform;
        accRoot.SetParent(modelRoot, false);

        Vector3 min = bodyLocalBounds.min;
        Vector3 max = bodyLocalBounds.max;
        float width = bodyLocalBounds.size.x;
        float rearZ = min.z;
        float frontZ = max.z;
        float topY = max.y;
        float deckY = Mathf.Lerp(min.y, max.y, 0.62f);

        Color carbon = new Color(0.11f, 0.12f, 0.14f);
        Color spCol = s.spoilerColorMode == 1 ? s.bodyColor : (s.spoilerColorMode == 2 ? s.patternColor : carbon);

        // Formula F1 saját hátsó szárnyat kap
        if (isFormula)
        {
            float fy = 0.86f;
            float fz = -1.42f;
            Part(PrimitiveType.Cube, "F1PylonL", accRoot, new Vector3(-0.22f, 0.64f, fz), new Vector3(0.05f, 0.44f, 0.22f), carbon);
            Part(PrimitiveType.Cube, "F1PylonR", accRoot, new Vector3(0.22f, 0.64f, fz), new Vector3(0.05f, 0.44f, 0.22f), carbon);
            Part(PrimitiveType.Cube, "F1WingMain", accRoot, new Vector3(0f, fy, fz - 0.04f), new Vector3(1.16f, 0.05f, 0.30f), carbon);
            Part(PrimitiveType.Cube, "F1WingDRS", accRoot, new Vector3(0f, fy + 0.12f, fz - 0.10f), new Vector3(1.16f, 0.05f, 0.18f), spCol).transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            Part(PrimitiveType.Cube, "F1EndL", accRoot, new Vector3(-0.58f, fy + 0.02f, fz - 0.04f), new Vector3(0.04f, 0.36f, 0.38f), s.bodyColor);
            Part(PrimitiveType.Cube, "F1EndR", accRoot, new Vector3(0.58f, fy + 0.02f, fz - 0.04f), new Vector3(0.04f, 0.36f, 0.38f), s.bodyColor);
        }
        else if (!isKart && !isCart && s.spoilerStyle > 0)
        {
            float w = width * 0.86f;
            float baseZ = rearZ + 0.12f;
            string mFile = CarModels.Get(s.carModel).MeshResourceFile;
            bool highHatch = bodyLocalBounds.size.y > 0.85f && (mFile.Contains("hatchback") || mFile.Contains("suv"));
            float mountY = (s.spoilerStyle == 5) ? topY : (highHatch && s.spoilerStyle != 1 ? topY - 0.04f : deckY);

            switch (s.spoilerStyle)
            {
                case 1:
                {
                    var wing = WingPart("Ducktail", accRoot, new Vector3(0f, deckY + 0.04f, rearZ + 0.06f), w * 0.86f, 0.10f, 0.03f, spCol);
                    wing.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
                    break;
                }
                case 2:
                {
                    float py = mountY + 0.07f;
                    Part(PrimitiveType.Cube, "StrutL", accRoot, new Vector3(-w * 0.26f, py - 0.02f, baseZ), new Vector3(0.032f, 0.11f, 0.10f), carbon);
                    Part(PrimitiveType.Cube, "StrutR", accRoot, new Vector3(w * 0.26f, py - 0.02f, baseZ), new Vector3(0.032f, 0.11f, 0.10f), carbon);
                    WingPart("WingLow", accRoot, new Vector3(0f, py + 0.03f, baseZ - 0.01f), w * 0.92f, 0.12f, 0.025f, spCol);
                    WingPart("WingTop", accRoot, new Vector3(0f, py + 0.09f, baseZ - 0.03f), w * 0.95f, 0.14f, 0.028f, spCol).transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                    break;
                }
                case 3:
                {
                    float py = mountY + 0.11f;
                    Part(PrimitiveType.Cube, "PylonL", accRoot, new Vector3(-w * 0.25f, py - 0.06f, baseZ), new Vector3(0.028f, 0.16f, 0.09f), carbon);
                    Part(PrimitiveType.Cube, "PylonR", accRoot, new Vector3(w * 0.25f, py - 0.06f, baseZ), new Vector3(0.028f, 0.16f, 0.09f), carbon);
                    WingPart("MainPlane", accRoot, new Vector3(0f, py + 0.03f, baseZ - 0.02f), w * 0.96f, 0.16f, 0.028f, spCol).transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
                    Part(PrimitiveType.Cube, "EndL", accRoot, new Vector3(-w * 0.48f, py + 0.03f, baseZ - 0.02f), new Vector3(0.02f, 0.11f, 0.19f), s.patternColor);
                    Part(PrimitiveType.Cube, "EndR", accRoot, new Vector3(w * 0.48f, py + 0.03f, baseZ - 0.02f), new Vector3(0.02f, 0.11f, 0.19f), s.patternColor);
                    break;
                }
                case 4:
                {
                    float py = mountY + 0.14f;
                    Part(PrimitiveType.Cube, "PylonL", accRoot, new Vector3(-w * 0.28f, py - 0.07f, baseZ), new Vector3(0.035f, 0.19f, 0.11f), carbon);
                    Part(PrimitiveType.Cube, "PylonR", accRoot, new Vector3(w * 0.28f, py - 0.07f, baseZ), new Vector3(0.035f, 0.19f, 0.11f), carbon);
                    WingPart("LowerDeck", accRoot, new Vector3(0f, py - 0.01f, baseZ - 0.01f), w * 0.94f, 0.12f, 0.024f, carbon);
                    WingPart("UpperDeck", accRoot, new Vector3(0f, py + 0.06f, baseZ - 0.03f), w * 1.00f, 0.18f, 0.030f, spCol).transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
                    Part(PrimitiveType.Cube, "SideL", accRoot, new Vector3(-w * 0.50f, py + 0.02f, baseZ - 0.02f), new Vector3(0.024f, 0.16f, 0.22f), spCol);
                    Part(PrimitiveType.Cube, "SideR", accRoot, new Vector3(w * 0.50f, py + 0.02f, baseZ - 0.02f), new Vector3(0.024f, 0.16f, 0.22f), spCol);
                    break;
                }
                case 5:
                {
                    float rz = Mathf.Lerp(min.z, max.z, 0.42f);
                    Part(PrimitiveType.Cube, "RoofScoop", accRoot, new Vector3(0f, topY + 0.05f, rz), new Vector3(0.32f, 0.11f, 0.42f), spCol);
                    Part(PrimitiveType.Cube, "ScoopIntake", accRoot, new Vector3(0f, topY + 0.05f, rz + 0.20f), new Vector3(0.24f, 0.07f, 0.04f), carbon);
                    float fz = Mathf.Lerp(min.z, max.z, 0.72f);
                    float fy = Mathf.Lerp(min.y, max.y, 0.65f);
                    Part(PrimitiveType.Cube, "LightBar", accRoot, new Vector3(0f, fy + 0.03f, fz), new Vector3(w * 0.54f, 0.05f, 0.10f), carbon);
                    for (int l = 0; l < 4; l++)
                    {
                        float lx = Mathf.Lerp(-w * 0.20f, w * 0.20f, l / 3f);
                        var pod = Part(PrimitiveType.Cylinder, "RallyPod_" + l, accRoot, new Vector3(lx, fy + 0.09f, fz + 0.02f), new Vector3(0.11f, 0.04f, 0.11f), new Color(1f, 0.96f, 0.75f), true);
                        pod.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    }
                    Part(PrimitiveType.Cube, "RoofWing", accRoot, new Vector3(0f, mountY + 0.08f, baseZ - 0.02f), new Vector3(w * 0.96f, 0.05f, 0.20f), spCol).transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
                    break;
                }
            }
        }

        string modelId = CarModels.Get(s.carModel).file;
        bool openWheel = isKart || isCart || isFormula || modelId == "race";
        if (!openWheel && s.frontSplitter)
        {
            WingPart("FrontSplitter", accRoot, new Vector3(0f, min.y + 0.02f, frontZ - 0.01f), width * 0.86f, 0.11f, 0.028f, carbon);
        }

        if (!openWheel && s.mudFlaps)
        {
            Color flapCol = (s.spoilerColorMode == 2) ? s.patternColor : new Color(0.85f, 0.14f, 0.12f);
            float fx = width * 0.44f;
            Part(PrimitiveType.Cube, "MudFlap_RL", accRoot, new Vector3(-fx, min.y + 0.12f, rearZ + 0.16f), new Vector3(0.22f, 0.24f, 0.03f), flapCol);
            Part(PrimitiveType.Cube, "MudFlap_RR", accRoot, new Vector3(fx, min.y + 0.12f, rearZ + 0.16f), new Vector3(0.22f, 0.24f, 0.03f), flapCol);
        }

        // Kipufogók + Nitro láng pontok minden járművön (a Bevásárlókocsi alján is!)
        var exRoot = new GameObject("ExhaustAnchors").transform;
        exRoot.SetParent(accRoot, false);
        float exY = isCart ? 0.36f : (isFormula ? 0.30f : min.y + 0.11f);
        float exZ = isCart ? -1.04f : (isFormula ? -1.52f : rearZ + 0.02f);
        float exW = isCart ? 0.20f : (isFormula ? 0.14f : width * 0.22f);
        for (int e = 0; e < 2; e++)
        {
            float ex = (e == 0 ? -1f : 1f) * exW;
            var pipe = Part(PrimitiveType.Cylinder, "ExhaustPipe_" + e, exRoot, new Vector3(ex, exY, exZ), new Vector3(0.07f, 0.07f, 0.07f), new Color(0.45f, 0.48f, 0.52f));
            pipe.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var tip = new GameObject("NitroPoint_" + e).transform;
            tip.SetParent(pipe.transform, false);
            tip.localPosition = new Vector3(0f, -1.1f, 0f);
        }

        if (!isKart)
        {
            float hlZ = isCart ? 1.24f : (isFormula ? 1.72f : frontZ - 0.04f);
            float hlY = isCart ? 1.40f : Mathf.Lerp(min.y, max.y, 0.36f);
            var hlAnchor = new GameObject("HeadlightAnchor").transform;
            hlAnchor.SetParent(accRoot, false);
            hlAnchor.localPosition = new Vector3(0f, hlY, hlZ);

            var blAnchor = new GameObject("BrakelightAnchor").transform;
            blAnchor.SetParent(accRoot, false);
            blAnchor.localPosition = new Vector3(0f, Mathf.Lerp(min.y, max.y, 0.44f), rearZ + 0.02f);
        }

        if (!isKart && (!isCart || modelId != "shopping-cart" && modelId != "baby-walker" && modelId != "bathtub"))
        {
            // Versenyszám MINDEN autó motorháztetején (kivéve bevásárlókocsi, babajáróka, zuhanykád)!
            Vector3 numPos;
            Quaternion numRot = Quaternion.Euler(84f, 0f, 0f);
            float numSize = 0.46f;

            if (modelId == "batmobile") { numPos = new Vector3(0f, 0.72f, 1.46f); numSize = 0.44f; }
            else if (modelId == "lowrider") { numPos = new Vector3(0f, 0.71f, 1.28f); numSize = 0.48f; }
            else if (modelId == "hearse") { numPos = new Vector3(0f, 0.74f, 1.32f); numSize = 0.46f; }
            else if (modelId == "hunter-car") { numPos = new Vector3(0f, 0.90f, 1.80f); numSize = 0.34f; numRot = Quaternion.Euler(78f, 0f, 0f); }
            else if (modelId == "battle-bus") { numPos = new Vector3(0f, 1.15f, 1.50f); numSize = 0.48f; numRot = Quaternion.Euler(76f, 0f, 0f); }
            else if (modelId == "police-car") { numPos = new Vector3(0f, 0.80f, 1.34f); numSize = 0.48f; }
            else if (modelId == "ecto-1") { numPos = new Vector3(0f, 0.92f, 1.56f); numSize = 0.46f; }
            else if (modelId == "rick-ship") { numPos = new Vector3(0f, 0.78f, 1.24f); numSize = 0.42f; }
            else if (modelId == "race-formula") { numPos = new Vector3(0f, 0.50f, 1.12f); numSize = 0.32f; numRot = Quaternion.Euler(80f, 0f, 0f); }
            else
            {
                float hz = Mathf.Lerp(min.z, max.z, 0.76f);
                float hy = Mathf.Lerp(min.y, max.y, 0.56f) + 0.04f;
                numPos = new Vector3(0f, hy, hz);
                numSize = Mathf.Clamp(width * 0.25f, 0.36f, 0.48f);
            }
            AddNumberPlate(accRoot, s.number.ToString(), numPos, numRot, numSize);
        }

        if (!isKart && !isCart && !isFormula)
        {
            // Valósághű visszapillantó tükrök két oldalon + lökhárítóba simuló rendszámok
            float mirY = Mathf.Lerp(min.y, max.y, 0.57f);
            float mirZ = Mathf.Lerp(min.z, max.z, 0.55f);
            foreach (float sx in new[] { -1f, 1f })
            {
                Part(PrimitiveType.Cube, "MirrorArm", accRoot, new Vector3(sx * (width * 0.42f), mirY, mirZ), new Vector3(0.08f, 0.032f, 0.045f), carbon);
                Part(PrimitiveType.Cube, "MirrorCap", accRoot, new Vector3(sx * (width * 0.47f), mirY + 0.015f, mirZ - 0.015f), new Vector3(0.11f, 0.068f, 0.075f), s.bodyColor);
            }
            Part(PrimitiveType.Cube, "PlateF", accRoot, new Vector3(0f, min.y + 0.20f, frontZ - 0.025f), new Vector3(0.38f, 0.085f, 0.025f), new Color(0.88f, 0.89f, 0.91f));
            Part(PrimitiveType.Cube, "PlateR", accRoot, new Vector3(0f, min.y + 0.22f, rearZ + 0.025f), new Vector3(0.38f, 0.085f, 0.025f), new Color(0.88f, 0.89f, 0.91f));
        }
    }

    static void AddNumberPlate(Transform parent, string num, Vector3 pos, Quaternion rot, float size)
    {
        var bg = Part(PrimitiveType.Quad, "NumberBg", parent, pos, new Vector3(size, size * 0.85f, 1f), Color.white);
        bg.transform.localRotation = rot;
        var go = new GameObject("Number");
        go.transform.SetParent(bg.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, -0.01f);
        var tm = go.AddComponent<TextMesh>();
        tm.text = num;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.characterSize = 0.25f;
        tm.fontSize = 48;
        tm.fontStyle = FontStyle.Bold;
        tm.color = new Color(0.08f, 0.08f, 0.10f);
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null)
        {
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }
    }

    static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Color color, bool emissive = false)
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
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? CarShader);
            mat.color = color;
            if (mat.HasProperty(BaseColor)) mat.SetColor(BaseColor, color);
            if (mat.HasProperty(EmissionColor)) mat.SetColor(EmissionColor, color * 2f);
        }
        else
        {
            mat = new Material(CarShader);
            mat.SetColor(BaseColor, color);
            mat.SetFloat(Pattern, 0f);
            mat.SetFloat(UseMask, 0f);
            mat.SetFloat(OutlineW, 0f);
        }
        mr.sharedMaterial = mat;
        return go;
    }

    static GameObject WingPart(string name, Transform parent, Vector3 pos, float span, float chord, float thick, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.AddComponent<MeshFilter>().sharedMesh = ProceduralCarMesh.BuildBeveledAeroWing(name + "Mesh", span, chord, thick, chord * 0.25f, 0.84f);
        var mr = go.AddComponent<MeshRenderer>();
        var mat = new Material(CarShader);
        mat.SetColor(BaseColor, color);
        mat.SetFloat(Pattern, 0f);
        mat.SetFloat(UseMask, 0f);
        mat.SetFloat(OutlineW, 0f);
        mr.sharedMaterial = mat;
        return go;
    }
}
