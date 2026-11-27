using System;
using System.IO;
using BroMakerLib;
using UnityEngine;

namespace JotaroMod
{
    // Partial artwork replaces whole supplied cells, including their transparent
    // margins. Missing poses come from the installed game, never a shipped copy.
    internal static class JotaroArtwork
    {
        internal static Texture2D Normal;
        internal static Texture2D Punch;
        internal static Texture2D Gun;

        internal static void Load(string path, Material normal, Material punch, Material gun)
        {
            if (Normal != null && Punch != null && Gun != null) return;
            string[] values = File.ReadAllText(Path.Combine(path, "sprite-slots.txt")).Trim().Split(',');
            int[] cells = Array.ConvertAll<string, int>(values, int.Parse);
            Normal = Compose(path, normal.mainTexture, "sprite-patch.png", cells);
            Punch = Compose(path, punch.mainTexture, "sprite-punch-patch.png", cells);
            int[] gunCells = new int[20];
            for (int index = 0; index < gunCells.Length; index++) gunCells[index] = index + 1;
            Gun = Compose(path, gun.mainTexture, "gun-patch.png", gunCells);
        }

        private static Texture2D Compose(string path, Texture original, string patch, int[] cells)
        {
            Texture2D texture = ReadTexture(original);
            Texture2D replacement = ReadTexture(ResourcesController.GetTexture(path, patch));
            Color32[] pixels = texture.GetPixels32();
            Color32[] source = replacement.GetPixels32();
            foreach (int cell in cells)
            {
                // PNG cells count from the top; Unity pixel arrays start below.
                int x = (cell % 32) * 32;
                int y = texture.height - (cell / 32 + 1) * 32;
                for (int row = 0; row < 32; row++)
                {
                    int offset = (y + row) * texture.width + x;
                    Array.Copy(source, offset, pixels, offset, 32);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            texture.name = "Jotaro " + patch;
            texture.hideFlags = HideFlags.HideAndDontSave;
            UnityEngine.Object.Destroy(replacement);
            return texture;
        }

        private static Texture2D ReadTexture(Texture source)
        {
            // Native textures and BroMaker GPU conversions need a readback;
            // GetPixels32 directly can fail or return stale CPU-side pixels.
            RenderTexture previous = RenderTexture.active;
            RenderTexture temporary = RenderTexture.GetTemporary(source.width, source.height, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            Texture2D result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(source, temporary);
                RenderTexture.active = temporary;
                result.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0, false);
                result.Apply(false, false);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(temporary);
            }
            result.filterMode = FilterMode.Point;
            result.wrapMode = TextureWrapMode.Clamp;
            return result;
        }
    }
}
