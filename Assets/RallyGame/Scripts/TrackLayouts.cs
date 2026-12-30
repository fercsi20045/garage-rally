using UnityEngine;

public enum BiomeType
{
    Forest = 0,     // 0: Erdei kör — zöld fenyves/tölgyes
    Quarry = 1,     // 1: Kőfejtő — szürke-okker bánya & sziklafalak
    Lakeside = 2,   // 2: Tóparti — arany homokpart, nyírfák & környező vízöböl
    SnowyAlps = 3,  // 3: Havas Alpesi Hágó — hóborította hegycsúcsok & hófödte fenyők
    Stadium = 4,    // 4: Stadion RX — körbe lelátók, reflektorok & ápolt aréna
    AutumnMoor = 5, // 5: Északi Őszi Erdő — vörös/narancs őszi lomb & ködös tőzegláp
    Vineyard = 6,   // 6: Szőlőhegyi Szerpentin — terrakotta teraszok, szőlősorok & ciprusok
    Harbour = 7,    // 7: Kikötői Aszfalt — betondokk, tenger, konténerek & daruk
    Desert = 8,     // 8: Vörös Kanyon — sivatagi vörös sziklák & kaktuszok
    TataCity = 9,   // 9: Tata – Kossuth tér — történelmi belváros másolata
    SkyCloud = 10,  // 10: Égi Versenypálya — felhők feletti széles lebegő pálya
    TataLake = 11,  // 11: Tata Öreg-tó — valódi tó körvonala, erdő, házak, csövesek & nyugdíjasok
    RickMorty = 12, // 12: Rick és Morty – Multiverzum: 5 portállal összekötött dimenzió!
}

// 10 teljesen eltérő terepű, egyedi dizájnú versenypálya — köztük a tatai Kossuth tér valósághű másolata!
public static class TrackLayouts
{
    public class Layout
    {
        public string name;
        public string sceneName;
        public string subtitle;
        public string biomeLabel;
        public Vector2[] points;
        public Vector3 startPoint;
        public float width = 15.5f;
        public float[] gravelRanges;
        public float[] cobbleRanges;
        public float hillHeight = 2.0f;
        public int jumpCount = 2;
        public float jumpHeight = 0.95f;
        public int seed = 1;
        public WeatherType defaultWeather = WeatherType.Sunny;
        public BiomeType biome = BiomeType.Forest;
        public bool hasBridge = true;
        public bool hasTunnel = true;
        public bool hasLakeJump = true;
    }

