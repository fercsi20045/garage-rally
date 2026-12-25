using UnityEngine;

// A játékos irányítása: támogatja az 1 fős és a max. 4 fős osztott képernyős módot is.
[RequireComponent(typeof(CarController))]
public class PlayerDriver : MonoBehaviour
{
    public int playerIndex;
    public int totalHumans = 1;

    CarController car;

    void Awake() => car = GetComponent<CarController>();

    void Update()
    {
        car.input = RallyInput.GetCarInput(playerIndex, totalHumans);
    }
}
