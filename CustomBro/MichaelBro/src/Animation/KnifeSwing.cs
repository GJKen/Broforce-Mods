using System;

namespace MichaelBroMod
{
    // One clock drives the visible knife poses and contact-frame event.
    internal sealed class KnifeSwing
    {
        internal const float Duration = 0.36f;
        internal const float ComboDuration = 0.81f;
        private const int ContactFrame = 3;
        // The visible raised pose is the first contact pose in the saved action.
        private const float ContactPoseStart = 0.09f;
        private const float ComboInterval = 0.18f;
        private const float RecoveryStart = 0.23f;
        internal float Elapsed { get; private set; }
        internal bool Active { get; private set; }
        internal bool Combo { get; private set; }
        internal int Contacts { get; private set; }
        internal int Frame
        {
            get
            {
                if (Combo) return System.Math.Min(17, (int)(Elapsed / 0.045f));
                if (Elapsed < ContactPoseStart) return System.Math.Min(2, (int)(Elapsed / 0.045f));
                if (Elapsed < 0.17f) return ContactFrame;
                if (Elapsed < RecoveryStart) return ContactFrame + 1;
                return System.Math.Min(7, 5 + (int)((Elapsed - RecoveryStart) / 0.045f));
            }
        }

        internal bool Begin()
        { return Begin(false); }

        internal bool Begin(bool combo)
        {
            if (Active) return false;
            Active = true;
            Combo = combo;
            Contacts = 0;
            Elapsed = 0f;
            return true;
        }

        // Apply damage as soon as the displayed arm enters the downstroke pose.
        internal bool Advance(float seconds)
        {
            Contacts = 0;
            if (!Active || seconds <= 0f) return false;
            int previousContacts = PassedContacts;
            Elapsed += seconds;
            Contacts = PassedContacts - previousContacts;
            if (Elapsed >= (Combo ? ComboDuration : Duration)) Active = false;
            return Contacts > 0;
        }

        private int PassedContacts
        {
            get
            {
                if (!Combo) return Elapsed >= ContactPoseStart ? 1 : 0;
                // Four visible sweeps at source poses 3, 7, 11 and 15.
                return System.Math.Max(0, System.Math.Min(4, 1 + (int)System.Math.Floor((Elapsed - ContactPoseStart) / ComboInterval)));
            }
        }

        internal bool ContactWithin(float seconds)
        {
            int passed = PassedContacts;
            return Active && passed < (Combo ? 4 : 1) && ContactPoseStart + passed * ComboInterval <= Elapsed + seconds;
        }

        internal void Cancel() { Active = false; Combo = false; Contacts = 0; Elapsed = 0f; }
    }
}
