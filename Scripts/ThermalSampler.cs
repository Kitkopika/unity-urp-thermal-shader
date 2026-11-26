using UnityEngine;

public struct ThermalSample
{
    public bool HasHit;
    public string TargetName;
    public float TemperatureCelsius;
    public float TemperatureFahrenheit => TemperatureCelsius * 9f / 5f + 32f;
    public Vector3 WorldPosition;
    public float Distance;
}

public static class ThermalSampler
{
    public static ThermalSample SampleScreenPoint(
        Camera camera,
        Vector2 screenPosition,
        float maxDistance = 200f,
        float defaultAmbientTempC = 19.5f,
        float skyTempC = 12.0f,
        LayerMask? layerMask = null)
    {
        if (camera == null)
        {
            return new ThermalSample
            {
                HasHit = false,
                TargetName = "None",
                TemperatureCelsius = skyTempC,
                WorldPosition = Vector3.zero,
                Distance = 0f,
            };
        }

        Ray ray = camera.ScreenPointToRay(screenPosition);
        return SampleRay(ray, maxDistance, defaultAmbientTempC, skyTempC, layerMask);
    }

    public static ThermalSample SampleRay(
        Ray ray,
        float maxDistance = 200f,
        float defaultAmbientTempC = 19.5f,
        float skyTempC = 12.0f,
        LayerMask? layerMask = null)
    {
        int mask = layerMask.HasValue ? layerMask.Value.value : Physics.DefaultRaycastLayers;
        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, mask))
        {
            return SampleHit(hit, defaultAmbientTempC);
        }

        return new ThermalSample
        {
            HasHit = false,
            TargetName = "Sky / Ambient",
            TemperatureCelsius = skyTempC,
            WorldPosition = ray.GetPoint(50f),
            Distance = maxDistance,
        };
    }

    public static ThermalSample SampleHit(RaycastHit hit, float defaultAmbientTempC = 19.5f)
    {
        var thermalTarget = hit.collider.GetComponentInParent<ThermalTarget>();
        if (thermalTarget != null)
        {
            return new ThermalSample
            {
                HasHit = true,
                TargetName = thermalTarget.DisplayName,
                TemperatureCelsius = thermalTarget.SampleTemperatureAt(hit.point),
                WorldPosition = hit.point,
                Distance = hit.distance,
            };
        }

        return new ThermalSample
        {
            HasHit = true,
            TargetName = hit.collider.gameObject.name,
            TemperatureCelsius = SampleAmbientAt(hit.point, defaultAmbientTempC),
            WorldPosition = hit.point,
            Distance = hit.distance,
        };
    }

    public static float SampleObjectTemperature(GameObject target, Vector3? worldSpot = null, float defaultAmbientTempC = 19.5f)
    {
        if (target == null) return defaultAmbientTempC;
        Vector3 point = worldSpot ?? target.transform.position;
        var thermalTarget = target.GetComponentInParent<ThermalTarget>();
        return thermalTarget != null
            ? thermalTarget.SampleTemperatureAt(point)
            : SampleAmbientAt(point, defaultAmbientTempC);
    }

    public static float SampleAmbientAt(Vector3 worldPoint, float defaultAmbientTempC = 19.5f)
    {
        float n = Mathf.PerlinNoise(worldPoint.x * 0.8f + 5.1f, worldPoint.z * 0.8f + 9.2f);
        return defaultAmbientTempC + (n - 0.5f) * 1.4f;
    }
}
