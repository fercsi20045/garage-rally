using System.Collections.Generic;
using UnityEngine;

// Rick és Morty – Multiverzum (Track_12) dinamikus légkör-, fény-, animáció- és HUD-kezelője.
public class RickMortyMultiverse : MonoBehaviour
{
    public Transform[] zoneCenters;
    public Transform[] floatingItems;
    public string[] zoneNames;
    public Transform sunGlowOrb;

    struct ZoneMood
    {
        public Color sky;
        public Color fog;
        public Color ambient;
        public Color sunCol;
        public float sunIntensity;
        public float fogStart;
        public float fogEnd;
        public Color badgeCol;
    }

    static readonly ZoneMood[] Moods =
    {
        // 0: Rickék háza (Suburban sunny blue)
        new ZoneMood { sky = new Color(0.46f, 0.76f, 0.98f), fog = new Color(0.66f, 0.84f, 0.98f), ambient = new Color(0.64f, 0.70f, 0.76f), sunCol = new Color(1.0f, 0.96f, 0.86f), sunIntensity = 1.70f, fogStart = 280f, fogEnd = 1050f, badgeCol = new Color(0.45f, 1.0f, 0.32f) },
        // 1: Froopyland (Pastel rainbow cyan)
        new ZoneMood { sky = new Color(0.48f, 0.88f, 0.97f), fog = new Color(0.66f, 0.94f, 0.98f), ambient = new Color(0.68f, 0.80f, 0.74f), sunCol = new Color(1.0f, 0.98f, 0.90f), sunIntensity = 1.85f, fogStart = 280f, fogEnd = 1100f, badgeCol = new Color(1.0f, 0.48f, 0.80f) },
        // 2: Microverse (Chartreuse alien lime-yellow)
        new ZoneMood { sky = new Color(0.86f, 0.90f, 0.38f), fog = new Color(0.84f, 0.89f, 0.46f), ambient = new Color(0.70f, 0.74f, 0.44f), sunCol = new Color(0.96f, 1.0f, 0.62f), sunIntensity = 1.75f, fogStart = 240f, fogEnd = 980f, badgeCol = new Color(0.76f, 1.0f, 0.24f) },
        // 3: Citadel of Ricks (Amber space dome + teal city neon)
        new ZoneMood { sky = new Color(0.56f, 0.36f, 0.18f), fog = new Color(0.54f, 0.40f, 0.24f), ambient = new Color(0.46f, 0.58f, 0.62f), sunCol = new Color(1.0f, 0.86f, 0.56f), sunIntensity = 1.75f, fogStart = 260f, fogEnd = 1120f, badgeCol = new Color(0.24f, 0.94f, 1.0f) },
        // 4: Gazorpazorp (Blazing tangerine-orange desert)
        new ZoneMood { sky = new Color(0.98f, 0.54f, 0.14f), fog = new Color(0.96f, 0.58f, 0.20f), ambient = new Color(0.74f, 0.48f, 0.26f), sunCol = new Color(1.0f, 0.76f, 0.38f), sunIntensity = 2.00f, fogStart = 280f, fogEnd = 1180f, badgeCol = new Color(1.0f, 0.58f, 0.16f) },
        // 5: Screaming Sun Earth (Golden-orange scorching daylight)
        new ZoneMood { sky = new Color(0.98f, 0.72f, 0.34f), fog = new Color(0.98f, 0.70f, 0.38f), ambient = new Color(0.76f, 0.62f, 0.40f), sunCol = new Color(1.0f, 0.82f, 0.40f), sunIntensity = 2.25f, fogStart = 320f, fogEnd = 1280f, badgeCol = new Color(1.0f, 0.86f, 0.22f) },
    };

    Light sun;
    Vector3[] floatBasePos;
    int activeZone;
    Color curSky, curFog, curAmb, curSunCol;
    float curSunInt, curFogStart, curFogEnd;
    bool initialized;

    public static void AttachIfRickMorty(TrackPath path)
    {
        if (path == null || path.trackName != "Rick és Morty") return;
        MultiversePortalGate.ResetCooldowns();
        var mgr = FindAnyObjectByType<RickMortyMultiverse>();
        if (mgr != null) mgr.InitNow();
    }

