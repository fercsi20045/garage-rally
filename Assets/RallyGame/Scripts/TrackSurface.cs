using UnityEngine;

// Egy pályafelület adatai: tapadás és az ezen elérhető végsebesség.
// Ahol nincs TrackSurface (fű, rézsű), ott a CarController "fű" értékei érvényesek.
public class TrackSurface : MonoBehaviour
{
    public string surfaceName = "Aszfalt";
    [Range(0.2f, 1.5f)] public float grip = 1f;
    public float maxSpeedKmh = 185f;
    public bool isGravel;
    public bool isKerb;
}