    public static readonly Layout[] All =
    {
        // 0: Erdei kör — Zöld közép-európai erdő
        new Layout
        {
            name = "Erdei kör", sceneName = "Track_0", biomeLabel = "Zöld fenyves és tölgyerdő",
            subtitle = "Kanyargós erdei hajtűk, sikánok, híd, alagút és tóugrató", seed = 11,
            biome = BiomeType.Forest,
            points = new[]
            {
                new Vector2(0, 0), new Vector2(165, 0), new Vector2(235, 18), new Vector2(285, -45),
                new Vector2(365, -25), new Vector2(430, 50), new Vector2(405, 140),
                new Vector2(305, 185), new Vector2(195, 205), new Vector2(105, 225),
                new Vector2(55, 295), new Vector2(135, 365), new Vector2(65, 445), new Vector2(145, 525),
                new Vector2(255, 505), new Vector2(335, 425), new Vector2(420, 485), new Vector2(525, 445),
                new Vector2(560, 345), new Vector2(540, 240), new Vector2(530, 125),
                new Vector2(605, 55), new Vector2(695, 85), new Vector2(755, 10), new Vector2(710, -105),
                new Vector2(610, -155), new Vector2(505, -110), new Vector2(435, -195), new Vector2(335, -210),
                new Vector2(225, -205), new Vector2(100, -195),
                new Vector2(15, -135), new Vector2(-65, -190), new Vector2(-140, -120), new Vector2(-115, -35), new Vector2(-55, -4),
            },
            startPoint = new Vector3(85, 0, 0),
            gravelRanges = new[] { 0.28f, 0.48f, 0.80f, 0.94f },
            hillHeight = 1.9f,
            jumpHeight = 0.90f,
            defaultWeather = WeatherType.Sunny,
        },
        // 1: Kőfejtő — Szürke-okker kőbánya, zúzalékos falak, silótornyok
        new Layout
        {
            name = "Kőfejtő", sceneName = "Track_1", biomeLabel = "Ipari mészkőbánya & kőfalak",
            subtitle = "Éles bánya-hajtűkanyarok, silók, kanyonhíd és bányató", seed = 22,
            biome = BiomeType.Quarry,
            points = new[]
            {
                new Vector2(0, 0), new Vector2(170, 0), new Vector2(250, -35), new Vector2(320, 30),
                new Vector2(260, 110), new Vector2(345, 165),
                new Vector2(335, 255), new Vector2(325, 345),
                new Vector2(250, 405), new Vector2(170, 330), new Vector2(95, 385), new Vector2(20, 325),
                new Vector2(-45, 395), new Vector2(-120, 340), new Vector2(-95, 235), new Vector2(-15, 195),
                new Vector2(-25, 105), new Vector2(-35, 15),
                new Vector2(-125, -30), new Vector2(-175, -120), new Vector2(-95, -205), new Vector2(5, -170),
                new Vector2(90, -245), new Vector2(205, -245),
                new Vector2(315, -230), new Vector2(420, -210),
                new Vector2(495, -155), new Vector2(455, -75), new Vector2(365, -90), new Vector2(285, -135),
                new Vector2(180, -125), new Vector2(90, -85), new Vector2(-10, -65), new Vector2(-60, -15),
            },
            startPoint = new Vector3(85, 0, 0),
            gravelRanges = new[] { 0.14f, 0.44f, 0.60f, 0.90f },
            hillHeight = 2.4f,
            jumpHeight = 0.95f,
            defaultWeather = WeatherType.Sunny,
        },
        // 2: Tóparti — Aranyhomokos vízpart, stégek & nyírfaerdő
        new Layout
        {
            name = "Tóparti", sceneName = "Track_2", biomeLabel = "Homokos tópart, stégek & nyírfák",
            subtitle = "Aranyhomokos partvidék, fa mólók, alagút és nagy tóugrató", seed = 33,
            biome = BiomeType.Lakeside,
            points = new[]
            {
                new Vector2(0, 0), new Vector2(175, 0), new Vector2(255, 45), new Vector2(335, -20),
                new Vector2(425, 15), new Vector2(485, 95),
                new Vector2(475, 195), new Vector2(465, 295),
                new Vector2(395, 365), new Vector2(315, 305), new Vector2(255, 395), new Vector2(165, 440),
                new Vector2(85, 365), new Vector2(15, 425), new Vector2(-80, 390), new Vector2(-135, 305),
                new Vector2(-135, 205), new Vector2(-135, 105),
                new Vector2(-215, 45), new Vector2(-255, -45), new Vector2(-180, -130), new Vector2(-95, -90),
                new Vector2(-45, -180), new Vector2(45, -225),
                new Vector2(160, -225), new Vector2(275, -220),
                new Vector2(355, -165), new Vector2(310, -90), new Vector2(215, -110), new Vector2(125, -95),
                new Vector2(35, -115), new Vector2(-50, -70), new Vector2(-48, -10),
            },
            startPoint = new Vector3(88, 0, 0),
            gravelRanges = new[] { 0.34f, 0.62f, 0.85f, 0.94f },
            hillHeight = 1.6f,
            jumpHeight = 0.85f,
            defaultWeather = WeatherType.Sunny,
        },
        // 3: Hegyi Hágó — Havas Alpesi Hágó
        new Layout
        {
            name = "Hegyi Hágó", sceneName = "Track_3", biomeLabel = "Havas alpesi hágó & hófödte fenyők",
            subtitle = "Havas hegygerincek, hófödte fenyők, faházak és jégalagút", seed = 44,
            biome = BiomeType.SnowyAlps,
            points = new[]
            {
                new Vector2(0, 0), new Vector2(160, 0), new Vector2(235, -55), new Vector2(325, -35),
                new Vector2(385, 40), new Vector2(320, 120),
                new Vector2(390, 195), new Vector2(465, 265),
                new Vector2(435, 355), new Vector2(335, 385), new Vector2(275, 305), new Vector2(195, 345),
                new Vector2(185, 445), new Vector2(95, 495), new Vector2(10, 425), new Vector2(-65, 470),
                new Vector2(-150, 415), new Vector2(-155, 315), new Vector2(-155, 215),
                new Vector2(-85, 165), new Vector2(-175, 105), new Vector2(-215, 15), new Vector2(-145, -65),
                new Vector2(-190, -155), new Vector2(-105, -225),
                new Vector2(0, -225), new Vector2(115, -220),
                new Vector2(205, -175), new Vector2(145, -105), new Vector2(45, -125), new Vector2(-45, -80), new Vector2(-52, -8),
            },
            startPoint = new Vector3(80, 0, 0),
            gravelRanges = new[] { 0.12f, 0.35f, 0.55f, 0.78f },
            hillHeight = 2.6f,
            jumpCount = 2,
            jumpHeight = 1.00f,
            defaultWeather = WeatherType.Sunny,
        },
        // 4: Stadion RX — Zárt versenystadion lelátókkal, reflektorokkal
        new Layout
        {
            name = "Stadion RX", sceneName = "Track_4", biomeLabel = "Stadion aréna lelátókkal & reflektorokkal",
            subtitle = "Lelátógyűrű, stadionreflektorok, csíkozott gyep és aszfaltaréna", seed = 55,
            biome = BiomeType.Stadium,
            points = new[]
            {
                new Vector2(0, 0), new Vector2(175, 0), new Vector2(255, 35), new Vector2(325, -35),
                new Vector2(415, 5), new Vector2(455, 95),
                new Vector2(455, 195), new Vector2(455, 295),
                new Vector2(385, 375), new Vector2(290, 325), new Vector2(245, 420), new Vector2(150, 465),
                new Vector2(70, 390), new Vector2(-5, 455), new Vector2(-95, 420), new Vector2(-135, 325),
                new Vector2(-130, 225), new Vector2(-125, 125),
                new Vector2(-210, 65), new Vector2(-235, -35), new Vector2(-155, -110), new Vector2(-65, -75),
                new Vector2(-25, -170), new Vector2(65, -215),
                new Vector2(180, -215), new Vector2(295, -210),
                new Vector2(365, -145), new Vector2(285, -95), new Vector2(185, -115), new Vector2(95, -80),
                new Vector2(-25, -65), new Vector2(-52, -10),
            },
            startPoint = new Vector3(88, 0, 0),
            gravelRanges = new[] { 0.22f, 0.44f },
            hillHeight = 1.2f,
            jumpHeight = 0.85f,
            defaultWeather = WeatherType.Sunny,
        },
        // 5: Északi Esőerdő — Őszi vörös-narancs tajga & ködös tőzegláp
        new Layout
        {
            name = "Északi Esőerdő", sceneName = "Track_5", biomeLabel = "Ködös őszi északi tajga & vörös lomb",
            subtitle = "Őszi vörös-narancs erdő, esős mohás lápos dombok és híd", seed = 66,
            biome = BiomeType.AutumnMoor,
            points = new[]
            {
                new Vector2(0, 0), new Vector2(170, 0), new Vector2(250, -40), new Vector2(335, 15),
                new Vector2(395, 95), new Vector2(325, 175),
                new Vector2(390, 250), new Vector2(455, 325),
                new Vector2(410, 415), new Vector2(305, 430), new Vector2(245, 345), new Vector2(175, 425),
                new Vector2(85, 465), new Vector2(5, 385), new Vector2(-85, 445), new Vector2(-165, 385),
                new Vector2(-160, 285), new Vector2(-155, 185),
                new Vector2(-75, 130), new Vector2(-175, 70), new Vector2(-210, -25), new Vector2(-135, -105),
                new Vector2(-180, -195), new Vector2(-85, -250),
                new Vector2(30, -245), new Vector2(145, -240),
                new Vector2(225, -185), new Vector2(155, -110), new Vector2(60, -135), new Vector2(-30, -85), new Vector2(-55, -8),
            },
            startPoint = new Vector3(85, 0, 0),
            gravelRanges = new[] { 0.22f, 0.46f, 0.80f, 0.92f },
            hillHeight = 2.1f,
            jumpHeight = 0.90f,
            defaultWeather = WeatherType.Rainy,
        },
        // 6: Szőlőhegyi Szerpentin — Mediterrán dombvidék, szőlősorok, ciprusok & pincészetek
        new Layout
        {
            name = "Szőlőhegyi Szerpentin", sceneName = "Track_6", biomeLabel = "Toszkán szőlőhegy, ciprusok & borospincék",
            subtitle = "Aranyló szőlőhegyi teraszok, ciprussorok és boltíves borospincék", seed = 77,
            biome = BiomeType.Vineyard,
            points = new[]
            {
                new Vector2(0, 0), new Vector2(175, 0), new Vector2(260, -45), new Vector2(350, 20),
                new Vector2(300, 110), new Vector2(390, 160), new Vector2(465, 85), new Vector2(550, 140),
                new Vector2(530, 240), new Vector2(510, 340),
                new Vector2(420, 410), new Vector2(330, 330), new Vector2(250, 415), new Vector2(155, 455),
                new Vector2(65, 385), new Vector2(-20, 440), new Vector2(-110, 380),
                new Vector2(-115, 275), new Vector2(-115, 175),
                new Vector2(-205, 120), new Vector2(-245, 25), new Vector2(-175, -60), new Vector2(-90, -25),
                new Vector2(-55, -135), new Vector2(35, -205),
                new Vector2(150, -205), new Vector2(265, -200),
                new Vector2(360, -145), new Vector2(290, -80), new Vector2(185, -105), new Vector2(90, -80), new Vector2(-45, -12),
            },
            startPoint = new Vector3(88, 0, 0),
            gravelRanges = new[] { 0.18f, 0.44f, 0.68f, 0.86f },
            hillHeight = 2.4f,
            jumpCount = 2,
            jumpHeight = 0.90f,
            defaultWeather = WeatherType.Sunny,
        },
        // 7: Kikötői Aszfalt — Beton tengerparti dokk, konténerek, daruk, tenger
        new Layout
        {
            name = "Kikötői Aszfalt", sceneName = "Track_7", biomeLabel = "Tengeri rakpart, konténerek & kikötői daruk",
            subtitle = "Betonrakpart a tenger felett, színes teherkonténerek és dokkdaruk", seed = 88,
            biome = BiomeType.Harbour,
            points = new[]
            {
                new Vector2(0, 0), new Vector2(180, 0), new Vector2(265, 40), new Vector2(345, -30),
                new Vector2(445, 5), new Vector2(495, 95),
                new Vector2(485, 200), new Vector2(475, 305),
                new Vector2(400, 385), new Vector2(305, 330), new Vector2(235, 410), new Vector2(130, 425),
                new Vector2(45, 345), new Vector2(-55, 395), new Vector2(-145, 340),
                new Vector2(-145, 235), new Vector2(-145, 130),
                new Vector2(-225, 65), new Vector2(-250, -35), new Vector2(-170, -115), new Vector2(-75, -90),
                new Vector2(-20, -185), new Vector2(85, -225),
                new Vector2(205, -220), new Vector2(320, -210),
                new Vector2(390, -140), new Vector2(315, -80), new Vector2(215, -105), new Vector2(115, -80), new Vector2(-45, -12),
            },
            startPoint = new Vector3(90, 0, 0),
            gravelRanges = new float[0],
            cobbleRanges = new[] { 0.35f, 0.55f },
            hillHeight = 1.0f,
            jumpCount = 2,
            jumpHeight = 0.85f,
            defaultWeather = WeatherType.Rainy,
        },
        // 8: Vörös Kanyon — Sivatagi kanyon, sziklák & saguaro kaktuszok
        new Layout
        {
            name = "Vörös Kanyon", sceneName = "Track_8", biomeLabel = "Vörös sivatagi kanyon, homokkő & kaktuszok",
            subtitle = "Sivatagi homokkövek, saguaro kaktuszok, vörös sziklaalagút és kanyonhíd", seed = 99,
            biome = BiomeType.Desert,
            points = new[]
            {
                new Vector2(0, 0), new Vector2(175, 0), new Vector2(255, -55), new Vector2(355, -30),
                new Vector2(420, 50), new Vector2(345, 135),
                new Vector2(420, 215), new Vector2(495, 295),
                new Vector2(445, 395), new Vector2(335, 420), new Vector2(265, 335), new Vector2(185, 420),
                new Vector2(95, 470), new Vector2(15, 395), new Vector2(-75, 445), new Vector2(-160, 380),
                new Vector2(-160, 275), new Vector2(-160, 170),
                new Vector2(-80, 115), new Vector2(-180, 55), new Vector2(-220, -40), new Vector2(-145, -125),
                new Vector2(-190, -210), new Vector2(-90, -265),
                new Vector2(25, -260), new Vector2(145, -250),
                new Vector2(235, -190), new Vector2(165, -110), new Vector2(65, -135), new Vector2(-35, -80), new Vector2(-52, -8),
            },
            startPoint = new Vector3(85, 0, 0),
            gravelRanges = new[] { 0.15f, 0.85f },
            hillHeight = 2.5f,
            jumpCount = 2,
            jumpHeight = 0.95f,
            defaultWeather = WeatherType.Sunny,
        },
        // 9: Tata – Kossuth tér másolata!
        new Layout
        {
            name = "Tata – Kossuth tér", sceneName = "Track_9", biomeLabel = "Tata történelmi főtere & Öreg-tó",
            subtitle = "A tatai Kossuth tér, Kéttornyú templom, Városháza és Öreg-tó köre",
            seed = 2890,
            biome = BiomeType.TataCity,
            points = new[]
            {
                new Vector2(0, 0), new Vector2(195, 0), new Vector2(285, 25), new Vector2(310, 90),
                new Vector2(245, 145),
                new Vector2(135, 140), new Vector2(30, 140),
                new Vector2(-60, 175), new Vector2(-125, 250), new Vector2(-45, 340), new Vector2(65, 305),
                new Vector2(165, 375), new Vector2(265, 445),
                new Vector2(365, 460), new Vector2(455, 385), new Vector2(395, 285), new Vector2(495, 225),
                new Vector2(525, 125), new Vector2(520, 15),
                new Vector2(590, -85), new Vector2(525, -205), new Vector2(405, -245),
                new Vector2(285, -235), new Vector2(160, -225),
                new Vector2(55, -175), new Vector2(-35, -225), new Vector2(-135, -155), new Vector2(-115, -55), new Vector2(-55, -6),
            },
            startPoint = new Vector3(95, 0, 0),
            gravelRanges = new[] { 0.45f, 0.62f },
            cobbleRanges = new[] { 0.0f, 0.17f, 0.94f, 1.0f },
            hillHeight = 1.4f,
            jumpCount = 1,
            jumpHeight = 0.85f,
            defaultWeather = WeatherType.Sunny,
        },
        // 10: Égi Versenypálya — Lebegő autópálya magasan a felhők felett!
        new Layout
        {
            name = "Égi Versenypálya", sceneName = "Track_10", biomeLabel = "Felhők feletti széles égi pálya (leesés = robbanás)",
            subtitle = "Széles lebegő égi versenypálya a felhők között, ívhíddal és nyitott szélekkel!",
            seed = 777,
            biome = BiomeType.SkyCloud,
            width = 21.0f,
            hasTunnel = false,
            hasLakeJump = false,
            points = new[]
            {
                new Vector2(0, 0), new Vector2(185, 0), new Vector2(275, 40), new Vector2(360, -25),
                new Vector2(455, 25), new Vector2(510, 120), new Vector2(475, 225),
                new Vector2(380, 290), new Vector2(275, 240), new Vector2(185, 335),
                new Vector2(85, 385), new Vector2(-15, 325), new Vector2(-115, 370),
                new Vector2(-205, 295), new Vector2(-205, 190), new Vector2(-120, 125),
                new Vector2(-215, 65), new Vector2(-245, -45), new Vector2(-155, -135),
                new Vector2(-60, -100), new Vector2(-15, -205), new Vector2(95, -245),
                new Vector2(215, -235), new Vector2(335, -215),
                new Vector2(395, -135), new Vector2(305, -80), new Vector2(195, -105), new Vector2(95, -75), new Vector2(-45, -8),
            },
            startPoint = new Vector3(92, 0, 0),
            gravelRanges = new float[0],
            cobbleRanges = new float[0],
            hillHeight = 2.6f,
            jumpCount = 4,
            jumpHeight = 1.40f,
            defaultWeather = WeatherType.Sunny,
        },
        // 11: Tata Öreg-tó — a mellékelt térkép pontos körvonala körbe a tó körül!
        new Layout
        {
            name = "Tata Öreg-tó", sceneName = "Track_11", biomeLabel = "Valódi tatai Öreg-tó, Óváros, Kertváros & Kálvária-domb",
            subtitle = "Körbe az Öreg-tó partján: házak, erdők, Koccintós-dobáló csövesek és sétáló nyugdíjasok!",
            seed = 888,
            biome = BiomeType.TataLake,
            width = 16.5f,
            hasBridge = false,
            hasTunnel = false,
            hasLakeJump = false,
            points = new[]
            {
                // Északi part (Tata belváros / vár-sétány, rajt-cél)
                new Vector2(-115, 290), new Vector2(-45, 315), new Vector2(35, 308), new Vector2(105, 260),
                // Keleti part (Kertváros vonala)
                new Vector2(165, 198), new Vector2(215, 132), new Vector2(238, 52), new Vector2(228, -34),
                new Vector2(212, -112), new Vector2(246, -182), new Vector2(238, -242),
                // Délkelet (Által-ér kanyar)
                new Vector2(204, -286), new Vector2(138, -298), new Vector2(72, -268), new Vector2(18, -238),
                // Délnyugat (Remeteség / Fácánoskert)
                new Vector2(-48, -206), new Vector2(-112, -152), new Vector2(-158, -76), new Vector2(-168, 12),
                // Nyugati part (Kálvária-domb / Óváros)
                new Vector2(-152, 92), new Vector2(-134, 162), new Vector2(-158, 224), new Vector2(-142, 268),
            },
            startPoint = new Vector3(-40, 0, 314),
            gravelRanges = new[] { 0.42f, 0.72f },
            cobbleRanges = new[] { 0.0f, 0.14f, 0.90f, 1.0f },
            hillHeight = 0.6f,
            jumpCount = 0,
            jumpHeight = 0f,
            defaultWeather = WeatherType.Sunny,
        },
        // 12: Rick és Morty – Multiverzum (Rickék háza -> Froopyland -> Microverse -> Citadella -> Gazorpazorp -> Sikító Nap -> Rickék háza!)
        new Layout
        {
            name = "Rick és Morty", sceneName = "Track_12",
            biomeLabel = "Rickék háza + 5 portállal összekötött dimenzió",
            subtitle = "Froopyland, Microverse, Citadella, Gazorpazorp és a Sikító Nap Földje!",
            seed = 137,
            biome = BiomeType.RickMorty,
            width = 18.0f,
            hasBridge = false,
            hasTunnel = false,
            hasLakeJump = false,
            points = new[] { new Vector2(0, -75), new Vector2(0, 35), new Vector2(0, 110) },
            startPoint = new Vector3(0, 0, 35),
            gravelRanges = new float[0],
            cobbleRanges = new float[0],
            hillHeight = 0f,
            jumpCount = 0,
            jumpHeight = 0f,
            defaultWeather = WeatherType.Sunny,
        },
    };
}
