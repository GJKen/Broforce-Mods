using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace CustomMapMultiplayer
{
    internal static partial class HarmonyDiagnostics
    {
        private sealed class WorldIdComparer : IEqualityComparer<NID>
        {
            public bool Equals(NID a, NID b) { return a == b; }
            public int GetHashCode(NID id) { return id.GetHashCode(); }
        }

        private static readonly FieldInfo WorldRegistryListVersion = AccessTools.Field(typeof(List<NID>), "_version");
        private static readonly HashSet<NID> WorldRegistryRemovedIds = new HashSet<NID>(new WorldIdComparer());
        private static List<NID> _worldRegistryRemovedList;
        private static int _worldRegistryRemovedVersion;

        private static IEnumerable<CodeInstruction> WorldRegistryLookupTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            var contains = typeof(List<NID>).GetMethod("Contains");
            var indexed = GetPatchMethod("ContainsWorldDestroyedId");
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(contains))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = indexed;
                }
                yield return instruction;
            }
        }

        private static bool ContainsWorldDestroyedId(List<NID> ids, NID id)
        {
            if (!IsWorldSession()) return ids.Contains(id);
            // Count alone misses remove/add and indexed replacements. The native list
            // version covers every mutation, including those made by other mods.
            var version = (int)WorldRegistryListVersion.GetValue(ids);
            if (!ReferenceEquals(ids, _worldRegistryRemovedList) || version != _worldRegistryRemovedVersion)
            {
                WorldRegistryRemovedIds.Clear();
                for (var i = 0; i < ids.Count; i++) WorldRegistryRemovedIds.Add(ids[i]);
                _worldRegistryRemovedList = ids;
                _worldRegistryRemovedVersion = version;
            }
            return WorldRegistryRemovedIds.Contains(id);
        }

        private static void ClearWorldRegistryLookup()
        {
            WorldRegistryRemovedIds.Clear();
            _worldRegistryRemovedList = null;
            _worldRegistryRemovedVersion = 0;
        }

        private static void RecordWorldDestroyedId(NID id)
        {
            var ids = Registry.DestroyedMapObjects;
            if (ContainsWorldDestroyedId(ids, id)) return;
            ids.Add(id);
            // Our own append is known: keep the index current across sibling
            // component removals. Native/mod mutations still rebuild by version.
            if (!IsWorldSession()) return;
            WorldRegistryRemovedIds.Add(id);
            _worldRegistryRemovedVersion = (int)WorldRegistryListVersion.GetValue(ids);
        }
    }
}
