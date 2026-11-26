using UnityEngine;

namespace JotaroMod
{
    // Native distortion and AmplifyColor shaders are already shipped in the game.
    // Runtime LUTs avoid needing a Unity Editor or distributing extracted assets.
    public sealed class TimeStopVisual : MonoBehaviour
    {
        private AmplifyColorEffect colorEffect;
        private Texture2D frozenLut;
        private Texture2D invertedLut;
        private float elapsed;
        private float remaining = TimeStopController.Duration;
        private float releaseTime = -1f;
        private bool cleaned;
        private Vector3 origin;

        internal static TimeStopVisual Create(Vector3 position)
        {
            ColorShiftController colors = FindObjectOfType<ColorShiftController>();
            Camera camera = colors != null && colors.effectScript != null ?
                colors.effectScript.GetComponent<Camera>() : Camera.main;
            if (camera == null) return null;
            TimeStopVisual visual = camera.gameObject.AddComponent<TimeStopVisual>();
            visual.origin = position;
            visual.frozenLut = CreateLut(false);
            visual.invertedLut = CreateLut(true);
            visual.colorEffect = camera.gameObject.AddComponent<AmplifyColorEffect>();
            visual.colorEffect.UseVolumes = false;
            visual.colorEffect.LutBlendTexture = visual.invertedLut;
            visual.colorEffect.BlendAmount = 0f;
            visual.Pulse(position);
            return visual;
        }

        internal void SetRemaining(float value) { remaining = value; }

        internal void Release()
        {
            if (releaseTime >= 0f) return;
            releaseTime = 0f;
            colorEffect.LutBlendTexture = invertedLut;
            Pulse(origin);
        }

        private void Update()
        {
            if (PauseController.pauseStatus != PauseStatus.UnPaused || Time.timeScale <= 0f) return;
            float step = Time.unscaledDeltaTime;
            elapsed += step;
            if (releaseTime >= 0f)
            {
                releaseTime += step;
                colorEffect.BlendAmount = 1f - Mathf.Clamp01(releaseTime / 0.22f);
                if (releaseTime >= 0.22f) Destroy(this);
                return;
            }
            colorEffect.LutBlendTexture = elapsed < 0.12f ? invertedLut : frozenLut;
            colorEffect.BlendAmount = Mathf.Clamp01(elapsed / 0.06f);
        }

        private void OnGUI()
        {
            if (releaseTime >= 0f || PauseController.pauseStatus != PauseStatus.UnPaused) return;
            Color previous = GUI.color;
            GUI.color = new Color(0.86f, 0.78f, 1f, 0.95f);
            GUI.Label(new Rect(Screen.width / 2f - 55f, 28f, 140f, 28f),
                "TIME STOP  " + remaining.ToString("0.0") + "s");
            GUI.color = previous;
        }

        private void Pulse(Vector3 position)
        {
            if (EffectsController.instance == null) return;
            DistortionGrow pulse = EffectsController.CreateEffect(
                EffectsController.instance.distortionWobbleLargeGrowPrefab,
                position.x, position.y, 0f, 0f);
            pulse.gameObject.AddComponent<TimeStopPulse>();
            pulse.alpha = 1.5f;
            pulse.growRate = 1355f;
            pulse.growRateLerpDecrease = 0.1f;
        }

        private static Texture2D CreateLut(bool inverted)
        {
            Texture2D lut = new Texture2D(1024, 32, TextureFormat.RGB24, false, true);
            lut.name = inverted ? "Jotaro-Inverted" : "Jotaro-Frozen";
            lut.hideFlags = HideFlags.HideAndDontSave;
            lut.wrapMode = TextureWrapMode.Clamp;
            lut.filterMode = FilterMode.Bilinear;
            Color[] colors = new Color[32768];
            for (int blue = 0; blue < 32; blue++)
                for (int green = 0; green < 32; green++)
                    for (int red = 0; red < 32; red++)
                    {
                        float r = red / 31f, g = green / 31f, b = blue / 31f;
                        float gray = 0.299f * r + 0.587f * g + 0.114f * b;
                        colors[blue * 32 + green * 1024 + red] = inverted ?
                            new Color(1f - r, 1f - g, 1f - b) :
                            new Color(gray * 0.72f + r * 0.12f + 0.06f,
                                gray * 0.60f + g * 0.10f + 0.035f,
                                gray * 0.88f + b * 0.12f + 0.08f);
                    }
            lut.SetPixels(colors);
            lut.Apply(false, true);
            return lut;
        }

        private void OnDestroy()
        {
            if (cleaned) return;
            cleaned = true;
            if (colorEffect != null)
            {
                colorEffect.enabled = false;
                Destroy(colorEffect);
            }
            if (frozenLut != null) Destroy(frozenLut);
            if (invertedLut != null) Destroy(invertedLut);
        }
    }

    // The activation ripple keeps moving while other native effects are frozen.
    public sealed class TimeStopPulse : MonoBehaviour
    {
        private void OnDisable() { Destroy(this); }
    }
}
