# Garage Rally

Unity `6000.7.0f1` (URP `17.7.0`) alapú rallycross és árkád versenyjáték egyjátékos karrier-, időfutam-, bajnokság- és 2–4 fős osztott képernyős móddal.

## Játék letöltése és indítása (Windows)
1. Töltsd le a legfrissebb **GitHub Release** csomagot (`GarageRally-v1.1.4-win64.zip`).
2. Csomagold ki egy tetszőleges mappába.
3. Indítsd el a **`Jatek Inditasa.bat`** vagy a **`Jatek Inditasa Fullscreen.bat`** fájlt (vagy közvetlenül a `Build/GarageRally.exe`-t).

## Főbb jellemzők (v1.1.4)
- **13 egyedi pálya:** köztük **Tata – Kossuth tér**, **Tata Öreg-tó** (csövesekkel, sétáló nyugdíjasokkal), **Égi Versenypálya** (keresztben repülő vadludakkal) és **Rick és Morty – Multiverzum** (Rickék háza rajt/cél + **Froopyland**, **Microverse**, **Citadel of Ricks**, **Gazorpazorp** és **Screaming Sun Earth**, kör alakú zöld portálokkal összekötve).
- **7 vizuális grafikai effekt minden pályán:** normal map repedések sziklákon, roughness map króm/rozsda elkülönítés, ambient occlusion, lágy ellenfényű árnyékok zászlókon, valós idejű planar reflection, animált víz-kausztika elmerült sziklákon és Fresnel élfény.
- **2–4 fős osztott képernyő + 1–4 kontroller támogatás:** egyéni kontroller-hozzárendelés, menünavigáció és garázs forgatás kontrollerrel, ügyesebb AI botokkal (`Kezdő`, `Haladó`, `Profi`), valamint 10 mp-es befutó visszaszámlálással az első célba érés után.
- **Garázs & testreszabás:** egyedi fényezés, minták, spoiler, felnik, versenyző-avatárok és járművek (`Szellemirtók Ecto-1`, `Rick űrhajója` Morty portál-szökéssel, `Batmobil (1966)` Robinnal, `Rendőrautó`, `Zuhanykád`, `Stricis Lowrider`, `Halottaskocsi`, `Vadász Terepjáró`, `Fortnite Battle Bus`, `Bevásárlókocsi`, `Babajáróka`, `Formula Apex F1`, rally-, drift- és GT-gépjárművek).
- **Felvehető `?` dobozok:** `Speedy Gonzales`, `Varázsgomba`, `Cigaretta Bagaretta`, `Rakéta` (1 kattintás = 1 db, hosszan nyomva = össztűz, hátrafelé is), `Követő rakéta`, `Közlekedési bója`, `Pajzs`, `Olajos hordó`, `Űrlény csészealj` (utolsó 2 helyezettnek, nem az utolsó körben, 5% eséllyel).

## Irányítás
| Művelet | Kontroller (1–4. játékos) | 1. játékos billentyűzet |
| :--- | :--- | :--- |
| **Gáz / Fék (analóg)** | `RT` / `LT` | `W` / `S` |
| **Kormányzás** | `Bal kar` / `D-Pad` | `A` / `D` |
| **Kézifék / Drift** | `A` | `Space` |
| **Boost / Nitro** | `LB` | `Bal Shift` |
| **Tárgy aktiválás** | `X` (lefelé tartva: hátrafelé) | `E` |
| **Hátranézés (tartva)** | `RB` / `D-Pad Fel` | `C` |
| **Visszaállás pályára** | `Y` | `R` |
| **Garázs autóforgatás** | `Jobb kar` | `Bal egérgomb húzás` |
| **Teljes képernyő** | — | `F11` / `Alt+Enter` |

## Fejlesztés és visszatöltés (Contributor útmutató)
1. **Klónozd vagy forkold** a repót:
   ```bash
   git clone https://github.com/fercsi20045/garage-rally.git
   ```
2. Nyisd meg a mappát **Unity Hub**-ból **`6000.7.0f1`** verzióval (szükség esetén a `Rally → Pályák és menü felépítése` vagy `Rally → Rick és Morty pálya (Track_12) felépítése` menüponttal újraépíthetők a pályák).
3. Készíts egy új ágat, módosítsd és commitold a változtatásokat:
   ```bash
   git checkout -b sajat-fejlesztes
   git add -A
   git commit -m "Fejlesztés leírása"
   git push -u origin sajat-fejlesztes
   ```
4. Nyiss **Pull Request**-et a GitHubon a `main` ágba (vagy ha a repó tulajdonosa hozzáadott `Settings → Collaborators` alatt, közvetlenül is pusholhatsz).
