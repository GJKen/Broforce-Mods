using UnityEngine;

namespace AquabroMod
{
    // World-space contact for the 128px skill sheets, anchored at source (64,112).
    internal struct SkillContactMask
    {
        internal readonly int Kind;
        internal readonly float X, Y, Facing, Scale;
        private readonly int frame;
        private readonly PixelMask mask;

        internal SkillContactMask(int kind, float x, float y, float facing, float scale, int frame)
        {
            Kind = kind; X = x; Y = y; Facing = facing; Scale = scale; this.frame = frame;
            mask = MaskForKind(kind);
        }

        internal static PixelMask MaskForKind(int kind)
        {
            switch (kind)
            {
                case 0: return TidalWavePixelMask.Mask;
                case 1: return SharkPixelMask.Mask;
                case 2: return MaelstromPixelMask.Mask;
                default: return SpringPixelMask.Mask;
            }
        }

        private float PixelX(float x) { return 64f + (x - X) * Facing / Scale; }
        private float PixelY(float y) { return 112f - (y - Y) / Scale; }

        internal bool Contains(float x, float y, float margin)
        {
            return mask.Contains(frame, PixelX(x), PixelY(y), margin / Scale);
        }

        internal bool IntersectsRect(Bounds bounds)
        {
            Vector3 min = bounds.min, max = bounds.max;
            return IntersectsRect(min.x, min.y, max.x, max.y);
        }

        internal bool IntersectsRect(float left, float bottom, float right, float top)
        {
            // Keep the five-pixel margin above the support floor/waterline.
            float floor = Y + 1f;
            if (top <= floor) return false;
            bottom = Mathf.Max(bottom, floor);
            return mask.IntersectsRect(frame, PixelX(left), PixelY(top), PixelX(right), PixelY(bottom), 5f / Scale, null);
        }

        internal bool IntersectsBody(Unit target)
        {
            float halfWidth = Mathf.Max(1f, target.width * .5f);
            return IntersectsRect(target.X - halfWidth, target.Y, target.X + halfWidth,
                target.Y + Mathf.Max(target.headHeight, target.height));
        }

        internal bool IntersectsVisibleRect(Collider contact)
        {
            Bounds bounds = contact.bounds;
            if (bounds.max.y <= Y + 1f) return false;
            float originX = X, originY = Y, scale = Scale, facing = Facing;
            return mask.IntersectsRect(frame, PixelX(bounds.min.x), PixelY(bounds.max.y),
                PixelX(bounds.max.x), PixelY(Mathf.Max(Y + 1f, bounds.min.y)), 5f / Scale,
                delegate(float px, float py) {
                    return Aquabro.WaterContactVisible(originX, originY + 8f * scale,
                        originX + (px - 64f) * facing * scale, originY + (112f - py) * scale, contact);
                });
        }
    }
}
