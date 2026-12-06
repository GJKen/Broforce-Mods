using System.Reflection;
using System.IO;
using BroMakerLib;
using BroMakerLib.Menus;
using BroMakerLib.Storages;
using HarmonyLib;
using RocketLib.Menus.Elements;
using UnityEngine;

namespace JotabroMod
{
    [HarmonyPatch(typeof(CustomBrosDetailMenu), "GetCutsceneTexture")]
    internal static class MenuPortrait
    {
        private static readonly FieldInfo SpriteObjectField =
            typeof(ImageElement).GetField("spriteGO", BindingFlags.Instance | BindingFlags.NonPublic);

        private static void Postfix(StoredHero storedHero, ImageElement ___avatarImage)
        {
            ClearOverlay(___avatarImage);
            if (storedHero.name != "Jotabro") return;

            string path = storedHero.GetInfo().path;
            Texture2D portrait = CreateComposite(path);
            if (portrait == null) return;

            ___avatarImage.Texture = portrait;
            ___avatarImage.Render();
            GameObject spriteObject = GetSpriteObject(___avatarImage);
            if (spriteObject == null)
            {
                Object.Destroy(portrait);
                return;
            }

            MenuPortraitLayer layer = spriteObject.GetComponent<MenuPortraitLayer>();
            if (layer == null) layer = spriteObject.AddComponent<MenuPortraitLayer>();
            layer.Set(portrait);
        }

        private static void ClearOverlay(ImageElement image)
        {
            GameObject spriteObject = GetSpriteObject(image);
            if (spriteObject == null) return;
            MenuPortraitLayer layer = spriteObject.GetComponent<MenuPortraitLayer>();
            if (layer != null) layer.Clear();
        }

        private static GameObject GetSpriteObject(ImageElement image)
        {
            return SpriteObjectField == null ? null : SpriteObjectField.GetValue(image) as GameObject;
        }

        private static Texture2D CreateComposite(string path)
        {
            Texture2D foreground = null;
            Texture2D background = null;
            try
            {
                foreground = LoadReadableTexture(path, "intro-portrait.png");
                background = LoadReadableTexture(path, "intro-stand.png");
                if (foreground.width != background.width || foreground.height != background.height) return null;

                Color32[] foregroundPixels = foreground.GetPixels32();
                Color32[] backgroundPixels = background.GetPixels32();
                Color32[] pixels = new Color32[foregroundPixels.Length];
                for (int i = 0; i < pixels.Length; i++)
                {
                    float foregroundAlpha = foregroundPixels[i].a / 255f;
                    float backgroundAlpha = backgroundPixels[i].a / 255f;
                    float alpha = foregroundAlpha + backgroundAlpha * (1f - foregroundAlpha);
                    if (alpha <= 0f)
                    {
                        pixels[i] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float inverseAlpha = 1f / alpha;
                    float backgroundWeight = backgroundAlpha * (1f - foregroundAlpha);
                    pixels[i] = new Color32(
                        (byte)Mathf.RoundToInt((foregroundPixels[i].r * foregroundAlpha + backgroundPixels[i].r * backgroundWeight) * inverseAlpha),
                        (byte)Mathf.RoundToInt((foregroundPixels[i].g * foregroundAlpha + backgroundPixels[i].g * backgroundWeight) * inverseAlpha),
                        (byte)Mathf.RoundToInt((foregroundPixels[i].b * foregroundAlpha + backgroundPixels[i].b * backgroundWeight) * inverseAlpha),
                        (byte)Mathf.RoundToInt(alpha * 255f));
                }

                Texture2D composite = new Texture2D(foreground.width, foreground.height, TextureFormat.RGBA32, false);
                composite.filterMode = FilterMode.Point;
                composite.anisoLevel = 1;
                composite.wrapMode = TextureWrapMode.Clamp;
                composite.SetPixels32(pixels);
                composite.Apply(false, false);
                return composite;
            }
            finally
            {
                if (foreground != null) Object.Destroy(foreground);
                if (background != null) Object.Destroy(background);
            }
        }

        private static Texture2D LoadReadableTexture(string path, string fileName)
        {
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(Path.Combine(path, fileName)));
            return texture;
        }
    }

    internal sealed class MenuPortraitLayer : MonoBehaviour
    {
        private Texture2D portrait;

        internal void Set(Texture2D texture)
        {
            Clear();
            portrait = texture;
        }

        internal void Clear()
        {
            if (portrait != null) Object.Destroy(portrait);
            portrait = null;
        }

        private void OnDestroy()
        {
            Clear();
        }
    }
}
