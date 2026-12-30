using UnityEngine;

public enum HandlingMode { SimArcade = 0, PureArcade = 1 }
public enum WeatherType { Sunny = 0, Rainy = 1 }

// Egy autó és pilótája teljes kinézete, testreszabása és műszaki tuningja.
// A garázsban állítható, PlayerPrefs-be mentődik.
[System.Serializable]
public class CarStyle
{
    // Autó & Karosszéria
    public int carModel = 2;                          // CarModels.All index (default: Sport ferdehátú)
    public Color bodyColor = new Color(0.88f, 0.12f, 0.10f);
    public int pattern = 3;                           // Festés / minta (0..7)
    public Color patternColor = new Color(0.96f, 0.96f, 0.96f);
    public Color accentColor = new Color(1.00f, 0.78f, 0.10f);
    public int paintFinish = 0;                       // 0=Fényes, 1=Metál, 2=Matt
    public int number = 7;

    // Spoiler & Aero
    public int spoilerStyle = 4;                      // 0..5 (default: RX Monster szárny)
    public int spoilerColorMode = 0;                  // 0=Fekete/Karbon, 1=Karosszéria, 2=Minta színe
    public bool frontSplitter = true;
    public bool mudFlaps = true;

    // Kerekek
    public int wheelStyle = 1;                        // 0..5
    public Color wheelColor = new Color(0.82f, 0.84f, 0.88f);
    public float wheelScale = 1.04f;                  // 0.94 .. 1.12

    // Technikai tuning (Rallycross Legends stílus)
    public float suspensionStiffness = 1.0f;          // 0.75 .. 1.35
    public float brakePower = 1.0f;                   // 0.80 .. 1.35
    public float brakeBias = 0.05f;                   // -0.25 (hátra) .. +0.25 (előre)
    public float awdSplit = 0.50f;                    // 0.0 (FWD) .. 0.5 (AWD) .. 1.0 (RWD)
    public int tractionControl = 1;                   // 0=Ki, 1=Közepes, 2=Erős
    public int handlingMode = (int)HandlingMode.SimArcade;

    // Pilóta
    public int avatar = 0;                            // DriverAvatars.All index (0..7)
    public bool helmet = false;
    public string driverName = "Szivaros";
    public Color helmetColor = new Color(0.96f, 0.96f, 0.96f);
    public int helmetPattern = 1;
    public Color helmetPatternColor = new Color(0.88f, 0.12f, 0.10f);
    public Color suitColor = new Color(0.85f, 0.14f, 0.14f);

    public static readonly string[] PatternNames =
    {
        "Egyszínű", "Versenycsík", "Oldalsáv", "Pixel Rally",
        "Átlós csíkok", "Kétszínű", "Cikcakk", "Trikolor"
    };

    public static readonly string[] FinishNames = { "Fényes", "Metál", "Matt" };

    public static readonly string[] SpoilerNames =
    {
        "Gyári (Nincs)", "Ducktail", "Rally Dupla", "GT Karbon",
        "RX Monster", "Tető-beömlő + Lámpák"
    };

    public static readonly string[] SpoilerColorNames = { "Karbon fekete", "Karosszéria színe", "Minta színe" };

    public static readonly string[] HelmetPatternNames =
    {
        "Egyszínű", "Középcsík", "Két csík", "Kockás", "Pöttyös", "Félbe osztott"
    };

    public static readonly string[] TractionNames = { "Ki", "Közepes", "Erős" };
    public static readonly string[] HandlingNames = { "Sim-Arcade", "Pure Arcade" };

    public static readonly Color[] Palette =
    {
        new Color(0.88f, 0.12f, 0.10f), // Rally Piros
        new Color(0.10f, 0.36f, 0.92f), // Verseny Kék
        new Color(0.98f, 0.80f, 0.10f), // Arany Sárga
        new Color(0.16f, 0.72f, 0.26f), // Emerald Zöld
        new Color(0.96f, 0.96f, 0.96f), // Jég Fehér
        new Color(0.11f, 0.11f, 0.13f), // Karbon Fekete
        new Color(1.00f, 0.45f, 0.05f), // RX Narancs
        new Color(0.55f, 0.18f, 0.78f), // Neon Lila
        new Color(0.95f, 0.22f, 0.58f), // Magenta
        new Color(0.08f, 0.76f, 0.84f), // Cián
        new Color(0.52f, 0.46f, 0.24f), // Olíva Arany
        new Color(0.68f, 0.72f, 0.76f), // Ezüst Metál
        new Color(0.58f, 0.92f, 0.12f), // Lime Neon
        new Color(0.45f, 0.26f, 0.14f), // Bronz
        new Color(0.24f, 0.28f, 0.34f), // Antracit
        new Color(0.92f, 0.85f, 0.62f), // Homok
    };

    public string DriverName => DriverAvatars.Name(avatar);

    public static CarStyle LoadPlayer()
    {
        string json = PlayerPrefs.GetString("carStyle_v3", "");
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                var loaded = JsonUtility.FromJson<CarStyle>(json);
                if (loaded != null)
                {
                    loaded.carModel = Mathf.Clamp(loaded.carModel, 0, CarModels.Count - 1);
                    return loaded;
                }
            }
            catch { }
        }
        var def = new CarStyle();
        var av = DriverAvatars.Get(def.avatar);
        def.suitColor = av.suitColor;
        def.driverName = av.defaultName;
        return def;
    }

    public void SavePlayer()
    {
        PlayerPrefs.SetString("carStyle_v3", JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }

    public CarStyle Clone() => JsonUtility.FromJson<CarStyle>(JsonUtility.ToJson(this));

    public static CarStyle Random(int avatar, Color body, int seed, int maxClassTier = 5)
    {
        var r = new System.Random(seed);
        Color Pick() => Palette[r.Next(Palette.Length)];
        Color accent = Pick();
        if (Same(accent, body)) accent = Color.white;
        Color sec = Pick();
        if (Same(sec, body) || Same(sec, accent)) sec = new Color(0.11f, 0.11f, 0.13f);

        int[] pool = CarModels.IndicesUpToTier(maxClassTier);
        int chosenModel = pool.Length > 0 ? pool[r.Next(pool.Length)] : r.Next(CarModels.Count);
        var av = DriverAvatars.Get(avatar);

        return new CarStyle
        {
            avatar = avatar,
            helmet = r.Next(4) != 0,
            driverName = DriverAvatars.Name(avatar),
            bodyColor = body,
            pattern = 1 + r.Next(PatternNames.Length - 1),
            patternColor = accent,
            accentColor = sec,
            paintFinish = r.Next(2),
            carModel = chosenModel,
            spoilerStyle = 1 + r.Next(SpoilerNames.Length - 1),
            spoilerColorMode = r.Next(SpoilerColorNames.Length),
            frontSplitter = r.Next(3) != 0,
            mudFlaps = r.Next(2) == 0,
            wheelStyle = r.Next(CarModels.WheelStyleNames.Length),
            wheelColor = r.Next(2) == 0 ? new Color(0.85f, 0.86f, 0.90f) : Pick(),
            wheelScale = 0.98f + (float)r.NextDouble() * 0.10f,
            number = r.Next(1, 99),
            helmetColor = Pick(),
            helmetPattern = r.Next(HelmetPatternNames.Length),
            helmetPatternColor = accent,
            suitColor = av.suitColor,
        };
    }

    static bool Same(Color a, Color b) =>
        Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.25f;
}
