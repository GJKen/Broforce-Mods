using UnityEngine;

namespace MichaelBroMod
{
    // Trace the combined body/arm silhouette so overlapping parts have no internal borders.
    internal sealed class SlaughterOutline
    {
        private const int Size = 64;
        private sealed class Part
        {
            internal Renderer Source;
            internal SpriteSM Sprite;
            internal MeshFilter Mesh;
            internal byte[] Mask;
            internal Vector2 Cell;
            internal Vector3 Offset;
            internal Matrix4x4 Matrix;
            internal bool Visible;
        }

        private readonly Part[] parts;
        private readonly GameObject root;
        private readonly Mesh mesh;
        private readonly Material material;
        private readonly Texture2D texture;
        private readonly byte[] silhouette = new byte[Size * Size];
        private readonly byte[] exterior = new byte[Size * Size];
        private readonly int[] queue = new int[Size * Size];
        private readonly Color32[] pixels = new Color32[Size * Size];
        private bool hasShape;

        internal SlaughterOutline(Renderer body, Renderer arms, byte[] bodyMask, byte[] armsMask)
        {
            parts = new Part[] { CreatePart(body, bodyMask), CreatePart(arms, armsMask) };
            root = new GameObject("MichaelBro Slaughter Outline");
            root.layer = LayerMask.NameToLayer("Effects");
            root.transform.SetParent(body.transform, false);
            texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = "MichaelBro Outer Silhouette";
            mesh = new Mesh();
            mesh.vertices = new Vector3[] { new Vector3(-32f, -16f, 0f), new Vector3(32f, -16f, 0f),
                new Vector3(-32f, 48f, 0f), new Vector3(32f, 48f, 0f) };
            mesh.triangles = new int[] { 0, 2, 1, 2, 3, 1 };
            mesh.uv = new Vector2[] { new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0f, 1f), new Vector2(1f, 1f) };
            mesh.colors = new Color[] { Color.white, Color.white, Color.white, Color.white };
            mesh.RecalculateBounds();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            // The native cutout shader ignores fractional alpha. This shader actually blends it.
            material = new Material(Shader.Find("Particles/Alpha Blended"));
            material.mainTexture = texture;
            MeshRenderer renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            root.SetActive(false);
        }

        private static Part CreatePart(Renderer source, byte[] mask)
        {
            return new Part { Source = source, Sprite = source.GetComponent<SpriteSM>(),
                Mesh = source.GetComponent<MeshFilter>(), Mask = mask };
        }

        internal void Step(float opacity, float brightness)
        {
            // Unity can destroy the child before the owner's OnDestroy callback.
            if (root == null) return;
            if (opacity <= 0f || parts[0].Source == null || !parts[0].Source.enabled)
            { root.SetActive(false); return; }
            bool changed = !hasShape;
            foreach (Part part in parts)
            {
                bool visible = part.Source != null && part.Source.enabled && part.Source.gameObject.activeInHierarchy;
                Matrix4x4 matrix = part == parts[0] ? Matrix4x4.identity : Matrix4x4.TRS(
                    part.Source.transform.localPosition, part.Source.transform.localRotation, part.Source.transform.localScale);
                changed |= visible != part.Visible || part.Cell != part.Sprite.lowerLeftPixel ||
                    part.Offset != part.Sprite.offset || part.Matrix != matrix;
                part.Visible = visible;
                part.Cell = part.Sprite.lowerLeftPixel;
                part.Offset = part.Sprite.offset;
                part.Matrix = matrix;
            }
            if (changed) Rebuild();
            // Match the dark, middle and bright reds sampled from native ground blood.
            Color dark = new Color32(63, 9, 8, 255);
            Color middle = new Color32(121, 11, 9, 255);
            Color bright = new Color32(169, 11, 4, 255);
            Color blood = brightness < 0.5f ? Color.Lerp(dark, middle, brightness * 2f) :
                Color.Lerp(middle, bright, (brightness - 0.5f) * 2f);
            // Particles/Alpha Blended doubles RGBA; halve the tint to preserve our values.
            material.SetColor("_TintColor", new Color(blood.r * 0.5f, blood.g * 0.5f, blood.b * 0.5f, opacity * 0.5f));
            root.SetActive(true);
        }

        private void Rebuild()
        {
            System.Array.Clear(silhouette, 0, silhouette.Length);
            foreach (Part part in parts)
            {
                if (!part.Visible) continue;
                Vector3[] vertices = part.Mesh.sharedMesh.vertices;
                int sourceX = Mathf.RoundToInt(part.Cell.x);
                int sourceY = part.Mask.Length / 1024 - Mathf.RoundToInt(part.Cell.y);
                for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 32; x++)
                    {
                        if (part.Mask[(sourceY + y) * 1024 + sourceX + x] == 0) continue;
                        Vector3 point = part.Matrix.MultiplyPoint3x4(new Vector3(
                            vertices[1].x + x + 0.5f, vertices[1].y + y + 0.5f, 0f));
                        int targetX = Mathf.FloorToInt(point.x + 32f), targetY = Mathf.FloorToInt(point.y + 16f);
                        if (targetX >= 0 && targetX < Size && targetY >= 0 && targetY < Size)
                            silhouette[targetY * Size + targetX] = 1;
                    }
            }
            Trace(silhouette, exterior, queue);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = exterior[i] == 2 ? new Color32(255, 255, 255, 255) : new Color32();
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            hasShape = true;
        }

        internal static void Trace(byte[] mask, byte[] outside, int[] pending)
        {
            System.Array.Clear(outside, 0, outside.Length);
            int head = 0, tail = 1;
            pending[0] = 0;
            outside[0] = 1;
            while (head < tail)
            {
                int i = pending[head++];
                int x = i % Size, y = i / Size;
                if (x > 0) Visit(i, i - 1, mask, outside, pending, ref tail);
                if (x < Size - 1) Visit(i, i + 1, mask, outside, pending, ref tail);
                if (y > 0) Visit(i, i - Size, mask, outside, pending, ref tail);
                if (y < Size - 1) Visit(i, i + Size, mask, outside, pending, ref tail);
            }
        }

        private static void Visit(int from, int to, byte[] mask, byte[] outside, int[] pending, ref int tail)
        {
            if (mask[to] != 0) { outside[from] = 2; return; }
            if (outside[to] != 0) return;
            outside[to] = 1;
            pending[tail++] = to;
        }

        internal void Destroy()
        {
            UnityEngine.Object.Destroy(root);
            UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(texture);
        }
    }
}
