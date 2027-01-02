using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace TestMod
{
    public static partial class Plugin
    {
        private static SmallerHudController _smallerHudController;

        public static void SetAvatarIdleFlashEnabled(bool enabled)
        {
            if (Settings == null) return;
            Settings.EnableAvatarIdleFlash = enabled;
            SaveSettings(ModEntry);
        }

        internal static void FlashIdleAvatar(int playerNum, float time, bool primaryAvatar)
        {
            if (Settings.EnableAvatarIdleFlash)
                HeroController.FlashAvatar(playerNum, time, primaryAvatar);
        }

        [HarmonyPatch(typeof(TestVanDammeAnim), "ShowStartBubble")]
        private static class AvatarIdleFlashPatch
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var original = typeof(HeroController).GetMethod("FlashAvatar");
                var replacement = typeof(Plugin).GetMethod("FlashIdleAvatar", BindingFlags.Static | BindingFlags.NonPublic);
                foreach (var instruction in instructions)
                {
                    // Keep the player marker, firing expressions and other HUD
                    // notifications; only gate this method's brightness flashes.
                    if (instruction.opcode == OpCodes.Call && original.Equals(instruction.operand))
                        instruction.operand = replacement;
                    yield return instruction;
                }
            }
        }

        public static bool IsSmallerHudEnabled
        {
            get { return _smallerHudController != null && Settings.EnableSmallerHud; }
        }

        public static void SetSmallerHudEnabled(bool enabled)
        {
            if (Settings == null) return;
            Settings.EnableSmallerHud = enabled;
            if (_smallerHudController != null) _smallerHudController.ApplySettings();
            SaveSettings(ModEntry);
        }

        public static void SetHudScaleLevel(int level)
        {
            SetHudScaleLevel(_hudPlayerNumber, level);
        }

        public static void SetHudScaleLevel(int playerNumber, int level)
        {
            SetHudScaleLevel(playerNumber, (float)level);
        }

        public static void SetHudScaleLevel(float level)
        {
            SetHudScaleLevel(_hudPlayerNumber, level);
        }

        public static void SetHudScaleLevel(int playerNumber, float level)
        {
            ValidateHudPlayer(playerNumber);
            if (float.IsNaN(level) || float.IsInfinity(level) || level < 0f || level > 10f)
                throw new ArgumentOutOfRangeException("level", "Use a HUD scale level from 0 to 10.");
            if (Settings == null) return;
            Settings.PlayerHuds[playerNumber].ScaleLevel = level;
            if (_smallerHudController != null) _smallerHudController.ApplySettings(playerNumber);
            SaveSettings(ModEntry);
        }

        public static void SetHudOffset(int horizontal, int vertical)
        {
            SetHudOffset(_hudPlayerNumber, horizontal, vertical);
        }

        public static void SetHudOffset(int playerNumber, int horizontal, int vertical)
        {
            ValidateHudPlayer(playerNumber);
            if (horizontal < -10000 || horizontal > 10000)
                throw new ArgumentOutOfRangeException("horizontal", "Use an offset from -10000 to 10000.");
            if (vertical < -10000 || vertical > 10000)
                throw new ArgumentOutOfRangeException("vertical", "Use an offset from -10000 to 10000.");
            if (Settings == null) return;
            Settings.PlayerHuds[playerNumber].OffsetX = horizontal;
            Settings.PlayerHuds[playerNumber].OffsetY = vertical;
            if (_smallerHudController != null) _smallerHudController.ApplySettings(playerNumber);
            SaveSettings(ModEntry);
        }

        private static void ValidateHudPlayer(int playerNumber)
        {
            if (playerNumber < 0 || playerNumber > 3)
                throw new ArgumentOutOfRangeException("playerNumber", "Use a player number from 0 to 3.");
        }

        public static void SetHudLayoutDirection(int playerNumber, int direction)
        {
            ValidateHudPlayer(playerNumber);
            if (direction < -1 || direction > 1)
                throw new ArgumentOutOfRangeException("direction", "Use -1 for left, 0 for original, or 1 for right.");
            if (Settings == null) return;
            Settings.PlayerHuds[playerNumber].LayoutDirection = direction;
            if (_smallerHudController != null) _smallerHudController.ApplySettings(playerNumber);
            SaveSettings(ModEntry);
        }

        [HarmonyPatch(typeof(PlayerHUD), "SetSpacing")]
        private static class HudSpacingPatch
        {
            private static void Prefix(PlayerHUD __instance, int ___playerNum, out int __state)
            {
                __state = __instance.direction;
                if (_smallerHudController != null && _smallerHudController.IsTracked(__instance))
                    HudLayout.Prepare(__instance, HudLayout.GetDirection(___playerNum));
            }

            private static void Postfix(PlayerHUD __instance, int ___playerNum, int __state)
            {
                if (_smallerHudController != null && _smallerHudController.IsTracked(__instance))
                {
                    HudLayout.Finish(__instance, ___playerNum);
                    HudLayout.MirrorIconOffsets(__instance, __state);
                }
            }
        }

        [HarmonyPatch]
        private static class HudIconDirectionPatch
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return typeof(PlayerHUD).GetMethod("SetGrenadeOffset", BindingFlags.Instance | BindingFlags.NonPublic);
                var broMaker = AccessTools.TypeByName("BroMakerLib.BroMakerUtilities");
                if (broMaker != null)
                    foreach (var method in AccessTools.GetDeclaredMethods(broMaker))
                        if (method.Name == "SetSpecialMaterials") yield return method;
            }

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var resolve = typeof(HudIconDirectionPatch).GetMethod("ResolveParity", BindingFlags.Static | BindingFlags.NonPublic);
                var replacements = 0;
                foreach (var instruction in instructions)
                {
                    // These setters use playerNum % 2 solely to sign mesh offsets.
                    if (instruction.opcode == OpCodes.Rem)
                    {
                        instruction.opcode = OpCodes.Call;
                        instruction.operand = resolve;
                        replacements++;
                    }
                    yield return instruction;
                }
                if (replacements != 1)
                    throw new InvalidOperationException("HUD icon patch expected one player-number parity check.");
            }

            private static int ResolveParity(int playerNumber, int divisor)
            {
                var player = HeroController.players[playerNumber];
                if (_smallerHudController != null && player != null && _smallerHudController.IsTracked(player.hud))
                    return player.hud.direction > 0 ? 0 : 1;
                return playerNumber % divisor;
            }
        }

        internal static Vector2 GetHudOffsetRange()
        {
            var follow = SortOfFollow.GetInstance();
            var camera = follow == null ? null : follow.UICamera;
            if (camera == null) return new Vector2(1000f, 600f);
            var span = camera.ViewportToWorldPoint(new Vector3(1f, 1f, 5f)) -
                camera.ViewportToWorldPoint(new Vector3(0f, 0f, 5f));
            return new Vector2(Mathf.Min(10000f, Mathf.Ceil(Mathf.Abs(span.x) * 2f)),
                Mathf.Min(10000f, Mathf.Ceil(Mathf.Abs(span.y) * 2f)));
        }

        [HarmonyPatch(typeof(PlayerHUD), "SetPosition")]
        private static class HudPositionPatch
        {
            private static void Postfix(PlayerHUD __instance, int ___playerNum)
            {
                if (_smallerHudController != null) _smallerHudController.Apply(__instance, ___playerNum, true);
            }
        }

        [HarmonyPatch(typeof(PlayerHUD), "Start")]
        private static class SmallerHudStartPatch
        {
            private static void Postfix(PlayerHUD __instance, int ___playerNum)
            {
                if (_smallerHudController != null) _smallerHudController.Apply(__instance, ___playerNum, false);
            }
        }
    }

    internal sealed class SmallerHudController
    {
        private readonly List<HudScale> _scaledHuds = new List<HudScale>();

        internal bool IsTracked(PlayerHUD hud)
        {
            foreach (var entry in _scaledHuds)
                if (entry.Hud == hud) return true;
            return false;
        }

        internal void ApplySettings()
        {
            for (var playerNumber = 0; playerNumber < 4; playerNumber++) ApplySettings(playerNumber);
        }

        internal void ApplySettings(int playerNumber)
        {
            Release(playerNumber);
            if (!Plugin.Settings.EnableSmallerHud) return;
            var player = HeroController.players[playerNumber];
            if (player != null && player.hud != null) Apply(player.hud, playerNumber, false);
        }

        internal void Apply(PlayerHUD hud, int playerNumber, bool positionReset)
        {
            if (!Plugin.Settings.EnableSmallerHud || playerNumber < 0 || playerNumber > 3) return;
            var original = hud.transform.localScale;
            var originalPosition = hud.transform.localPosition;
            var tracked = false;
            for (var index = _scaledHuds.Count - 1; index >= 0; index--)
            {
                var entry = _scaledHuds[index];
                if (entry.Hud == null)
                    _scaledHuds.RemoveAt(index);
                else if (entry.Hud == hud)
                {
                    original = entry.Original;
                    if (positionReset)
                    {
                        entry.OriginalPosition = originalPosition;
                        _scaledHuds[index] = entry;
                    }
                    else originalPosition = entry.OriginalPosition;
                    tracked = true;
                }
            }
            // Setup positions a new HUD before parenting it to the UI camera.
            // Track it at Start, after that setup has finished.
            if (!tracked && positionReset) return;
            if (!tracked) _scaledHuds.Add(new HudScale(hud, playerNumber, original, originalPosition));
            var settings = Plugin.Settings.PlayerHuds[playerNumber];
            HudLayout.Set(hud, HudLayout.GetDirection(playerNumber));
            var scale = settings.ScaleLevel / 10f;
            hud.transform.localScale = new Vector3(original.x * scale, original.y * scale, original.z);
            hud.transform.localPosition = originalPosition +
                new Vector3(settings.OffsetX, settings.OffsetY, 0f);
        }

        internal void Release()
        {
            Release(-1);
        }

        private void Release(int playerNumber)
        {
            for (var index = _scaledHuds.Count - 1; index >= 0; index--)
            {
                var entry = _scaledHuds[index];
                if (entry.Hud == null)
                {
                    _scaledHuds.RemoveAt(index);
                    continue;
                }
                if (playerNumber >= 0 && entry.PlayerNumber != playerNumber) continue;
                entry.Hud.transform.localScale = entry.Original;
                entry.Hud.transform.localPosition = entry.OriginalPosition;
                HudLayout.Set(entry.Hud, entry.PlayerNumber % 2 == 0 ? 1 : -1);
                _scaledHuds.RemoveAt(index);
            }
        }

        private struct HudScale
        {
            internal readonly PlayerHUD Hud;
            internal readonly int PlayerNumber;
            internal readonly Vector3 Original;
            internal Vector3 OriginalPosition;

            internal HudScale(PlayerHUD hud, int playerNumber, Vector3 original, Vector3 originalPosition)
            {
                Hud = hud;
                PlayerNumber = playerNumber;
                Original = original;
                OriginalPosition = originalPosition;
            }
        }
    }

    internal static class HudLayout
    {
        private static readonly MethodInfo SetSpacing = typeof(PlayerHUD).GetMethod("SetSpacing", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo AvatarDirection = AccessTools.Field(typeof(PlayerHUD), "avatarFacingDirection");
        private static readonly FieldInfo PlusX = AccessTools.Field(typeof(Plus1Text), "x");
        private static readonly FieldInfo PlusY = AccessTools.Field(typeof(Plus1Text), "y");
        private static int _forcedDirection;

        internal static int GetDirection(int playerNumber)
        {
            if (_forcedDirection != 0) return _forcedDirection;
            var direction = playerNumber >= 0 && playerNumber < 4 && Plugin.Settings.EnableSmallerHud ?
                Plugin.Settings.PlayerHuds[playerNumber].LayoutDirection : 0;
            return direction == 0 ? (playerNumber % 2 == 0 ? 1 : -1) : direction;
        }

        internal static void Set(PlayerHUD hud, int direction)
        {
            _forcedDirection = direction;
            try { SetSpacing.Invoke(hud, new object[] { hud.secondAvatar.gameObject.activeSelf }); }
            finally { _forcedDirection = 0; }
        }

        internal static void Prepare(PlayerHUD hud, int direction)
        {
            hud.direction = direction;
            // Native SetSpacing expects an unsigned background width before selecting a side.
            hud.textBackground.SetSize(Mathf.Abs(hud.textBackground.width), hud.textBackground.height);
        }

        internal static void MirrorIconOffsets(PlayerHUD hud, int previousDirection)
        {
            if (previousDirection == hud.direction) return;
            foreach (var icon in hud.grenadeIcons)
            {
                var offset = icon.offset;
                offset.x = -offset.x;
                icon.SetOffset(offset);
            }
        }

        internal static void Finish(PlayerHUD hud, int playerNumber)
        {
            var direction = hud.direction;
            AvatarDirection.SetValue(hud, direction);
            hud.avatar.SetSize(Mathf.Abs(hud.avatar.width) * direction, hud.avatar.height);
            var offset = hud.avatar.offset;
            offset.x = Mathf.Abs(offset.x) * direction;
            hud.avatar.SetOffset(offset);
            hud.secondAvatar.SetSize(Mathf.Abs(hud.secondAvatar.width) * direction, hud.secondAvatar.height);
            MoveToSide(hud.noNameBackground.transform, direction);
            MoveToSide(hud.nameBackground.transform, direction);
            var background = hud.nameBackground.gameObject.activeSelf ? hud.nameBackground : hud.noNameBackground;
            hud.playerFrame.transform.localPosition = background.transform.localPosition;
            MoveToSide(hud.flexPowerIcon.transform, direction);
            if (hud.secondAvatar.gameObject.activeSelf)
                // The avatar is the HUD root. Keep the native offset in its
                // local space so HUD scaling also scales the portrait spacing.
                hud.secondAvatar.transform.localPosition = new Vector3(direction * 12f, -2f, 4f);
            hud.fuelSprite.SetAnchor(direction > 0 ? SpriteBase.ANCHOR_METHOD.MIDDLE_LEFT : SpriteBase.ANCHOR_METHOD.MIDDLE_RIGHT);
            hud.freeLifeText.SetupHudPosition(direction * 36f, playerNumber < 2 ? 1 : -1);
            PlusX.SetValue(hud.plusText, hud.plusText.transform.localPosition.x);
            PlusY.SetValue(hud.plusText, hud.plusText.transform.localPosition.y);
        }

        private static void MoveToSide(Transform transform, int direction)
        {
            var position = transform.localPosition;
            position.x = Mathf.Abs(position.x) * direction;
            transform.localPosition = position;
        }
    }
}
