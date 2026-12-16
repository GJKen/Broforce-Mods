using UnityEngine;

namespace MichaelBroMod
{
    internal sealed class SlaughterMark
    {
        internal readonly Unit Target;
        private readonly SlaughterSprite sprite;
        private float elapsed;

        internal SlaughterMark(MichaelBro owner, Material body, Unit target)
        {
            Target = target;
            sprite = new SlaughterSprite(owner, body, "MichaelBro Hunt Mark", "specialAnim.png",
                13, 32, 32, 16f, 16f);
        }

        internal bool Step(float seconds)
        {
            if (Target == null || Target.destroyed || Target.health <= 0) return false;
            elapsed += Mathf.Max(0f, seconds);
            // Stamp left to right over 390ms, then hold the final frame until death.
            // Visible pixels end at row 26: ten pixels below the 16px pivot.
            // A 12px minimum center keeps the mark two pixels above the feet.
            if (Target.gameObject.activeInHierarchy)
                sprite.Draw(Target.X, Target.Y + Mathf.Max(12f, Target.height * 0.5f),
                    Mathf.Min(12, (int)(elapsed / 0.03f)), 1);
            else sprite.Hide();
            return true;
        }

        internal void Destroy() { sprite.Destroy(); }
    }
}
