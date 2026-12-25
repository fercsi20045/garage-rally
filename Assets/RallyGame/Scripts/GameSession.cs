using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameMode { SingleRace, GrandPrix, TimeTrial, Career, SplitScreen }

// A menü, karrier-korszakok, osztottképernyős bajnokság, érme-gazdaság és időjárás állapota.
public static class GameSession
{
    public class CareerEra
    {
        public string name;
        public string years;
        public string desc;
        public int maxTier;
        public int trackIndex;
        public int laps;
        public WeatherType weather;
        public int rewardCoins;
    }

    public static readonly CareerEra[] Eras =
    {
        new CareerEra { name = "Rallycross Születése", years = "1967", desc = "Klasszikus hátsókerekes versenygépek murván és aszfalton.", maxTier = 0, trackIndex = 0, laps = 3, weather = WeatherType.Sunny, rewardCoins = 800 },
        new CareerEra { name = "A Hódítás Évei",      years = "1978", desc = "Összkerekes úttörők híddal, alagúttal és ugratókkal.",       maxTier = 1, trackIndex = 1, laps = 3, weather = WeatherType.Sunny, rewardCoins = 1200 },
        new CareerEra { name = "B-Csoportos Szörnyek", years = "1985", desc = "Brutális turbómotorok és hatalmas tóugrató.",               maxTier = 2, trackIndex = 2, laps = 4, weather = WeatherType.Sunny, rewardCoins = 1800 },
        new CareerEra { name = "A-Csoport & Drift",    years = "1996", desc = "Precíz ívek esőben, hosszú alagutak és drift kanyarok.",    maxTier = 3, trackIndex = 3, laps = 4, weather = WeatherType.Rainy, rewardCoins = 2400 },
        new CareerEra { name = "Modern RX & GT",       years = "2026", desc = "600+ lóerős rally, GT és Formula gépek csúcssebességen!",   maxTier = 5, trackIndex = 4, laps = 5, weather = WeatherType.Sunny, rewardCoins = 3500 },
    };

    public static GameMode Mode = GameMode.SingleRace;
    public static int Laps = 3;
    public static int Opponents = 5;
    public static int TrackIndex;
    public static int WeatherSetting = -1;
    public static int CareerEraIndex;

