using System.Collections.Generic;
using BroMakerLib;
using UnityEngine;

namespace PantybroMod
{
    // Shared, immutable UVs. Only transforms change during a cast.
    internal sealed class ArsenalArt
    {
        private readonly Pantybro owner;
        private readonly Material material;
        private readonly Mesh[] cells = new Mesh[13];
        private readonly List<Spark> sparks = new List<Spark>();

        private sealed class Spark
        {
            internal Transform visual;
            internal float remaining;
            internal Vector2 velocity;
        }

        internal ArsenalArt(Pantybro hero)
        {
            owner = hero;
            material = new Material(hero.GetComponent<Renderer>().sharedMaterial);
            material.mainTexture = ResourcesController.GetTexture(hero.Info.path, "arsenal.png");
            material.mainTexture.filterMode = FilterMode.Point;
            material.mainTexture.wrapMode = TextureWrapMode.Clamp;
            material.SetColor("_TintColor", Color.gray);
            for (int i = 0; i < cells.Length; i++)
            {
                float l = (float)i / cells.Length, r = (float)(i + 1) / cells.Length;
                Mesh mesh = cells[i] = new Mesh();
                mesh.vertices = new Vector3[] { new Vector3(-16,-16), new Vector3(16,-16),
                    new Vector3(-16,16), new Vector3(16,16) };
                mesh.triangles = new int[] { 0, 2, 1, 2, 3, 1 };
                mesh.uv = new Vector2[] { new Vector2(l,0), new Vector2(r,0), new Vector2(l,1), new Vector2(r,1) };
                mesh.colors = new Color[] { Color.white, Color.white, Color.white, Color.white };
                mesh.RecalculateBounds();
            }
        }

        internal Transform Create(int index, Vector2 at)
        {
            GameObject obj = new GameObject("Pantybro FX", typeof(MeshFilter), typeof(MeshRenderer));
            obj.layer = owner.gameObject.layer;
            obj.GetComponent<MeshFilter>().sharedMesh = cells[index];
            MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingLayerID = owner.GetComponent<Renderer>().sortingLayerID;
            obj.transform.position = new Vector3(at.x, at.y, owner.transform.position.z - 2f);
            return obj.transform;
        }

        internal void Float(int index, Vector2 at, float duration)
        {
            Vector2 drift = index == 6 ? new Vector2(6f,-22f) : index == 12 ? Vector2.zero : new Vector2(0,28f);
            sparks.Add(new Spark { visual = Create(index, at), remaining = duration, velocity = drift });
        }

        internal void Step(float elapsed)
        {
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark spark = sparks[i];
                spark.remaining -= elapsed;
                if (spark.remaining <= 0)
                {
                    Object.Destroy(spark.visual.gameObject);
                    sparks.RemoveAt(i);
                }
                else spark.visual.position += (Vector3)(spark.velocity * elapsed);
            }
        }

        internal void Clear()
        {
            foreach (Spark spark in sparks) if (spark.visual != null) Object.Destroy(spark.visual.gameObject);
            sparks.Clear();
        }

        internal void Dispose()
        {
            Clear();
            foreach (Mesh mesh in cells) Object.Destroy(mesh);
            Object.Destroy(material, 5f);
        }
    }
}
