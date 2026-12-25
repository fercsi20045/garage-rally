// Egy autó vezérlő jelei (játékostól vagy gépi ellenféltől).
[System.Serializable]
public struct CarInput
{
    public float throttle;
    public float brake;
    public float steer;
    public bool handbrake;
    public bool boost;
}
