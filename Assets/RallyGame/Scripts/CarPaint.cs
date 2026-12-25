using UnityEngine;

// A CarStyle alkalmazása egy autóra, plusz dinamikus fékfény / fényszóró frissítés futás közben.
public static class CarPaint
{
    static readonly int BrakeId = Shader.PropertyToID("_BrakeIntensity");
    static readonly int HeadlightId = Shader.PropertyToID("_HeadlightIntensity");

    public static void Apply(GameObject car, CarStyle s, bool withSeatedDriver = true)
    {
        CarModels.Apply(car, s, withSeatedDriver);
    }

    public static void SetLights(GameObject car, float brakeIntensity, float headlightIntensity)
    {
        var body = CarModels.FindDeep(car.transform, "body");
        if (!body) return;
        foreach (var r in body.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.sharedMaterial == null) continue;
            if (r.sharedMaterial.HasProperty(BrakeId)) r.sharedMaterial.SetFloat(BrakeId, brakeIntensity);
            if (r.sharedMaterial.HasProperty(HeadlightId)) r.sharedMaterial.SetFloat(HeadlightId, headlightIntensity);
        }
    }
}
