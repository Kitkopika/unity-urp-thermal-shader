using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ThermalCameraController : MonoBehaviour
{
    [Header("Thermal Pipeline")]
    [SerializeField] private List<UniversalRendererData> renderers = new List<UniversalRendererData>();
    [SerializeField] private string hotPassFeatureName = "ThermalHotPass";
    [SerializeField] private string fullscreenFeatureName = "ThermalFullscreenPass";
    [SerializeField] private bool startThermalEnabled = true;

    [Header("Optional Input Toggle")]
    [SerializeField] private bool enableKeyboardToggle = true;
    [SerializeField] private KeyCode legacyToggleKey = KeyCode.T;

    public bool IsThermalEnabled { get; private set; }

    private void OnEnable()
    {
        SetThermalEnabled(startThermalEnabled);
    }

    private void Update()
    {
        if (!enableKeyboardToggle) return;

        bool pressed = false;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null && kb.tKey.wasPressedThisFrame) pressed = true;
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(legacyToggleKey)) pressed = true;
#endif
        if (pressed)
        {
            ToggleThermal();
        }
    }

    public void ToggleThermal()
    {
        SetThermalEnabled(!IsThermalEnabled);
    }

    public void SetThermalEnabled(bool enabled)
    {
        IsThermalEnabled = enabled;
        for (int i = 0; i < renderers.Count; i++)
        {
            var r = renderers[i];
            if (r == null) continue;
            var features = r.rendererFeatures;
            for (int j = 0; j < features.Count; j++)
            {
                var f = features[j];
                if (f == null) continue;
                if (f.name == hotPassFeatureName || f.name == fullscreenFeatureName)
                {
                    f.SetActive(enabled);
                }
            }
            r.SetDirty();
        }
    }
}
