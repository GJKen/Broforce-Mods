using System.Collections.Generic;

namespace EnemyAIEnhancement
{
    // Unity's Mono default enum comparer boxes keys on every configuration lookup.
    internal sealed class EnemyIdComparer : IEqualityComparer<EnemyId>
    {
        internal static readonly EnemyIdComparer Instance = new EnemyIdComparer();
        public bool Equals(EnemyId x, EnemyId y) { return x == y; }
        public int GetHashCode(EnemyId value) { return (int)value; }
    }
}
