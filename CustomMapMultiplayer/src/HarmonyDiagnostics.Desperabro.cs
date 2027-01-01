using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Networking;

namespace CustomMapMultiplayer
{
    internal static partial class HarmonyDiagnostics
    {
        private static readonly FieldInfo MariachiParent = AccessTools.Field(typeof(Desperabro), "desperabro");
        private static readonly FieldInfo MariachiCampa = AccessTools.Field(typeof(Desperabro), "campaBro");
        private static readonly FieldInfo MariachiQuino = AccessTools.Field(typeof(Desperabro), "quinoBro");
        private static readonly FieldInfo MariachiSerenading = AccessTools.Field(typeof(Desperabro), "isSerenading");
        private static readonly MethodInfo MariachiStart = AccessTools.Method(typeof(Desperabro), "StartSerenading", null, null);
        private static readonly MethodInfo MariachiStop = AccessTools.Method(typeof(Desperabro), "StopSerenading", null, null);
        private static readonly MethodInfo MariachiFinishAudio = AccessTools.Method(typeof(Desperabro), "FinishSerenadingAudio", null, null);
        private static readonly HashSet<NID> MariachiFinishing = new HashSet<NID>(new WorldIdComparer());
        private static Desperabro _mariachiUpdateSource;

        private struct MariachiFinishState
        {
            public bool IsOwner;
            public Unit PreviousStatusSource;
        }

        private static void PatchMariachiSynchronization()
        {
            PatchDesperabroSlide();
            PatchWorldMethod(AccessTools.Method(typeof(Desperabro), "SetupMariachiBro", null, null), null, "MariachiSetupPostfix");
            PatchWorldMethod(AccessTools.Method(typeof(Desperabro), "Start", null, null), null, "MariachiInitializedPostfix");
            PatchWorldMethod(AccessTools.Method(typeof(Desperabro), "Update", null, null), "MariachiUpdatePrefix", null, null, "MariachiUpdateFinalizer");
            PatchWorldMethod(AccessTools.Method(typeof(Map), "MakeMooksDance", null, null), "MariachiDancePrefix", null);
            PatchWorldMethod(MariachiStart, null, "MariachiStartPostfix");
            PatchWorldMethod(MariachiStop, "MariachiStopPrefix", "MariachiStopPostfix");
            PatchWorldMethod(AccessTools.Method(typeof(Desperabro), "UseSpecial", null, null), "MariachiOwnerPrefix", null);
            PatchWorldMethod(AccessTools.Method(typeof(Desperabro), "FinishSerenadingAndUnleashHell", null, null),
                "MariachiFinishPrefix", "MariachiFinishPostfix", null, "MariachiFinishFinalizer");
        }

        private static bool IsMariachiSession()
        {
            return _worldEpoch != 0 && IsWorldSession();
        }

        private static bool MariachiOwnerPrefix(Desperabro __instance)
        {
            // Replicas receive reliable transitions, rather than replaying special
            // animation/input and independently producing the ending shock wave.
            return !IsMariachiSession() || __instance.IsMine;
        }

        private static void MariachiUpdatePrefix(Desperabro __instance, out Desperabro __state)
        {
            __state = _mariachiUpdateSource;
            if (IsMariachiSession())
                _mariachiUpdateSource = __instance;
        }

        private static Exception MariachiUpdateFinalizer(Desperabro __instance, Desperabro __state, Exception __exception)
        {
            _mariachiUpdateSource = __state;
            return __exception;
        }

