using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// Egységes, Rallycross Legends ihletésű játékmenü és HUD komponensek (IMGUI),
// 1920x1080-hoz igazítva (minden képarányon levágás nélkül!), kontroller-navigációval és ablakmódokkal.
public static class Ui
{
    public static float U => Mathf.Min(Screen.height / 1080f, Screen.width / 1920f);

    static GUIStyle label, button, tabActive;
    public static readonly Color Accent = new Color(1f, 0.80f, 0.12f);
    public static readonly Color GreenAccent = new Color(0.42f, 0.84f, 0.18f);
    public static readonly Color CyanAccent = new Color(0.18f, 0.88f, 1.0f);
    public static readonly Color PanelDark = new Color(0.06f, 0.08f, 0.12f, 0.84f);

    // --- Kijelző módok & Tálcára tétel ---
    public static readonly string[] DisplayModeNames = { "Teljes képernyő", "Borderless Windowed", "Windowed" };

    public static int DisplayMode
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("displayMode", 0), 0, 2);
        set => ApplyDisplayMode(Mathf.Clamp(value, 0, 2), true);
    }

    public static bool IsFullscreen => DisplayMode != 2;

    public static void InitFullscreenFromPrefs()
    {
        foreach (var arg in System.Environment.GetCommandLineArgs())
            if (arg == "-screen-fullscreen") return;
        ApplyDisplayMode(PlayerPrefs.GetInt("displayMode", 0), false);
    }

    public static void ApplyFullscreen(bool fs, bool save = true)
    {
        ApplyDisplayMode(fs ? 0 : 2, save);
    }

    public static void ApplyDisplayMode(int mode, bool save = true)
    {
        mode = Mathf.Clamp(mode, 0, 2);
        if (save) { PlayerPrefs.SetInt("displayMode", mode); PlayerPrefs.Save(); }
        int dw = Display.main != null ? Display.main.systemWidth : Screen.currentResolution.width;
        int dh = Display.main != null ? Display.main.systemHeight : Screen.currentResolution.height;
        dw = Mathf.Max(640, dw);
        dh = Mathf.Max(480, dh);
        if (mode == 0)
            Screen.SetResolution(dw, dh, FullScreenMode.ExclusiveFullScreen);
        else if (mode == 1)
            Screen.SetResolution(dw, dh, FullScreenMode.FullScreenWindow);
        else
            Screen.SetResolution(Mathf.Min(1280, dw), Mathf.Min(720, dh), FullScreenMode.Windowed);
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    [DllImport("user32.dll")] static extern System.IntPtr GetActiveWindow();
    [DllImport("user32.dll")] static extern bool ShowWindow(System.IntPtr hWnd, int nCmdShow);
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void EnsureRunInBackground() => Application.runInBackground = true;

    public static void MinimizeWindow()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        Application.runInBackground = true;
        var hwnd = GetActiveWindow();
        if (hwnd != System.IntPtr.Zero) ShowWindow(hwnd, 6);
#endif
    }

    public static void PollFullscreenHotkey()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return;
        bool altEnter = (k.leftAltKey.isPressed || k.rightAltKey.isPressed)
                     && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);
        if (k.f11Key.wasPressedThisFrame || altEnter)
            ApplyDisplayMode((DisplayMode + 1) % 3, true);
#else
        if (Input.GetKeyDown(KeyCode.F11)) ApplyDisplayMode((DisplayMode + 1) % 3, true);
