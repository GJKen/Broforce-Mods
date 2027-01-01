using System.Collections.Generic;
using UnityEngine;

namespace PerformanceOptimizer
{
    internal sealed class SplashBatch
    {
        private readonly EffectsController fx;
        private readonly Puff[] prefabs;
        private readonly Group[] groups;

        internal SplashBatch(EffectsController controller)
        {
            fx = controller;
            prefabs = new[] { fx.bloodSplash1Prefab, fx.bloodSplash2Prefab, fx.bloodSmallSplash1Prefab,
                fx.bloodSmallSplash2Prefab, fx.bloodTinySplash1Prefab, fx.bloodTinySplash2Prefab };
            groups = new Group[prefabs.Length];
        }

        internal bool TryAdd(Puff prefab, Vector3 position, BloodColor color)
        {
            for (int i = 0; i < prefabs.Length; i++)
            {
                if (!ReferenceEquals(prefabs[i], prefab)) continue;
                if (groups[i] == null) groups[i] = new Group(prefab);
                return groups[i].Add(position, color == BloodColor.Red ? fx.RedBloodColor : fx.GreenBloodColor);
            }
            return false;
        }

        internal void Draw()
        {
            foreach (var g in groups)
                if (g != null && g.live.Count > 0) g.Draw(Time.frameCount, Time.deltaTime);
        }

        internal void Dispose()
        {
            foreach (var g in groups)
                if (g != null && g.mesh != null) Object.Destroy(g.mesh);
        }

        private struct Drop
        {
            internal int born, frame;
            internal float elapsed;
            internal Color32 tint;
            internal Vector3 position;
        }

        // Each prefab uses an 8-frame strip. The native factory still chooses the variant.
        private sealed class Group
        {
            internal readonly Mesh mesh;
            internal readonly List<Drop> live = new List<Drop>();
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<Color32> colors = new List<Color32>();
            private readonly List<int> indices = new List<int>();
            private readonly Vector3[] corners;
            private readonly Material material;
            private readonly int layer, frames;
            private readonly float interval;

            internal Group(Puff p)
            {
                SpriteSM sprite = p.GetComponent<SpriteSM>();
                Renderer renderer = p.GetComponent<Renderer>();
                if (renderer == null) return;
                material = renderer.sharedMaterial;
                if (p.GetType() != typeof(Puff) || p.useGravity || p.ignoreTimeScale || p.requiresGroundBelow ||
                    p.numLoops != 0 || p.pauseTime != 0f || p.rows != 1 || p.frameRate <= 0f ||
                    p.transform.localScale != Vector3.one || sprite == null || material == null ||
                    material.mainTexture == null || material.mainTexture.width != p.spriteSize * p.frames ||
                    material.mainTexture.height != sprite.pixelDimensions.y) return;

                frames = p.frames;
                interval = p.frameRate;
                layer = p.gameObject.layer;
                float w = sprite.width * 0.5f, h = sprite.height * 0.5f;
                corners = new[] {
                    sprite.offset + new Vector3(-w, h), sprite.offset + new Vector3(-w, -h),
                    sprite.offset + new Vector3(w, -h), sprite.offset + new Vector3(w, h)
                };
                mesh = new Mesh();
                mesh.name = "PerformanceOptimizer-" + p.name;
                mesh.MarkDynamic();
            }

            internal bool Add(Vector3 position, Color32 tint)
            {
                // Beyond the 16-bit mesh index range the caller creates a native Puff.
                if (mesh == null || live.Count >= 16383) return false;
                live.Add(new Drop { position = position, born = Time.frameCount, tint = tint });
                return true;
            }

            internal void Draw(int frame, float delta)
            {
                int keep = 0;
                vertices.Clear();
                uv.Clear();
                colors.Clear();
                indices.Clear();
                for (int i = 0; i < live.Count; i++)
                {
                    Drop d = live[i];
                    if (d.born != frame)
                    {
                        d.elapsed += delta;
                        int advance = (int)(d.elapsed / interval);
                        d.frame += advance;
                        if (d.frame >= frames) continue;
                        for (int j = 0; j < advance; j++) d.elapsed -= interval;
                    }
                    live[keep++] = d;
                    int k = vertices.Count;
                    float left = (float)d.frame / frames, right = (float)(d.frame + 1) / frames;
                    for (int j = 0; j < 4; j++)
                    {
                        vertices.Add(d.position + corners[j]);
                        uv.Add(new Vector2(j < 2 ? left : right, (j == 0 || j == 3) ? 1f : 0f));
                        colors.Add(d.tint);
                    }
                    indices.Add(k); indices.Add(k + 3); indices.Add(k + 1);
                    indices.Add(k + 3); indices.Add(k + 2); indices.Add(k + 1);
                }
                if (keep < live.Count) live.RemoveRange(keep, live.Count - keep);
                if (keep == 0) return;
                mesh.Clear();
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
                Graphics.DrawMesh(mesh, Matrix4x4.identity, material, layer);
            }
        }
    }
}
