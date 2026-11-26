# Unity URP Thermal Shader & Temperature Base

FLIR-style Universal Render Pipeline (URP) thermal vision Shader Graphs, materials, and a UI-free C# temperature sampling base (`ThermalTarget` + `ThermalSampler`) for reading the temperature of any object or world spot.

> **Scope:** Contains only the shaders, materials, URP renderer setup/toggle scripts, and UI-free temperature API. Bring your own scene, character controller, and HUD/UI.

---

## Contents

```text
Shaders/
  SG_ThermalFullscreen.shadergraph   # 9-tap blurred fullscreen thermal pass + 7-stop FLIR palette
  SG_ThermalHotObject.shadergraph    # Fresnel + Gradient Noise heat-signature shader for hot objects
Materials/
  M_ThermalFullscreen.mat            # Fullscreen pass material (_BlurRadius, _HeatGain)
  M_ThermalHotObject.mat             # Override material for hot objects (_HeatLevel)
Scripts/
  ThermalTarget.cs                   # Per-object temperature signature & world-spot noise sampler
  ThermalSampler.cs                  # UI-free raycast / object / spot temperature query API
  ThermalCameraController.cs         # Runtime toggle for the URP thermal renderer features
Editor/
  ThermalRendererSetup.cs            # Auto-creates ThermalHot layer & configures URP RendererData
```

---

## Requirements

- Unity 6 / URP (`com.unity.render-pipelines.universal` + `com.unity.shadergraph`)
- Supports both the new Input System (`ENABLE_INPUT_SYSTEM`) and legacy Input Manager (`ENABLE_LEGACY_INPUT_MANAGER`)

---

## Quick Setup in Your Unity URP Project

1. Copy this repository's folders (`Shaders/`, `Materials/`, `Scripts/`, `Editor/`) into your project's `Assets/` directory (for example `Assets/ThermalShader/`).
2. In Unity's top menu, click **`Tools > Thermal Camera > Setup Renderer Features`**.
   - Creates the `ThermalHot` layer if missing.
   - Adds `ThermalHotPass` (`RenderObjects` overriding layer `ThermalHot` with `M_ThermalHotObject.mat`) and `ThermalFullscreenPass` (`FullScreenPassRendererFeature` using `M_ThermalFullscreen.mat`) to your `UniversalRendererData` assets.
3. Set any hot object's **Layer** to **`ThermalHot`** so it glows orange/yellow/white in thermal view.
4. *(Optional)* Add **`ThermalCameraController`** to your camera, assign your `UniversalRendererData` asset(s) in the **Renderers** list, and press **`T`** in Play Mode (or call `SetThermalEnabled(bool)` from code) to toggle thermal vision.
5. *(Tip)* For a cold night background instead of a bright skybox horizon, set your Camera's **Background Type** to **Solid Color** with a dark color (e.g. `#050814`).

---

## How to Add Temperature to an Object

Attach **`ThermalTarget`** to any `GameObject` that has a `Collider` (or a parent `GameObject` whose children have colliders):

1. Select the `GameObject` in the Hierarchy.
2. **Add Component → `ThermalTarget`**.
3. Configure in the Inspector:
   - **`Display Name`**: Label returned when sampled (defaults to `gameObject.name` if left blank).
   - **`Base Temperature C`**: Base temperature in °C (e.g., `37.2` for a character, `62.5` for a hot barrel, `19.4` for a cold crate).
   - **`Spatial Variation C`**: Perlin noise variation (`±°C`) across the object's surface so different spots read slightly different temperatures (`0` for a flat constant reading).
   - **`Noise Scale`**: Frequency of the spatial temperature variation.

### Adding `ThermalTarget` via Code

```csharp
var target = gameObject.AddComponent<ThermalTarget>();
target.SetTemperature(baseTempC: 48.0f, variationC: 1.2f, customDisplayName: "Engine Core");
```

---

## How to Read Temperature of a Spot, Position, or Object

Use the static **`ThermalSampler`** API from any script and pass the returned **`ThermalSample`** to your own HUD, crosshair, tooltip, or gameplay logic.

### 1. Read Temperature at a Screen Spot (Crosshair or Mouse Cursor)

```csharp
using UnityEngine;

public class MySpotReader : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;

    void Update()
    {
        // Center of the screen (crosshair)
        Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        ThermalSample sample = ThermalSampler.SampleScreenPoint(targetCamera, screenCenter);

        if (sample.HasHit)
        {
            Debug.Log($"{sample.TargetName}: {sample.TemperatureCelsius:F1} °C ({sample.TemperatureFahrenheit:F1} °F) at {sample.WorldPosition}");
        }
    }
}
```

### 2. Read Temperature Along Any World Ray

```csharp
Ray ray = new Ray(sensorOrigin.position, sensorOrigin.forward);
ThermalSample sample = ThermalSampler.SampleRay(ray, maxDistance: 100f);
```

### 3. Read Temperature of a Specific Object or World Spot on That Object

```csharp
// Sample at a specific world coordinate on the object
float spotTempC = ThermalSampler.SampleObjectTemperature(targetGameObject, hitWorldPoint);

// Or sample at the object's transform position
float objTempC = ThermalSampler.SampleObjectTemperature(targetGameObject);
```

### 4. Read Ambient Temperature at Any World Position (No Collider Needed)

```csharp
float ambientC = ThermalSampler.SampleAmbientAt(worldPosition, defaultAmbientTempC: 19.5f);
```

### `ThermalSample` Fields

| Field | Type | Description |
|---|---|---|
| `HasHit` | `bool` | `true` if a collider was hit; `false` if pointing at open sky |
| `TargetName` | `string` | `ThermalTarget.DisplayName`, collider object name, or `"Sky / Ambient"` |
| `TemperatureCelsius` | `float` | Sampled temperature in °C |
| `TemperatureFahrenheit` | `float` | Computed temperature in °F |
| `WorldPosition` | `Vector3` | Hit point in world space |
| `Distance` | `float` | Distance from ray origin in meters |

> Objects with a `Collider` that do **not** have a `ThermalTarget` component automatically fall back to `defaultAmbientTempC` (`19.5 °C` ± spatial variation).

---

## Tuning the Shader Look

- **`M_ThermalFullscreen.mat`**
  - `Blur Radius` (`_BlurRadius`, default `0.0075`): Controls thermal lens softness / edge blur (`0` = sharp, `0.006–0.012` = FLIR sensor softness).
  - `Heat Gain` (`_HeatGain`, default `1.25`): Scales scene luminance into the FLIR color gradient.
- **`M_ThermalHotObject.mat`**
  - `Heat Level` (`_HeatLevel`, default `1.02`): Controls how hot `ThermalHot`-layer objects render before the fullscreen gradient pass.