    public static readonly string[] AiDifficultyNames = { "Kezdő", "Haladó", "Profi" };
    public static int AiDifficulty
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("aiDiff", 1), 0, 2);
        set { PlayerPrefs.SetInt("aiDiff", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
    }

    // Osztott képernyős (2–4 fős) beállítások
    public static int SplitPlayerCount = 2;
    public static bool SplitWithAI = true;
    static CarStyle[] splitStyles;

    public static readonly Color[] SplitPlayerColors =
    {
        new Color(1.00f, 0.80f, 0.12f), // J1 Arany
        new Color(0.18f, 0.88f, 1.00f), // J2 Cián
        new Color(0.42f, 0.88f, 0.22f), // J3 Zöld
        new Color(1.00f, 0.42f, 0.72f), // J4 Rózsaszín
    };

    public static WeatherType ActiveWeather
    {
        get
        {
            if (WeatherSetting == 0) return WeatherType.Sunny;
            if (WeatherSetting == 1) return WeatherType.Rainy;
            if (TrackIndex >= 0 && TrackIndex < TrackLayouts.All.Length)
                return TrackLayouts.All[TrackIndex].defaultWeather;
            return WeatherType.Sunny;
        }
    }

    public static readonly int[] GpTracks = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
    public static int GpRound;
    public static readonly Dictionary<string, int> GpPoints = new Dictionary<string, int>();
    public static bool ShowGpFinal;
    public static readonly int[] PointsTable = { 10, 8, 6, 5, 4, 3, 2, 1 };

    public static int MaxOpponents => DriverAvatars.Count - 1;

    public static readonly Color[] AiColors =
    {
        new Color(0.10f, 0.35f, 0.90f), new Color(0.98f, 0.80f, 0.10f), new Color(0.15f, 0.70f, 0.25f),
        new Color(0.95f, 0.95f, 0.95f), new Color(0.55f, 0.20f, 0.75f), new Color(1.00f, 0.50f, 0.05f),
        new Color(0.10f, 0.75f, 0.80f),
    };

    public static int Coins
    {
        get => PlayerPrefs.GetInt("coins", 3500);
        set { PlayerPrefs.SetInt("coins", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    public static bool FreeSandbox
    {
        get => PlayerPrefs.GetInt("freeSandbox", 1) == 1;
        set { PlayerPrefs.SetInt("freeSandbox", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static int CareerProgress
    {
        get => PlayerPrefs.GetInt("careerProgress", 0);
        set { PlayerPrefs.SetInt("careerProgress", Mathf.Clamp(value, 0, Eras.Length)); PlayerPrefs.Save(); }
    }

    public static bool IsCarOwned(int idx)
    {
        if (FreeSandbox) return true;
        var entry = CarModels.Get(idx);
        if (entry.price <= 0) return true;
        return PlayerPrefs.GetInt("carOwned_" + entry.file, 0) == 1;
    }

    public static bool TryBuyCar(int idx)
    {
        var entry = CarModels.Get(idx);
        if (IsCarOwned(idx)) return true;
        if (Coins < entry.price) return false;
        Coins -= entry.price;
        PlayerPrefs.SetInt("carOwned_" + entry.file, 1);
        PlayerPrefs.Save();
        return true;
    }

    static CarStyle playerStyle;
    public static CarStyle PlayerStyle
    {
        get { if (playerStyle == null) playerStyle = CarStyle.LoadPlayer(); return playerStyle; }
        set { playerStyle = value; playerStyle.SavePlayer(); if (splitStyles != null) splitStyles[0] = value.Clone(); }
    }

    public static CarStyle GetSplitStyle(int playerIdx)
    {
        if (splitStyles == null)
        {
            splitStyles = new CarStyle[4];
            splitStyles[0] = PlayerStyle.Clone();
            int[] defaultCars =
            {
                CarModels.IndexOf("suv"),
                CarModels.IndexOf("drift-s15"),
                CarModels.IndexOf("race-formula"),
                CarModels.IndexOf("baby-walker")
            };
            for (int p = 1; p < 4; p++)
            {
                int av = (PlayerStyle.avatar + p) % DriverAvatars.Count;
                Color col = SplitPlayerColors[p];
                var st = CarStyle.Random(av, col, 400 + p * 37, 5);
                st.carModel = defaultCars[p];
                st.helmet = false;
                st.pattern = p == 3 ? 0 : 1;
                splitStyles[p] = st;
            }
        }
        return splitStyles[Mathf.Clamp(playerIdx, 0, 3)];
    }

    public static string PlayerName => PlayerStyle.DriverName;

    public static void StartSingleRace(int track)
    {
        Mode = GameMode.SingleRace;
        TrackIndex = track;
        LoadTrack(track);
    }

    public static void StartSplitScreen(int track)
    {
        Mode = GameMode.SplitScreen;
        TrackIndex = track;
        LoadTrack(track);
    }

    public static void StartTimeTrial(int track)
    {
        Mode = GameMode.TimeTrial;
        TrackIndex = track;
        LoadTrack(track);
    }

    public static void StartCareerEra(int eraIdx)
    {
        Mode = GameMode.Career;
        CareerEraIndex = Mathf.Clamp(eraIdx, 0, Eras.Length - 1);
        var era = Eras[CareerEraIndex];
        TrackIndex = era.trackIndex;
        Laps = era.laps;
        WeatherSetting = (int)era.weather;
        LoadTrack(TrackIndex);
    }

    public static void StartGrandPrix()
    {
        Mode = GameMode.GrandPrix;
        GpRound = 0;
        GpPoints.Clear();
        TrackIndex = GpTracks[0];
        LoadTrack(TrackIndex);
    }

    public static void NextGpRace()
    {
        GpRound++;
        if (GpRound >= GpTracks.Length)
        {
            ShowGpFinal = true;
            LoadMenu();
            return;
        }
        TrackIndex = GpTracks[GpRound];
        LoadTrack(TrackIndex);
    }

    public static void AddPoints(string name, int pts)
    {
        GpPoints.TryGetValue(name, out int cur);
        GpPoints[name] = cur + pts;
    }

    public static void LoadTrack(int i)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(TrackLayouts.All[i].sceneName);
    }

    public static void LoadMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }

    public static string FormatTime(float t)
    {
        if (t < 0f) return "--:--.---";
        int m = (int)(t / 60f);
        float s = t - m * 60f;
        return $"{m:00}:{s:00.000}";
    }
}