    void Start() => InitNow();

    void InitNow()
    {
        if (initialized) return;
        initialized = true;
        MultiversePortalGate.ResetCooldowns();
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l != null && l.type == LightType.Directional) { sun = l; break; }

        if (floatingItems != null)
        {
            floatBasePos = new Vector3[floatingItems.Length];
            for (int i = 0; i < floatingItems.Length; i++)
                if (floatingItems[i] != null) floatBasePos[i] = floatingItems[i].position;
        }

        // Solid sky color lets each dimension show its exact reference palette cleanly
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.fog = true;
        var m = Moods[0];
        curSky = m.sky; curFog = m.fog; curAmb = m.ambient; curSunCol = m.sunCol;
        curSunInt = m.sunIntensity; curFogStart = m.fogStart; curFogEnd = m.fogEnd;
        ApplyMood();
    }

    void ApplyMood()
    {
        RenderSettings.fogColor = curFog;
        RenderSettings.fogStartDistance = curFogStart;
        RenderSettings.fogEndDistance = curFogEnd;
        RenderSettings.ambientLight = curAmb;
        if (sun != null) { sun.color = curSunCol; sun.intensity = curSunInt; }
        foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (c == null) continue;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = curSky;
        }
    }

    int NearestZone(Vector3 pos)
    {
        if (zoneCenters == null || zoneCenters.Length == 0) return 0;
        int best = 0;
        float bestD2 = float.MaxValue;
        for (int i = 0; i < zoneCenters.Length; i++)
        {
            if (zoneCenters[i] == null) continue;
            float dx = pos.x - zoneCenters[i].position.x;
            float dz = pos.z - zoneCenters[i].position.z;
            float d2 = dx * dx + dz * dz;
            if (d2 < bestD2) { bestD2 = d2; best = i; }
        }
        return best;
    }

    void Update()
    {
        if (!initialized) InitNow();
        float dt = Time.deltaTime;

        // Keresd az 1. játékos autóját az aktuális dimenzió hangulatához
        Transform focus = null;
        foreach (var rc in FindObjectsByType<RaceCar>(FindObjectsSortMode.None))
        {
            if (rc != null && rc.isPlayer && rc.playerIndex == 0) { focus = rc.transform; break; }
            if (rc != null && focus == null) focus = rc.transform;
        }
        if (focus != null)
            activeZone = NearestZone(focus.position);

        var target = Moods[Mathf.Clamp(activeZone, 0, Moods.Length - 1)];
        float k = Mathf.Clamp01(dt * 4.5f);
        curSky = Color.Lerp(curSky, target.sky, k);
        curFog = Color.Lerp(curFog, target.fog, k);
        curAmb = Color.Lerp(curAmb, target.ambient, k);
        curSunCol = Color.Lerp(curSunCol, target.sunCol, k);
        curSunInt = Mathf.Lerp(curSunInt, target.sunIntensity, k);
        curFogStart = Mathf.Lerp(curFogStart, target.fogStart, k);
        curFogEnd = Mathf.Lerp(curFogEnd, target.fogEnd, k);
        ApplyMood();

        if (floatingItems != null && floatBasePos != null)
        {
            float t = Time.time;
            for (int i = 0; i < floatingItems.Length; i++)
            {
                if (floatingItems[i] == null) continue;
                float yOff = Mathf.Sin(t * 0.9f + i * 1.15f) * 2.2f;
                floatingItems[i].position = floatBasePos[i] + Vector3.up * yOff;
            }
        }
    }

    void OnGUI()
    {
        if (zoneNames == null || zoneNames.Length == 0) return;
        string nm = zoneNames[Mathf.Clamp(activeZone, 0, zoneNames.Length - 1)];
        Color bc = Moods[Mathf.Clamp(activeZone, 0, Moods.Length - 1)].badgeCol;
        float U = Ui.U;
        Rect r = new Rect(Screen.width * 0.5f - 175 * U, 8 * U, 350 * U, 30 * U);
        Ui.PanelBorder(r, bc, 0.78f);
        Ui.Text(r, $"DIMENZIÓ: {nm}", 15, TextAnchor.MiddleCenter, bc);
    }
}
