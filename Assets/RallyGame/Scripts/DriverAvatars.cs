using UnityEngine;

// A választható pilóták pontosan a mappába feltöltött eredeti fényképekkel (face_1..face_8).
public static class DriverAvatars
{
    public enum AccessoryType { Cigar, WinterGoggles, NeonShades, Clean, MossCrown, FoamFace, ShaveFoam, BandanaShades }

    public class Avatar
    {
        public string defaultName;
        public string title;
        public string faceResource;
        public Color hair;
        public Color skin;
        public Color suitColor;
        public Color suitAccent;
        public Color helmetColor;
        public AccessoryType accessory;
        public float aiSkillBonus;

        Texture2D face;

        public Texture2D Face
        {
            get
            {
                if (face == null) face = Resources.Load<Texture2D>(faceResource);
                return face;
            }
        }

        // Pontosan ugyanazt a feltöltött fényképet használja a UI és a ranglista is
        public Texture2D Portrait => Face;
    }

    public static readonly Avatar[] All =
    {
        new Avatar
        {
            defaultName = "Szivaros", title = "A veterán aszfaltkirály",
            faceResource = "Avatars/face_1",
            hair = new Color(0.18f, 0.11f, 0.07f), skin = new Color(0.86f, 0.58f, 0.46f),
            suitColor = new Color(0.82f, 0.14f, 0.12f), suitAccent = new Color(0.12f, 0.12f, 0.14f),
            helmetColor = new Color(0.82f, 0.14f, 0.12f), accessory = AccessoryType.Cigar, aiSkillBonus = 0.015f
        },
        new Avatar
        {
            defaultName = "Hógolyó", title = "A jeges murvamenő",
            faceResource = "Avatars/face_2",
            hair = new Color(0.86f, 0.86f, 0.90f), skin = new Color(0.80f, 0.62f, 0.52f),
            suitColor = new Color(0.14f, 0.72f, 0.92f), suitAccent = new Color(0.95f, 0.97f, 1.0f),
            helmetColor = new Color(0.14f, 0.72f, 0.92f), accessory = AccessoryType.WinterGoggles, aiSkillBonus = 0.010f
        },
        new Avatar
        {
            defaultName = "Napszemcsis", title = "A neon drifttehetség",
            faceResource = "Avatars/face_3",
            hair = new Color(0.24f, 0.16f, 0.10f), skin = new Color(0.92f, 0.74f, 0.66f),
            suitColor = new Color(0.58f, 0.88f, 0.12f), suitAccent = new Color(0.10f, 0.10f, 0.12f),
            helmetColor = new Color(0.58f, 0.88f, 0.12f), accessory = AccessoryType.NeonShades, aiSkillBonus = 0.008f
        },
        new Avatar
        {
            defaultName = "Mosolygós", title = "A kék-arany bajnok",
            faceResource = "Avatars/face_4",
            hair = new Color(0.45f, 0.32f, 0.20f), skin = new Color(0.96f, 0.80f, 0.72f),
            suitColor = new Color(0.12f, 0.38f, 0.88f), suitAccent = new Color(0.98f, 0.80f, 0.12f),
            helmetColor = new Color(0.95f, 0.96f, 0.98f), accessory = AccessoryType.Clean, aiSkillBonus = 0.012f
        },
        new Avatar
        {
            defaultName = "Mohás", title = "Az erdei száguldó",
            faceResource = "Avatars/face_5",
            hair = new Color(0.36f, 0.62f, 0.16f), skin = new Color(0.94f, 0.76f, 0.66f),
            suitColor = new Color(0.18f, 0.56f, 0.22f), suitAccent = new Color(0.88f, 0.55f, 0.16f),
            helmetColor = new Color(0.18f, 0.56f, 0.22f), accessory = AccessoryType.MossCrown, aiSkillBonus = 0.005f
        },
        new Avatar
        {
            defaultName = "Habos", title = "A habos fenegyerek",
            faceResource = "Avatars/face_6",
            hair = new Color(0.35f, 0.26f, 0.18f), skin = new Color(0.92f, 0.82f, 0.76f),
            suitColor = new Color(0.95f, 0.95f, 0.96f), suitAccent = new Color(0.88f, 0.14f, 0.12f),
            helmetColor = new Color(0.95f, 0.95f, 0.96f), accessory = AccessoryType.FoamFace, aiSkillBonus = 0.006f
        },
        new Avatar
        {
            defaultName = "Borotvás", title = "A megállíthatatlan sprinter",
            faceResource = "Avatars/face_7",
            hair = new Color(0.32f, 0.20f, 0.10f), skin = new Color(0.95f, 0.75f, 0.68f),
            suitColor = new Color(0.98f, 0.45f, 0.06f), suitAccent = new Color(0.16f, 0.18f, 0.22f),
            helmetColor = new Color(0.98f, 0.45f, 0.06f), accessory = AccessoryType.ShaveFoam, aiSkillBonus = 0.010f
        },
        new Avatar
        {
            defaultName = "Kendős", title = "Az utcai driftmester",
            faceResource = "Avatars/face_8",
            hair = new Color(0.16f, 0.12f, 0.10f), skin = new Color(0.90f, 0.78f, 0.70f),
            suitColor = new Color(0.45f, 0.18f, 0.74f), suitAccent = new Color(0.96f, 0.96f, 0.98f),
            helmetColor = new Color(0.45f, 0.18f, 0.74f), accessory = AccessoryType.BandanaShades, aiSkillBonus = 0.014f
        },
    };

    public static int Count => All.Length;

    public static Avatar Get(int i) => All[Mathf.Clamp(i, 0, All.Length - 1)];

    public static string Name(int i) => PlayerPrefs.GetString("avatarName_" + i, Get(i).defaultName);

    public static void SetName(int i, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) PlayerPrefs.DeleteKey("avatarName_" + i);
        else PlayerPrefs.SetString("avatarName_" + i, name.Trim());
    }
}
