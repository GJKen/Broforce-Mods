using BroMakerLib;
using BroMakerLib.Cutscenes;
using HarmonyLib;
using UnityEngine;

namespace JotabroMod
{
    // Both layers use the same canvas and inherit the native intro transform.
    internal sealed class IntroPortrait : MonoBehaviour
    {
        private Renderer hero;
        private GameObject stand;
        private Material standMaterial;
        private Mesh standMesh;
        private float elapsed;
        private float pixelSize;

        internal void Begin(Renderer heroRenderer, string path)
        {
            Release();
            hero = heroRenderer;
            elapsed = 0f;
            pixelSize = hero.GetComponent<SpriteSM>().width / 192f;
            stand = new GameObject("Jotabro intro Star Platinum");
            stand.layer = hero.gameObject.layer;
            stand.transform.SetParent(hero.transform, false);
            // Own the vertex colors so the fade can use the native shader.
            standMesh = Object.Instantiate(hero.GetComponent<MeshFilter>().sharedMesh);
            stand.AddComponent<MeshFilter>().sharedMesh = standMesh;
            MeshRenderer renderer = stand.AddComponent<MeshRenderer>();
            renderer.sortingLayerID = hero.sortingLayerID;
            // A lower order also puts the stand behind the upper letterbox.
            // Keep the native order; Refresh places it behind Jotabro in world Z.
            renderer.sortingOrder = hero.sortingOrder;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            // Use the foreground's actual material: sprite premultiplied alpha
            // and native particle alpha differ when cameras compose the intro.
            standMaterial = new Material(hero.sharedMaterial);
            standMaterial.mainTexture = ResourcesController.GetTexture(path, "intro-stand.png");
            standMaterial.mainTexture.filterMode = FilterMode.Point;
            standMaterial.mainTexture.wrapMode = TextureWrapMode.Clamp;
            renderer.sharedMaterial = standMaterial;
            Refresh();
        }

        private void LateUpdate()
        {
            if (stand == null) return;
            elapsed += Time.deltaTime;
            Refresh();
        }

        private void Refresh()
        {
            float phase = Mathf.Clamp01((elapsed - 0.35f) / 0.95f);
            float blend = phase * phase * (3f - 2f * phase);
            stand.transform.localPosition = new Vector3(24f * pixelSize * (1f - blend), 0f, 0f);
            // Native entrance tilt turns a local X slide into world Z motion.
            // Keep the translated quad behind the hero for the entire slide.
            Vector3 position = stand.transform.position;
            position.z = hero.transform.position.z + 0.001f;
            stand.transform.position = position;
            Color[] colors = hero.GetComponent<MeshFilter>().sharedMesh.colors;
            for (int index = 0; index < colors.Length; index++) colors[index].a *= blend;
            standMesh.colors = colors;
        }

        private void OnDisable()
        {
            Release();
        }

        private void OnDestroy()
        {
            Release();
        }

        private void Release()
        {
            if (stand != null)
            {
                stand.SetActive(false);
                Object.Destroy(stand);
                stand = null;
            }
            if (standMaterial != null)
            {
                Object.Destroy(standMaterial);
                standMaterial = null;
            }
            if (standMesh != null)
            {
                Object.Destroy(standMesh);
                standMesh = null;
            }
        }
    }

    // BroMaker installs these patches when it loads the character assembly,
    // so menu replays also work before a Jotabro instance has spawned.
    [HarmonyPatch(typeof(CutsceneIntroRoot), "OnLoadComplete")]
    internal static class IntroPortraitPatch
    {
        [HarmonyAfter("BroMakerLib")]
        private static void Postfix(CutsceneIntroRoot __instance, CutsceneIntroData ____curIntroData)
        {
            CustomIntroCutscene intro = CustomCutsceneController.cutsceneToLoad;
            if (intro == null || intro.heading != "Jotabro" || intro.spritePath != "intro-portrait.png" ||
                ____curIntroData == null || ____curIntroData.spriteTexture !=
                ResourcesController.GetTexture(intro.path, intro.spritePath)) return;
            Renderer renderer = __instance.spriteRenderer;
            IntroPortrait portrait = renderer.GetComponent<IntroPortrait>();
            if (portrait == null) portrait = renderer.gameObject.AddComponent<IntroPortrait>();
            portrait.Begin(renderer, intro.path);
        }
    }
}
