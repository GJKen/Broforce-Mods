using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace EnemyAIEnhancement
{
    // Shared collection plus exact masks for effects with no native geometry API.
    internal static class PlayerSkillThreats
    {
        internal static readonly List<Bounds> Areas = new List<Bounds>();
        private static Type aquabro, effectType;
        private static FieldInfo visuals;
        private static readonly Dictionary<int, Rect> maskBounds = new Dictionary<int, Rect>();
        private static object Read(object value, string name) { return AccessTools.Field(value.GetType(), name).GetValue(value); }
        private static float Number(object value, string name) { return (float)Read(value, name); }

        internal static void Gather(Unit observer)
        {
            Areas.Clear();
            SkillThreats.Gather(observer, Areas);
            for (int player = 0; player < 4; player++)
            {
                if (!Targets.Available(observer.playerNum, player)) continue;
                TestVanDammeAnim hero = HeroController.players[player].character;
                if (hero.GetType().FullName != "AquabroMod.Aquabro") continue;
                if (aquabro != hero.GetType())
                {
                    aquabro = hero.GetType(); visuals = AccessTools.Field(aquabro, "skillVisuals");
                    effectType = aquabro.Assembly.GetType("AquabroMod.AquabroSkillVisual"); maskBounds.Clear();
                }
                if (visuals == null || effectType == null) continue;
                foreach (object effect in (IEnumerable)visuals.GetValue(hero))
                {
                    GameObject obj = (GameObject)Read(effect, "obj");
                    float age = Number(effect, "elapsed");
                    if (obj == null || age < -0.3f) continue;
                    int kind = (int)Read(effect, "kind"), frame;
                    Vector3 velocity = Vector3.zero;
                    float horizon = 0.3f;
                    if (kind == 0)
                    {
                        if (age >= 1.5f) continue;
                        float phase = Mathf.Max(age, 0.3f);
                        int cycle = Mathf.FloorToInt((phase - 0.3f) / 0.1f) % 4;
                        frame = cycle == 3 ? 4 : 3 + cycle;
                        horizon = Mathf.Min(horizon, 1.5f - age);
                        if (!(bool)Read(effect, "tidalBlocked")) velocity.x = Number(effect, "facing") * 160f;
                    }
                    else if (kind == 1)
                    {
                        // The controlled shark only panics enemies. Damage begins
                        // at breach: use its actual flight frame and velocity.
                        if (Number(effect, "sharkBreachElapsed") < 0f) continue;
                        frame = (int)AccessTools.Method(effectType, "SharkBreachFrame", null, null).Invoke(effect, null);
                        if (!(bool)AccessTools.Method(effectType, "IsSharkDamageFrame", null, null).Invoke(null, new object[] { frame })) continue;
                        velocity = new Vector3(Number(effect, "sharkVelocityX"), Number(effect, "sharkVelocityY"), 0f);
                    }
                    else if (kind == 2)
                    {
                        if (age >= 3.6f) continue;
                        frame = age < 0.25f ? 5 : 5 + Mathf.FloorToInt((age - 0.25f) / 0.07f) % 19;
                    }
                    else
                    {
                        if (age >= 0.9f) continue;
                        frame = Mathf.Max(5, Mathf.FloorToInt(age / 0.05f));
                    }
                    Rect mask = MaskBounds(kind, frame);
                    if (mask.width <= 0f) continue;
                    float x = Number(effect, "x"), y = Number(effect, "y"), scale = Number(effect, "scale"), facing = Number(effect, "facing");
                    Bounds area = new Bounds(new Vector3(x + (mask.center.x - 64f) * facing * scale, y + (112f - mask.center.y) * scale, 0f),
                        new Vector3(mask.width * scale, mask.height * scale, 0f));
                    Vector3 center = area.center;
                    // Effects may be far from their caster and continue after
                    // usingSpecial is cleared. Visibility belongs to the effect.
                    if (Vector3.Distance(center, new Vector3(observer.X, observer.Y, 0f)) > 450f ||
                        !BossController.Sight(observer, new Vector3(observer.X, observer.Y + 8f, 0f), center)) continue;
                    Bounds future = area; future.center += velocity * horizon;
                    if (kind == 1 && Number(effect, "sharkLandingElapsed") < 0f) future.center += Vector3.down * 400f * horizon * horizon;
                    area.Encapsulate(future); area.Expand(8f); Areas.Add(area);
                }
            }
        }

        private static Rect MaskBounds(int kind, int frame)
        {
            int key = kind * 100 + frame; Rect bounds;
            if (maskBounds.TryGetValue(key, out bounds)) return bounds;
            string[] names = { "TidalWavePixelMask", "SharkPixelMask", "MaelstromPixelMask", "SpringPixelMask" };
            Type type = aquabro.Assembly.GetType("AquabroMod." + names[kind]);
            object mask = AccessTools.Field(type, "Mask").GetValue(null);
            byte[][] frames = (byte[][])Read(mask, "frames"); int size = (int)Read(mask, "size");
            byte[] pixels = frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
            int left = size, right = -1, top = size, bottom = -1;
            for (int py = 0; py < Mathf.Min(111, size); py++) for (int px = 0; px < size; px++)
            {
                int bit = py * size + px; if ((pixels[bit >> 3] & (1 << (bit & 7))) == 0) continue;
                left = Mathf.Min(left, px); right = Mathf.Max(right, px); top = Mathf.Min(top, py); bottom = Mathf.Max(bottom, py);
            }
            bounds = right < left ? new Rect() : Rect.MinMaxRect(left, top, right + 1, bottom + 1);
            maskBounds[key] = bounds; return bounds;
        }

        internal static float Clearance(Bounds body)
        {
            float result = SkillThreats.BlastClearance(body);
            foreach (Bounds area in Areas)
            {
                float dx = Mathf.Abs(body.center.x - area.center.x) - body.extents.x - area.extents.x;
                float dy = Mathf.Abs(body.center.y - area.center.y) - body.extents.y - area.extents.y;
                float distance = new Vector2(Mathf.Max(0f, dx), Mathf.Max(0f, dy)).magnitude + Mathf.Min(0f, Mathf.Max(dx, dy));
                result = Mathf.Min(result, distance);
            }
            return result;
        }
    }
}
