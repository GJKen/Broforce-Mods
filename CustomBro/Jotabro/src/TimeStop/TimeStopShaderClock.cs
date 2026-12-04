using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace JotabroMod
{
    // Unity uploads built-in _Time from UnityPerCamera at draw time, overriding
    // global vectors/command buffers. Shader copies retain the original GPU
    // instructions but bind their time input to our private buffer and _JNow.
    public sealed class TimeStopShaderClock : MonoBehaviour
    {
        private static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
        private readonly Dictionary<Shader, Shader> originals = new Dictionary<Shader, Shader>();
        private WorldShaderTime clock;
        private float scanAt;

        internal static void Ensure()
        {
            CameraController owner = CameraController.instance;
            if (owner == null) return;
            TimeStopShaderClock component = owner.GetComponent<TimeStopShaderClock>();
            if (component == null) component = owner.gameObject.AddComponent<TimeStopShaderClock>();
            component.RefreshMaterials();
        }

        private void Awake()
        {
            clock = new WorldShaderTime(Time.timeSinceLevelLoad);
            if (shaders.Count != 0) return;
            string directory = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "shaders");
            foreach (string name in new string[] { "ScrollingTendrils2", "CloudTendrils", "Laserbeam", "PixelExplosion" })
            {
                AssetBundle bundle = AssetBundle.LoadFromFile(Path.Combine(directory, name + ".assetbundle"));
                Shader shader = bundle.LoadAllAssets<Shader>()[0];
                shader.hideFlags = HideFlags.DontUnloadUnusedAsset;
                shaders.Add((name == "PixelExplosion" ? "Unlit/" : "Custom/") + name, shader);
                bundle.Unload(false);
            }
        }

        private void OnEnable()
        {
            Camera.onPreCull += PrepareCamera;
        }

        private void PrepareCamera(Camera camera)
        {
            clock.Advance(Time.timeSinceLevelLoad, TimeStopController.Active);
            float time = clock.Value;
            Shader.SetGlobalVector("_JNow", new Vector4(time / 20f, time, time * 2f, time * 3f));
            // Include materials loaded after casting (boss phases/new effects).
            // Existing replacements keep their continuous clock after recovery.
            // Discover new materials during a stop and at the next cast, without
            // doing full resource searches in normal gameplay or on a world-scan frame.
            if (TimeStopController.Active && Time.realtimeSinceStartup >= scanAt &&
                TimeStopController.LastWorldScanFrame != Time.frameCount)
            {
                RefreshMaterials();
                scanAt = Time.realtimeSinceStartup + 0.25f;
            }
        }

        private void RefreshMaterials()
        {
            foreach (Material material in Resources.FindObjectsOfTypeAll<Material>())
            {
                Shader replacement;
                if (material.shader == null || !shaders.TryGetValue(material.shader.name, out replacement)) continue;
                if (!originals.ContainsKey(replacement)) originals.Add(replacement, material.shader);
                material.shader = replacement;
            }
        }

        private void OnDisable()
        {
            Camera.onPreCull -= PrepareCamera;
            // Include material instances cloned from a replaced shared material.
            foreach (Material material in Resources.FindObjectsOfTypeAll<Material>())
            {
                Shader original;
                if (material.shader != null && originals.TryGetValue(material.shader, out original))
                    material.shader = original;
            }
            originals.Clear();
        }
    }
}
