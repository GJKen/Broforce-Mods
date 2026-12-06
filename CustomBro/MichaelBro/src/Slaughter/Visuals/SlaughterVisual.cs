using BroMakerLib;
using UnityEngine;

namespace MichaelBroMod
{
    internal sealed class SlaughterVisual
    {
        private readonly GameObject root;
        private readonly Mesh mesh;
        private readonly Material material;
        private readonly MeshRenderer renderer;

        internal SlaughterVisual(MichaelBro owner, Material body)
        {
            root = new GameObject("MichaelBro Slaughter");
            root.layer = owner.gameObject.layer;
            root.transform.SetParent(owner.transform, false);
            root.transform.localPosition = new Vector3(0f, 30f, -2f);
            mesh = new Mesh();
            mesh.vertices = new Vector3[] { new Vector3(-16f, -16f, 0f), new Vector3(16f, -16f, 0f),
                new Vector3(-16f, 16f, 0f), new Vector3(16f, 16f, 0f) };
            mesh.triangles = new int[] { 0, 2, 1, 2, 3, 1 };
            mesh.colors = new Color[] { Color.white, Color.white, Color.white, Color.white };
            mesh.RecalculateBounds();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = root.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Renderer ownerRenderer = owner.GetComponent<Renderer>();
            renderer.sortingLayerID = ownerRenderer.sortingLayerID;
            renderer.sortingOrder = ownerRenderer.sortingOrder + 1;
            material = new Material(body);
            material.mainTexture = ResourcesController.GetTexture(owner.Info.path, "specialAnim.png");
            material.mainTexture.filterMode = FilterMode.Point;
            material.SetColor("_TintColor", Color.gray);
            renderer.sharedMaterial = material;
            renderer.enabled = false;
        }

        internal void Step(float remaining, bool alive)
        {
            renderer.enabled = alive && remaining > 0f;
            if (!renderer.enabled) return;
            int frame = Mathf.Clamp(Mathf.CeilToInt(remaining / MichaelBro.SlaughterDuration * 13f) - 1, 0, 12);
            float left = frame / 13f, right = (frame + 1) / 13f;
            mesh.uv = new Vector2[] { new Vector2(left, 0f), new Vector2(right, 0f),
                new Vector2(left, 1f), new Vector2(right, 1f) };
        }

        internal void Destroy()
        {
            UnityEngine.Object.Destroy(root);
            UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(material);
        }
    }
}
