using System;
using System.Collections.Generic;

namespace JotabroMod
{
    // Pure timing rules, shared by the runtime and deterministic tests.
    internal sealed class TimeStopState
    {
        internal const float Duration = 5f;
        internal const float TimeBroDuration = 2.3f;
        private readonly List<Permit> permits = new List<Permit>();
        private int pendingCaster;
        private float activationRemaining;
        internal int Revision { get; private set; }
        internal bool IsActivating { get { return activationRemaining > 0f; } }
        internal bool IsRecovering { get; private set; }

        private struct Permit
        {
            internal int Actor;
            internal float Remaining;
            internal bool SustainsStop;
        }

        internal bool Active { get { return IsActivating || IsRecovering || Remaining > 0f; } }
        internal float Remaining
        {
            get
            {
                float remaining = 0f;
                foreach (Permit permit in permits)
                    if (permit.SustainsStop) remaining = System.Math.Max(remaining, permit.Remaining);
                return remaining;
            }
        }

        internal bool CanActivate(int actor) { return !IsActivating && !IsRecovering && !CanMove(actor); }

        internal bool CanEndEarly(int actor)
        {
            if (IsActivating || IsRecovering) return false;
            foreach (Permit permit in permits)
                if (permit.Actor == actor && permit.SustainsStop && permit.Remaining > 0f) return true;
            return false;
        }

        internal bool TryEndEarly(int actor)
        {
            if (!CanEndEarly(actor)) return false;
            BeginRecovery();
            return true;
        }

        internal bool CanMove(int actor)
        {
            if (IsActivating || IsRecovering) return false;
            foreach (Permit permit in permits)
                if (permit.Actor == actor && permit.Remaining > 0f) return true;
            return false;
        }

        internal bool BeginCast(int actor, float effectDuration)
        {
            if (!CanActivate(actor)) return false;
            pendingCaster = actor;
            activationRemaining = effectDuration;
            Revision++;
            return true;
        }

        internal bool RespondAsTimeBro(int actor)
        {
            if (!Active || !CanActivate(actor)) return false;
            Grant(actor, TimeBroDuration, false);
            return true;
        }

        private void Grant(int actor, float duration, bool sustainsStop)
        {
            Permit permit = new Permit();
            permit.Actor = actor;
            permit.Remaining = duration;
            permit.SustainsStop = sustainsStop;
            permits.Add(permit);
            Revision++;
        }

        internal void Advance(float seconds)
        {
            if (IsRecovering) return;
            if (IsActivating)
            {
                float spent = System.Math.Min(seconds, activationRemaining);
                activationRemaining -= spent;
                seconds -= spent;
                if (IsActivating) return;
                Grant(pendingCaster, Duration, true);
            }
            for (int i = permits.Count - 1; i >= 0; i--)
            {
                Permit permit = permits[i];
                permit.Remaining -= seconds;
                if (permit.Remaining <= 0f)
                {
                    permits.RemoveAt(i);
                    Revision++;
                }
                else permits[i] = permit;
            }
        }

        internal void BeginRecovery()
        {
            permits.Clear();
            activationRemaining = 0f;
            pendingCaster = 0;
            IsRecovering = true;
            Revision++;
        }

        internal void CompleteRecovery()
        {
            IsRecovering = false;
            Revision++;
        }

        internal void Remove(int actor)
        {
            if (IsActivating && pendingCaster == actor)
            {
                activationRemaining = 0f;
                Revision++;
            }
            for (int i = permits.Count - 1; i >= 0; i--)
                if (permits[i].Actor == actor)
                {
                    permits.RemoveAt(i);
                    Revision++;
                }
        }
    }
}