        private static bool MariachiDancePrefix(float x, float y, float xRange, float yRange, float time)
        {
            var hero = _mariachiUpdateSource;
            if (!IsMariachiSession() || hero == null) return true;
            var idle = xRange == 112f && yRange == 28f && time == 0.666f;
            if (!idle && (xRange != 200f || yRange != 64f || time != 0.2f)) return true;
            // Idle animation runs inside the same Update context as the special scan.
            if ((bool)MariachiSerenading.GetValue(hero) == idle) return true;
            // Band members also run this native scan in their own Update. Their
            // duplicate scans must not renew dancingTime on non-owned targets
            // while the status authority guard rejects the matching Stun call.
            if (hero.mariachiBroType != Desperabro.MariachiBroType.Desperabro || !hero.IsMine) return false;

            // One source-owned pulse replaces the per-replica map scan. Each target
            // owner's copy applies the native virtual Dance call for its own units.
            ApplyMariachiDance(x, y, xRange, yRange, time);
            var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream))
            {
                WriteWorldId(writer, hero.Nid); writer.Write(x); writer.Write(y); writer.Write(idle);
            }
            global::Networking.Networking.UnreliableRPC<long, byte[]>(PID.TargetOthers, true, false,
                new RpcSignature<long, byte[]>(ReceiveMariachiDanceRPC), _worldEpoch, stream.ToArray());
            // A 0.2s renewal must not spend another native batch interval queued.
            _worldHitMessagesPending = true;
            return false;
        }

        private static void ApplyMariachiDance(float x, float y, float xRange, float yRange, float time)
        {
            if (Map.units == null) return;
            for (var i = Map.units.Count - 1; i >= 0; i--)
            {
                var unit = Map.units[i];
                if (unit == null || unit.playerNum >= 0 || unit.invulnerable || !unit.IsMine || !IsWorldObject(unit)) continue;
                var dx = unit.X - x;
                if (System.Math.Abs(dx) - xRange >= unit.width || unit.Y == y && dx == 0f) continue;
                var dy = unit.Y + unit.height / 2f + 3f - y;
                if (System.Math.Abs(dy) - yRange < unit.height) unit.Dance(time);
            }
        }

        [AllowedRPC]
        private static void ReceiveMariachiDanceRPC(long epoch, byte[] bytes)
        {
            if (!IsMariachiSession() || epoch != _worldEpoch || RPCController.CurrentRPC == null) return;
            NID id; float x, y; bool idle;
            using (var reader = new BinaryReader(new MemoryStream(bytes)))
            { id = ReadWorldId(reader); x = reader.ReadSingle(); y = reader.ReadSingle(); idle = reader.ReadBoolean(); }
            if (id.Sid != Connect.SessionID) return;
            var hero = Registry.GetObject(id) as Desperabro;
            if (hero == null || hero.IsMine || hero.mariachiBroType != Desperabro.MariachiBroType.Desperabro ||
                (bool)MariachiSerenading.GetValue(hero) == idle ||
                RPCController.CurrentRPC.messageInfo.Sender != (hero.Owner == PID.TargetServer ? PID.ServerID : hero.Owner)) return;
            ApplyMariachiDance(x, y, idle ? 112f : 200f, idle ? 28f : 64f, idle ? 0.666f : 0.2f);
        }

        private static void MariachiSetupPostfix(Desperabro __instance, int __1, int __3)
        {
            if (!IsMariachiSession() || __1 < 0 || __1 >= HeroController.players.Length ||
                HeroController.players[__1] == null || (__3 != 0 && __3 != 1)) return;
            var parent = HeroController.players[__1].character as Desperabro;
            if (parent == null || parent == __instance || parent.Owner != __instance.Owner ||
                parent.mariachiBroType != Desperabro.MariachiBroType.Desperabro) return;
            // Native Setup initializes the instrument, but only SpawnMariachiBand
            // establishes these links, and that method runs on the owner alone.
            MariachiParent.SetValue(__instance, parent);
            (__3 == 0 ? MariachiCampa : MariachiQuino).SetValue(parent, __instance);
            MariachiInitializedPostfix(__instance);
        }

        private static void MariachiInitializedPostfix(Desperabro __instance)
        {
            // BroBase.Start disables owner sync, even when Setup ran first.
            // Partners have no directional input to enable it again afterward.
            if (IsMariachiSession() && __instance.mariachiBroType != Desperabro.MariachiBroType.Desperabro &&
                __instance.IsMine && !__instance.Syncronize) __instance.EnableSyncing(true, true);
        }

        private static void MariachiStartPostfix(Desperabro __instance)
        {
            if (IsMariachiSession() && __instance.IsMine &&
                __instance.mariachiBroType == Desperabro.MariachiBroType.Desperabro)
                SendMariachiTransition(__instance, true, false);
        }

        private static void MariachiStopPrefix(Desperabro __instance, out bool __state)
        {
            __state = (bool)MariachiSerenading.GetValue(__instance);
        }

        private static void MariachiStopPostfix(Desperabro __instance, bool __state)
        {
            if (__state && IsMariachiSession() && __instance.IsMine &&
                __instance.mariachiBroType == Desperabro.MariachiBroType.Desperabro &&
                !MariachiFinishing.Contains(__instance.Nid))
                SendMariachiTransition(__instance, false, false);
        }

        private static bool MariachiFinishPrefix(Desperabro __instance, out MariachiFinishState __state)
        {
            __state = new MariachiFinishState { PreviousStatusSource = _worldStatusSource };
            __state.IsOwner = IsMariachiSession() && __instance.IsMine &&
                __instance.mariachiBroType == Desperabro.MariachiBroType.Desperabro;
            if (__state.IsOwner)
            {
                MariachiFinishing.Add(__instance.Nid);
                _worldStatusSource = __instance;
            }
            return !IsMariachiSession() || __instance.IsMine;
        }

        private static void MariachiFinishPostfix(Desperabro __instance, MariachiFinishState __state)
        {
            if (!__state.IsOwner) return;
            MariachiFinishing.Remove(__instance.Nid);
            SendMariachiTransition(__instance, false, true);
        }

        private static Exception MariachiFinishFinalizer(Desperabro __instance, MariachiFinishState __state, Exception __exception)
        {
            if (__state.IsOwner) MariachiFinishing.Remove(__instance.Nid);
            _worldStatusSource = __state.PreviousStatusSource;
            return __exception;
        }

        private static void ReplayMariachiFinishWaveVisual(Desperabro hero)
        {
            var wave = EffectsController.CreateMusicalShockWave(hero.X, hero.Y + hero.headHeight, 64f);
            if (wave == null) return;
            wave.playerNum = hero.playerNum;
            wave.avoidObject = hero;
            wave.origins = hero;
            // The owning hero already ran the gameplay wave. Replicas render its
            // ground poofs and sound while owner state sync carries enemy effects.
            wave.damageMooks = false;
            wave.knockMooks = false;
            wave.damageGround = false;
            wave.stunUnits = false;
            wave.smashCrates = false;
        }

        private static void SendMariachiTransition(Desperabro hero, bool active, bool flash)
        {
            global::Networking.Networking.RPC<long, NID, bool, bool>(PID.TargetOthers,
                new RpcSignature<long, NID, bool, bool>(ReceiveMariachiTransitionRPC), _worldEpoch, hero.Nid, active, flash, false);
        }

        [AllowedRPC]
        private static void ReceiveMariachiTransitionRPC(long epoch, NID id, bool active, bool flash)
        {
            if (!IsMariachiSession() || epoch != _worldEpoch || id.Sid != Connect.SessionID ||
                RPCController.CurrentRPC == null) return;
            var hero = Registry.GetObject(id) as Desperabro;
            if (hero == null || hero.IsMine || hero.mariachiBroType != Desperabro.MariachiBroType.Desperabro ||
                RPCController.CurrentRPC.messageInfo.Sender != (hero.Owner == PID.TargetServer ? PID.ServerID : hero.Owner)) return;
            if (active)
            {
                // Start retains the native presentation and timer. Its spawn
                // method already excludes nonowners, so no extra band is created.
                if (!(bool)MariachiSerenading.GetValue(hero)) MariachiStart.Invoke(hero, null);
                return;
            }
            if ((bool)MariachiSerenading.GetValue(hero)) MariachiFinishAudio.Invoke(hero, null);
            MariachiStop.Invoke(hero, null);
            var campa = MariachiCampa.GetValue(hero) as Desperabro;
            var quino = MariachiQuino.GetValue(hero) as Desperabro;
            if (campa != null) MariachiStop.Invoke(campa, null);
            if (quino != null) MariachiStop.Invoke(quino, null);
            if (flash)
            {
                FullScreenFlashEffect.FlashHot(1f, hero.transform.position);
                ReplayMariachiFinishWaveVisual(hero);
            }
            // Blind/shock wave/statistics/jump remain on the original owning
            // Finish stack. Native position sync supplies the replica's jump.
        }
    }
}
