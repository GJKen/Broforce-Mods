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

        private sealed class BodyFrame
        {
            internal int Cell, NormalCell, PunchCell;
            internal byte[] Mask;

            internal BodyFrame(string line)
            {
                string[] values = line.Split(',');
                Cell = int.Parse(values[0]);
                NormalCell = int.Parse(values[1]);
                PunchCell = int.Parse(values[2]);
                Mask = new byte[128];
                for (int index = 0; index < Mask.Length; index++)
                    Mask[index] = Convert.ToByte(values[3].Substring(index * 2, 2), 16);
            }
        }

        internal static void Load(string path, Material normal, Material punch, Material gun)
        {
            if (Normal != null && Punch != null && Gun != null) return;
            BodyFrame[] parts = Array.ConvertAll<string, BodyFrame>(File.ReadAllLines(Path.Combine(path, "sprite-parts.txt")),
                delegate(string line) { return new BodyFrame(line); });
            Texture2D bodyParts = ReadTexture(ResourcesController.GetTexture(path, "sprite-patch.png"));
            Normal = ComposeBody(normal.mainTexture, bodyParts, parts, false);
            Punch = ComposeBody(punch.mainTexture, bodyParts, parts, true);
            UnityEngine.Object.Destroy(bodyParts);
            int[] gunCells = new int[20];
            for (int index = 0; index < gunCells.Length; index++) gunCells[index] = index + 1;
            Gun = Compose(path, gun.mainTexture, "gun-patch.png", gunCells);
        }

        private static Texture2D ComposeBody(Texture original, Texture2D atlas, BodyFrame[] frames, bool punching)
        {
            Texture2D texture = ReadTexture(original);
            Color32[] pixels = texture.GetPixels32();
            Color32[] source = atlas.GetPixels32();
            foreach (BodyFrame frame in frames)
            {
                int x = frame.Cell % 32 * 32;
                int y = texture.height - (frame.Cell / 32 + 1) * 32;
                int sourceCell = punching && frame.PunchCell >= 0 ? frame.PunchCell : frame.NormalCell;
                for (int index = 0; index < 1024; index++)
                {
                    int column = index % 32, row = 31 - index / 32;
                    int sourceX = sourceCell % 32 * 32 + column;
                    int sourceY = atlas.height - (sourceCell / 32 + 1) * 32 + row;
                    Color32 pixel = source[sourceY * atlas.width + sourceX];
                    if (punching && (frame.Mask[index / 8] & (1 << (index % 8))) != 0)
                    {
                        pixel = new Color32(0, 0, 0, 0);
                    }
                    pixels[(y + row) * texture.width + x + column] = pixel;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            texture.name = punching ? "Jotaro punch body" : "Jotaro complete body";
            texture.hideFlags = HideFlags.HideAndDontSave;
            return texture;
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
                int sourceY = replacement.height - (cell / 32 + 1) * 32;
                for (int row = 0; row < 32; row++)
                {
                    int offset = (y + row) * texture.width + x;
                    int sourceOffset = (sourceY + row) * replacement.width + x;
                    Array.Copy(source, sourceOffset, pixels, offset, 32);
                }
            }
            if (patch == "gun-patch.png")
            {
                ComposeRestingArms(pixels, source, texture.width, texture.height, 21, 0);
                for (int phase = 0; phase < 8; phase++)
                    ComposeRestingArms(pixels, source, texture.width, texture.height, 32 + phase, 32 + phase);
                for (int phase = 0; phase < 12; phase++)
                {
                    ComposeRestingArms(pixels, source, texture.width, texture.height, 64 + phase, 0);
                    ComposeRestingArms(pixels, source, texture.width, texture.height, 80 + phase, 0);
                    ComposeRestingArms(pixels, source, texture.width, texture.height, 112 + phase, 0);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            texture.name = "Jotaro " + patch;
            texture.hideFlags = HideFlags.HideAndDontSave;
            UnityEngine.Object.Destroy(replacement);
            return texture;
        }

        private static void ComposeRestingArms(Color32[] pixels, Color32[] masks,
            int width, int height, int cell, int nativeCell)
        {
            for (int row = 0; row < 32; row++)
            {
                int original = (height - (nativeCell / 32 + 1) * 32 + row) * width + (nativeCell % 32) * 32;
                int destination = (height - (cell / 32 + 1) * 32 + row) * width + (cell % 32) * 32;
                for (int column = 0; column < 32; column++)
                {
                    Color32 chain = masks[destination + column];
                    pixels[destination + column] = chain.a > 0 ? chain : pixels[original + column];
                }
            }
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
