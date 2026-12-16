using BroMakerLib;
using UnityEngine;

namespace MichaelBroMod
{
    // Native depth sprites are required by Broforce's layered cameras.
    internal sealed class SlaughterSprite
    {
        private readonly GameObject root;
        private readonly Mesh mesh;
        private readonly Material material;
        private readonly MeshRenderer renderer;
        private readonly MichaelBro owner;
        private readonly int columns;

        internal SlaughterSprite(MichaelBro owner, Material body, string name,
            string texture, int frames, int width, int height, float pivotX, float pivotY)
        {
            this.owner = owner;
            columns = frames;
            root = new GameObject(name);
            root.layer = owner.gameObject.layer;
            mesh = new Mesh();
            mesh.vertices = new Vector3[] {
                new Vector3(-pivotX, pivotY - height, 0f),
                new Vector3(width - pivotX, pivotY - height, 0f),
                new Vector3(-pivotX, pivotY, 0f),
                new Vector3(width - pivotX, pivotY, 0f) };
            mesh.triangles = new int[] { 0, 2, 1, 2, 3, 1 };
            mesh.colors = new Color[] { Color.white, Color.white, Color.white, Color.white };
            mesh.RecalculateBounds();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = root.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Renderer ownerRenderer = owner.GetComponent<Renderer>();
            renderer.sortingLayerID = ownerRenderer.sortingLayerID;
            renderer.sortingOrder = ownerRenderer.sortingOrder + 2;
            material = new Material(body);
            material.SetColor("_TintColor", Color.gray);
            material.mainTexture = ResourcesController.GetTexture(owner.Info.path, texture);
            material.mainTexture.filterMode = FilterMode.Point;
            material.mainTexture.wrapMode = TextureWrapMode.Clamp;
            renderer.sharedMaterial = material;
            renderer.enabled = false;
        }

        internal void Draw(float x, float y, int frame, int facing)
        {
            float left = frame / (float)columns, right = (frame + 1f) / columns;
            mesh.uv = new Vector2[] { new Vector2(left, 0f), new Vector2(right, 0f),
                new Vector2(left, 1f), new Vector2(right, 1f) };
            root.transform.position = new Vector3(x, y, owner.transform.position.z - 2f);
            root.transform.localScale = new Vector3(facing, 1f, 1f);
            renderer.enabled = true;
        }

        internal void Hide() { renderer.enabled = false; }

        internal void Destroy()
        {
            Object.Destroy(root);
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }
}
