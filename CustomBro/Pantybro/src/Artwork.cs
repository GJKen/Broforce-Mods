using System;
using System.IO;
using BroMakerLib;
using UnityEngine;

namespace PantybroMod
{
    public sealed partial class Pantybro
    {
        private Material[] artwork;
        private static Texture2D bodyTexture, armTexture;
        private static readonly bool[] armCells = new bool[512];

        private void RefreshBody()
        {
            if (artwork == null)
            {
                if (bodyTexture == null)
                {
                    bodyTexture = LoadAtlas(Info.path, "sprite", 512);
                    armTexture = LoadAtlas(Info.path, "gun", 320);
                }
                artwork = new Material[] { new Material(GetComponent<Renderer>().sharedMaterial),
                    new Material(gunSprite.meshRender.sharedMaterial) };
                artwork[0].mainTexture = bodyTexture;
                artwork[1].mainTexture = armTexture;
                foreach (Material owned in artwork) owned.SetColor("_TintColor", Color.gray);
            }
            material = defaultMaterial = artwork[0];
            gunMaterial = artwork[1];
            GetComponent<Renderer>().sharedMaterial = defaultMaterial;
            gunSprite.meshRender.sharedMaterial = gunMaterial;
            gunSprite.pixelDimensions = new Vector2(32f, 32f);
            RefreshTexture(sprite);
            RefreshTexture(gunSprite);
            SyncArms();
        }

        private static Texture2D LoadAtlas(string path, string name, int height)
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
                if (name == "gun")
                {
                    armCells[cell] = true;
                    // Source-order occlusion uses bottom-up cell offsets and optional RRGGBBAA.
                    if (values.Length > 2)
                        foreach (string change in values[2].Split(';'))
                        {
                            string[] data = change.Split(':');
                            int pixel = int.Parse(data[0]);
                            uint rgba = data.Length > 1 ? Convert.ToUInt32(data[1], 16) : 0;
                            pixels[(y + pixel / 32) * 1024 + x + pixel % 32] = new Color32(
                                (byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);
                        }
                }
            }
            Destroy(patch);
            Texture2D texture = new Texture2D(1024, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = "Pantybro " + name;
            texture.hideFlags = HideFlags.HideAndDontSave;
            return texture;
        }

        private static Texture2D ReadTexture(Texture source)
        {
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
