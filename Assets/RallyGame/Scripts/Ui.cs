using UnityEngine;

// Egységes, Rallycross Legends ihletésű játékmenü és HUD komponensek (IMGUI),
// 1080p-hez skálázva, lekerekített hatású keretekkel és éles kontraszttal.
public static class Ui
{
    public static float U => Screen.height / 1080f;

    static GUIStyle label, button, tabActive;
    public static readonly Color Accent = new Color(1f, 0.80f, 0.12f);
    public static readonly Color GreenAccent = new Color(0.42f, 0.84f, 0.18f);
    public static readonly Color CyanAccent = new Color(0.18f, 0.88f, 1.0f);
    public static readonly Color PanelDark = new Color(0.06f, 0.08f, 0.12f, 0.84f);

    static void Ensure()
    {
        if (label != null) return;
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
        button.border = new RectOffset(0, 0, 0, 0);

        tabActive = new GUIStyle(button);
        var actBg = MakeTex(new Color(0.44f, 0.84f, 0.18f, 1f));
        tabActive.normal.background = actBg;
        tabActive.normal.textColor = new Color(0.05f, 0.07f, 0.09f);
        tabActive.hover.background = actBg;
        tabActive.hover.textColor = Color.black;
    }

    static Texture2D MakeTex(Color c)
    {
        var t = new Texture2D(1, 1);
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
        var st = active ? tabActive : button;
        st.fontSize = Mathf.Max(10, Mathf.RoundToInt(size * U));
        return GUI.Button(r, text, st);
    }

    public static float SliderRow(float x, float y, float w, string labelText, float val, float min, float max, string fmt = "0.00")
    {
        Text(R(x, y, w * 0.48f, 38), labelText, 21);
        float sv = GUI.HorizontalSlider(R(x + w * 0.48f, y + 10, w * 0.36f, 24), val, min, max);
        Text(R(x + w * 0.86f, y, w * 0.14f, 38), sv.ToString(fmt), 20, TextAnchor.MiddleRight, Accent);
        return sv;
    }

    public static Rect Centered(float y, float w, float h) =>
        new Rect((Screen.width - w * U) * 0.5f, y * U, w * U, h * U);

    public static Rect R(float x, float y, float w, float h) => new Rect(x * U, y * U, w * U, h * U);
}
