using System;
using System.IO;
using BroMakerLib;
using UnityEngine;

namespace JotabroMod
{
    // Partial artwork replaces whole supplied cells, including their transparent
    // margins. Missing poses come from the installed game, never a shipped copy.
    internal static class JotabroArtwork
    {
        internal static Texture2D Normal;
        internal static Texture2D Punch;
        internal static Texture2D Gun;
        internal static readonly Vector2[] CarryOffsets = new Vector2[40];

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
            Gun = ComposeGun(path, gun.mainTexture);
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
            texture.name = punching ? "Jotabro punch body" : "Jotabro complete body";
            texture.hideFlags = HideFlags.HideAndDontSave;
            return texture;
        }

        private static Texture2D ComposeGun(string path, Texture original)
        {
            Texture2D texture = ReadTexture(original);
            Texture2D replacement = ReadTexture(ResourcesController.GetTexture(path, "gun-patch.png"));
            Color32[] pixels = texture.GetPixels32();
            Color32[] source = replacement.GetPixels32();
            foreach (string line in File.ReadAllLines(Path.Combine(path, "gun-parts.txt")))
            {
                string[] values = line.Split(',');
                int cell = int.Parse(values[0]);
                int sourceCell = int.Parse(values[1]);
                // A fifth field overlays a collar mask on the given native arm pose.
                int nativeCell = values.Length > 4 ? int.Parse(values[4]) : -1;
                if (cell >= 96 && cell <= 111)
                    CarryOffsets[cell - 96] = new Vector2(int.Parse(values[2]), int.Parse(values[3]));
                else if (cell >= 22 && cell <= 29)
                    CarryOffsets[16 + cell - 22] = new Vector2(int.Parse(values[2]), int.Parse(values[3]));
                else if (cell >= 56 && cell <= 63)
                    CarryOffsets[24 + cell - 56] = new Vector2(int.Parse(values[2]), int.Parse(values[3]));
                else if (cell >= 76 && cell <= 79)
                    CarryOffsets[32 + cell - 76] = new Vector2(int.Parse(values[2]), int.Parse(values[3]));
                else if (cell >= 92 && cell <= 95)
                    CarryOffsets[36 + cell - 92] = new Vector2(int.Parse(values[2]), int.Parse(values[3]));
                // PNG cells count from the top; Unity pixel arrays start below.
                int x = (cell % 32) * 32;
                int y = texture.height - (cell / 32 + 1) * 32;
                int sourceX = sourceCell % 32 * 32;
                int sourceY = replacement.height - (sourceCell / 32 + 1) * 32;
                for (int row = 0; row < 32; row++)
                {
                    int offset = (y + row) * texture.width + x;
                    int sourceOffset = (sourceY + row) * replacement.width + sourceX;
                    if (nativeCell < 0)
                        Array.Copy(source, sourceOffset, pixels, offset, 32);
                    else
                    {
                        int originalOffset = (texture.height - (nativeCell / 32 + 1) * 32 + row) *
                            texture.width + nativeCell % 32 * 32;
                        for (int column = 0; column < 32; column++)
                        {
                            Color32 overlay = source[sourceOffset + column];
                            pixels[offset + column] = overlay.a > 0 ? overlay : pixels[originalOffset + column];
                        }
                    }
                }
            }
            // The body supplies the raised gripping arm. Copy only Neo's free
            // resting sleeve/hand, keeping the native gun placement (+4, 0).
            int freeArmX = 54 % 32 * 32;
            int freeArmY = texture.height - (54 / 32 + 1) * 32;
            for (int row = 0; row < 32; row++)
                for (int column = 0; column < 32; column++)
                    pixels[(freeArmY + row) * texture.width + freeArmX + column] =
                        column < 16 ? pixels[(texture.height - 32 + row) * texture.width + column] :
                        new Color32(0, 0, 0, 0);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            texture.name = "Jotabro gun-patch.png";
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