#endif
    }

    // --- Kontroller menü navigáció (IMGUI) ---
    struct NavItem { public int idx; public Rect rect; }
    static readonly List<NavItem> curRepaintItems = new List<NavItem>();
    static readonly List<NavItem> lastNavItems = new List<NavItem>();
    static int curNavIdx;
    static int navFocusIdx = -1;
    static bool navSubmitPending;
    static int navSliderStep;
    static float navRepeatTimer;
    static Vector2 lastStickDir;

    public static bool NavActive => navFocusIdx >= 0;

    public static void ResetNav(bool keepActive = false)
    {
        navFocusIdx = keepActive ? 0 : -1;
        navSubmitPending = false;
        navSliderStep = 0;
        curRepaintItems.Clear();
        lastNavItems.Clear();
    }

    public static void BeginNavGui()
    {
        curNavIdx = 0;
        if (Event.current.type == EventType.Repaint)
        {
            lastNavItems.Clear();
            lastNavItems.AddRange(curRepaintItems);
            curRepaintItems.Clear();
        }
    }

    public static void UpdateMenuNav(bool allowNav)
    {
        if (!allowNav) return;
#if ENABLE_INPUT_SYSTEM
        var pads = Gamepad.all;
        if (pads.Count == 0) return;

        Vector2 dir = Vector2.zero;
        bool submit = false;
        for (int i = 0; i < pads.Count; i++)
        {
            var g = pads[i];
            if (g.dpad.up.isPressed || g.leftStick.up.ReadValue() > 0.55f) dir.y -= 1f;
            if (g.dpad.down.isPressed || g.leftStick.down.ReadValue() > 0.55f) dir.y += 1f;
            if (g.dpad.left.isPressed || g.leftStick.left.ReadValue() > 0.55f) dir.x -= 1f;
            if (g.dpad.right.isPressed || g.leftStick.right.ReadValue() > 0.55f) dir.x += 1f;
            if (g.buttonSouth.wasPressedThisFrame) submit = true;
        }
        dir.x = Mathf.Clamp(dir.x, -1f, 1f);
        dir.y = Mathf.Clamp(dir.y, -1f, 1f);

        if (dir.sqrMagnitude > 0.25f)
        {
            bool fresh = lastStickDir.sqrMagnitude < 0.25f || Vector2.Dot(dir.normalized, lastStickDir.normalized) < 0.5f;
            navRepeatTimer -= Time.unscaledDeltaTime;
            if (fresh || navRepeatTimer <= 0f)
            {
                navRepeatTimer = fresh ? 0.30f : 0.14f;
                MoveNavFocus(dir.normalized);
            }
        }
        else
        {
            navRepeatTimer = 0f;
        }
        lastStickDir = dir;

        if (submit)
        {
            if (navFocusIdx < 0 && lastNavItems.Count > 0) navFocusIdx = 0;
            else navSubmitPending = true;
        }
#endif
    }

    public static bool MenuBackPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var pads = Gamepad.all;
        for (int i = 0; i < pads.Count; i++)
            if (pads[i].buttonEast.wasPressedThisFrame) return true;
