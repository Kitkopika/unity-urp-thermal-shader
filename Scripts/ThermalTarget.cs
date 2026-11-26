using UnityEngine;

public class ThermalTarget : MonoBehaviour
{
    [Header("Thermal Signature")]
    [SerializeField] private string displayName = "";
    [SerializeField] private float baseTemperatureC = 37.0f;
    [SerializeField] private float spatialVariationC = 0.8f;
    [SerializeField] private float noiseScale = 1.5f;

    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? gameObject.name : displayName;
    public float BaseTemperatureC => baseTemperatureC;

    public void SetTemperature(float baseTempC, float variationC = -1f, string customDisplayName = null)
    {
        baseTemperatureC = baseTempC;
        if (variationC >= 0f) spatialVariationC = variationC;
        if (customDisplayName != null) displayName = customDisplayName;
    }

    public float SampleTemperatureAt(Vector3 worldPoint)
    {
        if (spatialVariationC <= 0f) return baseTemperatureC;
        float n = Mathf.PerlinNoise(
            worldPoint.x * noiseScale + 13.7f,
            (worldPoint.y + worldPoint.z) * noiseScale + 29.3f
        );
        return baseTemperatureC + (n - 0.5f) * 2f * spatialVariationC;
    }
}
