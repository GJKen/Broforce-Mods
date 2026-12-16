using BroMakerLib;
using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace MichaelBroMod
{
    // Use the original ThrowingKnife for travel, collision and kill attribution.
    // Its embedded effect is a small chef-knife handle with its own lifetime.
    public sealed class KitchenKnife : MonoBehaviour
    {
        private static KitchenKnife template;
        private static Material knifeMaterial;
        private static Mesh hiltMesh;
        private static bool launchHookInstalled;
        private Mook target;
        private float life = 3f;

        internal static void InstallLaunch()
        {
            if (launchHookInstalled) return;
            Harmony harmony = new Harmony("gz.michaelbro.knife.launch");
            harmony.Patch(typeof(ThrowingKnife).GetMethod("HitUnits", BindingFlags.Instance | BindingFlags.NonPublic),
                new HarmonyMethod(typeof(KitchenKnife).GetMethod("CaptureTarget", BindingFlags.Static | BindingFlags.NonPublic)),
                new HarmonyMethod(typeof(KitchenKnife).GetMethod("LaunchTarget", BindingFlags.Static | BindingFlags.NonPublic)),
                new HarmonyMethod(typeof(KitchenKnife).GetMethod("MatchVisibleBlade", BindingFlags.Static | BindingFlags.NonPublic)), null);
            launchHookInstalled = true;
        }

        private static void CaptureTarget(ThrowingKnife __instance, out Unit __state)
        {
            MichaelBro owner = __instance.firedBy as MichaelBro;
            // Native knives damage the target directly; retain that same target across its death.
            __state = owner != null && owner.IsMine && owner.Empowered ?
                FindKnifeTarget(owner, __instance.playerNum, 5f, __instance.X, __instance.Y,
                    true, true, new List<Unit>()) : null;
        }

        private static IEnumerable<CodeInstruction> MatchVisibleBlade(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo native = typeof(Map).GetMethod("GetFirstUnit");
            MethodInfo replacement = typeof(KitchenKnife).GetMethod("FindKnifeTarget", BindingFlags.Static | BindingFlags.NonPublic);
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Call && object.Equals(instruction.operand, native))
                    instruction.operand = replacement;
                yield return instruction;
            }
        }

        private static Unit FindKnifeTarget(MonoBehaviour sender, int playerNum, float range,
            float x, float y, bool onlyLiving, bool includeSuicide, List<Unit> alreadyHit)
        {
            if (!(sender is MichaelBro))
                return Map.GetFirstUnit(sender, playerNum, range, x, y, onlyLiving, includeSuicide, alreadyHit);
            if (Map.units == null) return null;
            // Keep the native range used at spawn and during flight so close targets are not missed.
            for (int i = Map.units.Count - 1; i >= 0; i--)
            {
                Unit unit = Map.units[i];
                if (unit != null && GameModeController.DoesPlayerNumDamage(playerNum, unit.playerNum) &&
                    !unit.invulnerable && (!onlyLiving || unit.health > 0 ||
                    (includeSuicide && unit.GetMookType() == MookType.Suicide)) && !alreadyHit.Contains(unit) &&
                    Mathf.Abs(unit.X - x) < unit.width + range &&
                    Mathf.Abs(unit.Y + unit.height * 0.5f + 3f - y) < unit.height + range)
                    return unit;
            }
            return null;
        }

        private static void LaunchTarget(ThrowingKnife __instance, Unit __state, bool ___hasHit)
        {
            if (___hasHit && __state != null) KnifeCombat.Launch(__state, __instance.xI >= 0f ? 1 : -1);
        }

        internal static void Spawn(MichaelBro owner, Projectile prefab, int damage, float inheritedSpeed)
        {
            if (template == null) CreateTemplate(owner, prefab);
            float spawnX = owner.X + 8f * owner.Direction;
            ThrowingKnife knife = Object.Instantiate(prefab,
                new Vector3(spawnX, owner.Y + 10f, 0f), Quaternion.identity) as ThrowingKnife;
            // The atlas has a flight pose and an embedded hilt, not the native six-frame animation.
            knife.GetComponent<AnimatedTexture>().enabled = false;
            knife.GetComponent<Renderer>().sharedMaterial = knifeMaterial;
            knife.friendlyMaterial = knife.enemyMaterial = knifeMaterial;
            SpriteSM sprite = knife.GetComponent<SpriteSM>();
            sprite.SetSize(16f, 16f);
            sprite.RecalcTexture();
            sprite.SetPixelDimensions(16, 16);
            sprite.SetLowerLeftPixel(0f, 16f);
            sprite.CalcUVs();
            sprite.UpdateUVs();
            knife.hiltPrefab = template.transform;
            knife.projectileSize = 4f;
            knife.SetDamage(damage);
            knife.Fire(spawnX, owner.Y + 10f,
                inheritedSpeed + 250f * owner.Direction, 0f, 0f, owner.playerNum, owner);
        }

        private static void CreateTemplate(MichaelBro owner, Projectile prefab)
        {
            knifeMaterial = new Material(prefab.GetComponent<Renderer>().sharedMaterial);
            knifeMaterial.mainTexture = ResourcesController.GetTexture(owner.Info.path, "throwing-knife.png");
            knifeMaterial.mainTexture.filterMode = FilterMode.Point;
            knifeMaterial.mainTexture.wrapMode = TextureWrapMode.Clamp;
            GameObject root = new GameObject("MichaelBro Embedded Kitchen Knife");
            root.hideFlags = HideFlags.HideInHierarchy;
            root.layer = ((ThrowingKnife)prefab).hiltPrefab.gameObject.layer;
            hiltMesh = new Mesh();
            hiltMesh.vertices = new Vector3[] { new Vector3(-8f, -8f, 0f), new Vector3(8f, -8f, 0f),
                new Vector3(-8f, 8f, 0f), new Vector3(8f, 8f, 0f) };
            hiltMesh.triangles = new int[] { 0, 2, 1, 2, 3, 1 };
            hiltMesh.uv = new Vector2[] { new Vector2(0.5f, 0f), new Vector2(1f, 0f),
                new Vector2(0.5f, 1f), new Vector2(1f, 1f) };
            hiltMesh.colors = new Color[] { Color.white, Color.white, Color.white, Color.white };
            hiltMesh.RecalculateBounds();
            root.AddComponent<MeshFilter>().sharedMesh = hiltMesh;
            MeshRenderer renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = knifeMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            template = root.AddComponent<KitchenKnife>();
        }

        private void Start()
        {
            if (this == template) return;
            target = GetComponentInParent<Mook>();
            GetComponent<Renderer>().enabled = true;
        }

        private void LateUpdate()
        {
            if (this == template) return;
            life -= Time.deltaTime;
            if (target == null || target.tumbling || life <= 0f) { Object.Destroy(gameObject); return; }
            transform.localPosition = new Vector3(0f, target.IsHeavy() ? 16f : 10f, -2f);
        }

        private void OnDestroy()
        {
            if (this != template) return;
            Object.Destroy(hiltMesh);
            Object.Destroy(knifeMaterial);
            template = null;
        }
    }
}
