using BroMakerLib;
using UnityEngine;

namespace JotabroMod
{
    internal sealed class StarPlatinumVisual
    {
        private readonly Jotabro owner;
        private readonly Renderer bodyRenderer;
        private readonly Renderer armsRenderer;
        private readonly GameObject root;
        private readonly Mesh mesh;
        private readonly Material material;
        private readonly MeshRenderer renderer;
        private readonly StandDamageProxy damageProxy;
        private bool dying;
        private Vector2 offset;
        private Vector2 previousOwnerPosition;
        private float animationTime;
        private float movementTime;
        private int previousCell = -1;
        private bool wasAttacking;
        private bool wasMoving;

        internal Vector2 Offset { get { return offset; } }

        internal StarPlatinumVisual(Jotabro character, Renderer arms)
        {
            owner = character;
            bodyRenderer = owner.GetComponent<Renderer>();
            armsRenderer = arms;
            root = new GameObject("Star Platinum");
            root.transform.SetParent(owner.transform, false);
            root.layer = owner.gameObject.layer;
            damageProxy = root.AddComponent<StandDamageProxy>();
            damageProxy.Bind(owner);
            mesh = new Mesh();
            mesh.name = "Star Platinum quad";
            mesh.vertices = new Vector3[] { new Vector3(-16f, -8f, 0f),
                new Vector3(16f, -8f, 0f), new Vector3(-16f, 24f, 0f), new Vector3(16f, 24f, 0f) };
            mesh.triangles = new int[] { 0, 2, 1, 2, 3, 1 };
            mesh.colors = new Color[] { Color.white, Color.white, Color.white, Color.white };
            mesh.RecalculateBounds();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = root.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingLayerID = bodyRenderer.sortingLayerID;
            // The game's layered cameras require its native depth shader.
            // Transparent sprite materials are partly overwritten by later cameras.
            material = new Material(bodyRenderer.sharedMaterial);
            material.SetColor("_TintColor", Color.gray);
            material.mainTexture = ResourcesController.GetTexture(owner.Info.path, "star-platinum.png");
            material.mainTexture.filterMode = FilterMode.Point;
            material.mainTexture.wrapMode = TextureWrapMode.Clamp;
            renderer.sharedMaterial = material;
            offset = new Vector2(-10f * owner.Direction, 6f);
            previousOwnerPosition = new Vector2(owner.X, owner.Y);
            Step(0f, false, offset, owner.Direction, 0, -1, false);
        }

        internal void Step(float seconds, bool attacking, Vector2 destination, int facing, int punchFrame, int transitionCell, bool visible)
        {
            Vector2 ownerPosition = new Vector2(owner.X, owner.Y);
            bool moving = (ownerPosition - previousOwnerPosition).sqrMagnitude > 0.0001f;
            previousOwnerPosition = ownerPosition;
            bool advancing = moving && !attacking && transitionCell < 0 && visible;
            movementTime = advancing && wasMoving ? movementTime + seconds : 0f;
            wasMoving = advancing;
            if (attacking != wasAttacking) animationTime = 0f;
            wasAttacking = attacking;
            animationTime += seconds;
            offset = Vector2.MoveTowards(offset,
                Vector2.ClampMagnitude(destination, StandAttackState.PoseLimit), seconds * 180f);
            // World placement plus a child hierarchy keeps time-stop color capture
            // attached to the owner, even when the stand faces a different way.
            // Native cutout shaders write depth: the independent arms sit ahead
            // of the body, so the stand must clear both, not just the body plane.
            float bodyZ = bodyRenderer.transform.position.z;
            float armsZ = armsRenderer.transform.position.z;
            root.transform.position = new Vector3(owner.X + offset.x,
                owner.Y + 8f + offset.y + (attacking ? 0f : Mathf.Sin(animationTime * 3f)),
                attacking ? Mathf.Min(bodyZ, armsZ) - 0.05f : Mathf.Max(bodyZ, armsZ) + 0.05f);
            root.transform.localScale = new Vector3(facing * Mathf.Sign(owner.transform.lossyScale.x), 1f, 1f);
            renderer.sortingOrder = attacking ?
                Mathf.Max(bodyRenderer.sortingOrder, armsRenderer.sortingOrder) + 1 :
                Mathf.Min(bodyRenderer.sortingOrder, armsRenderer.sortingOrder) - 1;
            material.color = new Color(1f, 1f, 1f, attacking ? 1f : 0.8f);
            // The attack state owns both the visible pose and its hit event.
            int cell = transitionCell >= 0 ? transitionCell :
                (attacking ? 8 + punchFrame : advancing ?
                    19 + (int)(movementTime / 0.1f) % 6 : (int)(animationTime / 0.1f) % 6);
            SetCell(cell);
            renderer.enabled = visible;
            damageProxy.Refresh(visible);
        }

        internal void SetCell(int cell)
        {
            if (cell == previousCell) return;
            previousCell = cell;
            float u = (cell % 16) / 16f;
            float v = 1f - (cell / 16 + 1) / 4f;
            mesh.uv = new Vector2[] { new Vector2(u, v), new Vector2(u + 1f / 16f, v),
                new Vector2(u, v + 0.25f), new Vector2(u + 1f / 16f, v + 0.25f) };
        }

        internal void Die(StandVisibilityState presence)
        {
            if (dying) return;
            dying = true;
            damageProxy.Refresh(false);
            presence.Dismiss();
            if (!presence.Visible) { DestroyRoot(); return; }
            root.transform.SetParent(null, true);
            root.tag = "Unpausable";
            renderer.enabled = true;
            SetCell(presence.AnimationCell);
            StandDeathFade fade = root.AddComponent<StandDeathFade>();
            fade.Visual = this;
            fade.Presence = presence;
        }

        internal void Destroy()
        {
            if (!dying) DestroyRoot();
        }

        private void DestroyRoot()
        {
            Object.Destroy(root);
            ReleaseAssets();
        }

        internal void ReleaseAssets()
        {
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }
}