#endif
        return false;
    }

    public static int MenuTabDelta()
    {
#if ENABLE_INPUT_SYSTEM
        var pads = Gamepad.all;
        for (int i = 0; i < pads.Count; i++)
        {
            if (pads[i].leftShoulder.wasPressedThisFrame) return -1;
            if (pads[i].rightShoulder.wasPressedThisFrame) return 1;
        }
#endif
        return 0;
    }

    static void MoveNavFocus(Vector2 dir)
    {
        if (lastNavItems.Count == 0) { navFocusIdx = 0; return; }
        if (navFocusIdx < 0 || navFocusIdx >= lastNavItems.Count) { navFocusIdx = 0; return; }

        if (Mathf.Abs(dir.x) > 0.5f && Mathf.Abs(dir.y) < 0.5f)
            navSliderStep = dir.x > 0f ? 1 : -1;

        Rect cur = lastNavItems[navFocusIdx].rect;
        Vector2 c = cur.center;
        int best = -1;
        float bestScore = float.MaxValue;
        for (int i = 0; i < lastNavItems.Count; i++)
        {
            if (i == navFocusIdx) continue;
            Vector2 d = lastNavItems[i].rect.center - c;
            float along = Vector2.Dot(d, dir);
            if (along < 6f) continue;
            float dist = d.magnitude;
            if (Vector2.Dot(d / Mathf.Max(1f, dist), dir) < 0.25f) continue;
            float perp = Mathf.Abs(d.x * (-dir.y) + d.y * dir.x);
            float score = along + perp * 2.1f;
            if (score < bestScore) { bestScore = score; best = i; }
        }
        if (best >= 0) navFocusIdx = best;
        else if (Mathf.Abs(dir.y) >= Mathf.Abs(dir.x))
            navFocusIdx = (navFocusIdx + (dir.y > 0f ? 1 : -1) + lastNavItems.Count) % lastNavItems.Count;
    }

    static void DrawFocusBorder(Rect r)
    {
        float b = Mathf.Max(2.5f, 3.5f * U);
        Rect(new Rect(r.x - b, r.y - b, r.width + b * 2, b), Accent);
        Rect(new Rect(r.x - b, r.yMax, r.width + b * 2, b), Accent);
        Rect(new Rect(r.x - b, r.y, b, r.height), Accent);
        Rect(new Rect(r.xMax, r.y, b, r.height), Accent);
    }

    static int RegisterNav(Rect r, out bool focused)
    {
        int idx = curNavIdx++;
        if (Event.current.type == EventType.Repaint)
            curRepaintItems.Add(new NavItem { idx = idx, rect = r });
        focused = (navFocusIdx == idx);
        return idx;
    }

    static bool ConsumeNavClick(int idx)
    {
        if (Event.current.type == EventType.Layout && navSubmitPending && navFocusIdx == idx)
        {
            navSubmitPending = false;
            return true;
        }
        return false;
    }

    static void Ensure()
    {
        if (label != null && button != null && tabActive != null
            && button.normal.background != null && tabActive.normal.background != null) return;
        label = new GUIStyle(GUI.skin.label)
        {
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            clipping = TextClipping.Overflow,
        };
        button = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
        var bg = MakeTex(new Color(0.10f, 0.12f, 0.17f, 0.94f));
        var hover = MakeTex(new Color(0.44f, 0.84f, 0.18f, 1f));
        var active = MakeTex(new Color(0.98f, 0.78f, 0.10f, 1f));
        button.normal.background = bg; button.normal.textColor = Color.white;
        button.hover.background = hover; button.hover.textColor = new Color(0.05f, 0.07f, 0.09f);
        button.active.background = active; button.active.textColor = Color.black;
        button.focused.background = bg; button.focused.textColor = Color.white;
        button.onNormal.background = bg; button.onNormal.textColor = Color.white;
        button.onHover.background = hover; button.onHover.textColor = Color.black;
        button.onActive.background = active; button.onActive.textColor = Color.black;
        button.onFocused.background = bg; button.onFocused.textColor = Color.white;
        button.border = new RectOffset(0, 0, 0, 0);

        tabActive = new GUIStyle(button);
        var actBg = MakeTex(new Color(0.44f, 0.84f, 0.18f, 1f));
        var actHi = MakeTex(new Color(0.52f, 0.92f, 0.24f, 1f));
        Color darkTxt = new Color(0.05f, 0.07f, 0.09f);
        tabActive.normal.background = actBg;   tabActive.normal.textColor = darkTxt;
        tabActive.hover.background = actHi;    tabActive.hover.textColor = Color.black;
        tabActive.active.background = actHi;   tabActive.active.textColor = Color.black;
        tabActive.focused.background = actBg;  tabActive.focused.textColor = darkTxt;
        tabActive.onNormal.background = actBg; tabActive.onNormal.textColor = darkTxt;
        tabActive.onHover.background = actHi;  tabActive.onHover.textColor = Color.black;
        tabActive.onActive.background = actHi; tabActive.onActive.textColor = Color.black;
        tabActive.onFocused.background = actBg;tabActive.onFocused.textColor = darkTxt;
    }

    static Texture2D MakeTex(Color c)
    {
        var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    public static void Rect(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    public static void Panel(Rect r, float alpha = 0.72f)
    {
        Rect(r, new Color(0.05f, 0.07f, 0.11f, alpha));
        float b = Mathf.Max(1f, 2f * U);
        Rect(new Rect(r.x, r.y, r.width, b), new Color(1f, 1f, 1f, alpha * 0.18f));
        Rect(new Rect(r.x, r.yMax - b, r.width, b), new Color(0f, 0f, 0f, alpha * 0.55f));
    }

    public static void PanelBorder(Rect r, Color borderColor, float alpha = 0.82f)
    {
        Panel(r, alpha);
        float b = Mathf.Max(2f, 2.5f * U);
        Rect(new Rect(r.x, r.y, r.width, b), borderColor);
        Rect(new Rect(r.x, r.yMax - b, r.width, b), borderColor);
        Rect(new Rect(r.x, r.y, b, r.height), borderColor);
        Rect(new Rect(r.xMax - b, r.y, b, r.height), borderColor);
    }

    public static void Text(Rect r, string text, float size, TextAnchor align = TextAnchor.MiddleLeft, Color? color = null, bool shadow = true)
    {
        Ensure();
        label.fontSize = Mathf.Max(9, Mathf.RoundToInt(size * U));
        label.alignment = align;
        label.wordWrap = false;
        if (shadow)
        {
            label.normal.textColor = new Color(0, 0, 0, 0.88f);
            GUI.Label(new Rect(r.x + 2 * U, r.y + 2 * U, r.width, r.height), text, label);
        }
        label.normal.textColor = color ?? Color.white;
        GUI.Label(r, text, label);
    }

    public static void TextWrap(Rect r, string text, float size, TextAnchor align = TextAnchor.MiddleCenter, Color? color = null)
    {
        Ensure();
        label.fontSize = Mathf.Max(9, Mathf.RoundToInt(size * U));
        label.alignment = align;
        label.wordWrap = true;
        label.normal.textColor = new Color(0, 0, 0, 0.88f);
        GUI.Label(new Rect(r.x + 2 * U, r.y + 2 * U, r.width, r.height), text, label);
        label.normal.textColor = color ?? Color.white;
        GUI.Label(r, text, label);
        label.wordWrap = false;
    }

    public static bool Button(Rect r, string text, float size = 28f, bool active = false)
    {
        Ensure();
        int idx = RegisterNav(r, out bool focused);
        var st = active ? tabActive : button;
        st.fontSize = Mathf.Max(10, Mathf.RoundToInt(size * U));
        bool clicked = GUI.Button(r, text, st);
        if (focused && Event.current.type == EventType.Repaint) DrawFocusBorder(r);
        return clicked || ConsumeNavClick(idx);
    }

    public static bool InvisibleButton(Rect r)
    {
        int idx = RegisterNav(r, out bool focused);
        bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
        if (focused && Event.current.type == EventType.Repaint) DrawFocusBorder(r);
        return clicked || ConsumeNavClick(idx);
    }

    public static float SliderRow(float x, float y, float w, string labelText, float val, float min, float max, string fmt = "0.00")
    {
        Rect rowR = R(x, y, w, 38);
        RegisterNav(rowR, out bool focused);
        if (focused && Event.current.type == EventType.Repaint) DrawFocusBorder(rowR);
        Text(R(x, y, w * 0.48f, 38), labelText, 21, TextAnchor.MiddleLeft, focused ? Accent : Color.white);
        float sv = GUI.HorizontalSlider(R(x + w * 0.48f, y + 10, w * 0.36f, 24), val, min, max);
        if (focused && navSliderStep != 0 && Event.current.type == EventType.Layout)
        {
            sv = Mathf.Clamp(sv + navSliderStep * (max - min) * 0.05f, min, max);
            navSliderStep = 0;
        }
        Text(R(x + w * 0.86f, y, w * 0.14f, 38), sv.ToString(fmt), 20, TextAnchor.MiddleRight, Accent);
        return sv;
    }

    public static Rect Centered(float y, float w, float h) =>
        new Rect((Screen.width - w * U) * 0.5f, y * U, w * U, h * U);

    public static Rect R(float x, float y, float w, float h) => new Rect(x * U, y * U, w * U, h * U);
}
