using System;
using System.IO;
using BroMakerLib;
using UnityEngine;

namespace MichaelBroMod
{
    public sealed partial class MichaelBro
    {
        private Material[] artwork;
        private static Texture2D sharedBody, sharedArms;
        private static byte[] sharedBodyMask, sharedArmsMask;

        private void ApplyArtwork()
        {
            if (artwork == null)
            {
                if (sharedBody == null)
                {
                    sharedBody = LoadAtlas(Info.path, "sprite", 512, out sharedBodyMask);
                    sharedArms = LoadAtlas(Info.path, "gun", 128, out sharedArmsMask);
                }
                Material bodyMaterial = new Material(GetComponent<Renderer>().sharedMaterial);
                artwork = new Material[] { bodyMaterial, new Material(gunSprite.meshRender.sharedMaterial) };
                for (int i = 0; i < artwork.Length; i++)
                {
                    artwork[i].mainTexture = i == 0 ? sharedBody : sharedArms;
                    artwork[i].SetColor("_TintColor", Color.gray);
                }
            }
            materialNormal = artwork[0];
            // The vanilla armless shader hides _TintColor changes. Keep one
            // coloured body material so InvulnerabilityFlash retains its renderer instance.
            materialArmless = materialNormal;
            material = defaultMaterial = materialNormal;
            gunMaterial = artwork[1];
            GetComponent<Renderer>().sharedMaterial = materialNormal;
            gunSprite.meshRender.sharedMaterial = gunMaterial;
            RefreshTexture(sprite);
            RefreshTexture(gunSprite);
        }

        private static Texture2D LoadAtlas(string path, string name, int height, out byte[] mask)
        {
            Texture2D patch = ReadTexture(ResourcesController.GetTexture(path, name + "-patch.png"));
            Color32[] source = patch.GetPixels32();
            Color32[] pixels = new Color32[1024 * height];
            foreach (string line in File.ReadAllLines(Path.Combine(path, name + "-parts.txt")))
            {
                string[] values = line.Split(',');
                int cell = int.Parse(values[0]), shared = int.Parse(values[1]);
                int x = cell % 32 * 32, y = height - (cell / 32 + 1) * 32;
                int sourceX = shared % 32 * 32, sourceY = patch.height - (shared / 32 + 1) * 32;
                for (int row = 0; row < 32; row++)
                    Array.Copy(source, (sourceY + row) * patch.width + sourceX,
                        pixels, (y + row) * 1024 + x, 32);
            }
            UnityEngine.Object.Destroy(patch);
            mask = new byte[pixels.Length];
            for (int i = 0; i < pixels.Length; i++) mask[i] = pixels[i].a >= 128 ? (byte)1 : (byte)0;
            Texture2D texture = new Texture2D(1024, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = "MichaelBro " + name;
            texture.hideFlags = HideFlags.HideAndDontSave;
            return texture;
        }

        private static Texture2D ReadTexture(Texture source)
        {
            // BroMaker conversions need the same GPU readback as Jotabro.
            RenderTexture previous = RenderTexture.active;
            RenderTexture temporary = RenderTexture.GetTemporary(source.width, source.height, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            Texture2D texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(source, temporary);
                RenderTexture.active = temporary;
                texture.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0, false);
                texture.Apply(false, false);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(temporary);
            }
            return texture;
        }

        private static void RefreshTexture(SpriteSM target)
        {
            target.RecalcTexture();
            target.CalcUVs();
            target.UpdateUVs();
        }
    }
}
