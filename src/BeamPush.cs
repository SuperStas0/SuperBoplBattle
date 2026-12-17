using System.Collections.Generic;
using System.Reflection.Emit;
using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(DetPhysics), "renderBeams")]
public static class BeamPush {
    private static readonly Dictionary<int, double> multipliers = new Dictionary<int, double>();

    public static void set(int playerId, double multiplier) {
        multipliers[playerId] = multiplier;
    }

    public static Fix scaled(Fix force, DetPhysics physics, int index) {
        double multiplier;
        if (!multipliers.TryGetValue(physics.beamBodies[index].ownerId, out multiplier) || multiplier == 1.0) return force;
        return force * (Fix)multiplier;
    }

    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> transpiler(IEnumerable<CodeInstruction> instructions) {
        var forces = new HashSet<System.Reflection.FieldInfo> {
            AccessTools.Field(typeof(DetPhysics), nameof(DetPhysics.beamPlatformPushForce)),
            AccessTools.Field(typeof(DetPhysics), nameof(DetPhysics.beamBlackHolePushForce)),
            AccessTools.Field(typeof(DetPhysics), nameof(DetPhysics.beamRigidBodyPushFOrce))
        };
        var replacement = AccessTools.Method(typeof(BeamPush), nameof(scaled));
        var codes = new List<CodeInstruction>(instructions);
        var replaced = 0;
        for (var i = 0; i < codes.Count; i++) {
            if (codes[i].opcode != OpCodes.Ldfld || !forces.Contains(codes[i].operand as System.Reflection.FieldInfo)) continue;
            CodeInstruction index = null;
            for (var j = i - 1; j > 0; j--) {
                if (codes[j].opcode != OpCodes.Ldelema || (System.Type)codes[j].operand != typeof(DetPhysics.BeamBody)) continue;
                index = codes[j - 1];
                break;
            }
            if (index == null || !index.IsLdloc()) throw new System.InvalidOperationException("DetPhysics.renderBeams: beam index not found");
            codes.Insert(i + 1, new CodeInstruction(OpCodes.Ldarg_0));
            codes.Insert(i + 2, new CodeInstruction(index.opcode, index.operand));
            codes.Insert(i + 3, new CodeInstruction(OpCodes.Call, replacement));
            i += 3;
            replaced++;
        }
        if (replaced != 3) throw new System.InvalidOperationException("DetPhysics.renderBeams: beam push forces not found");
        return codes;
    }
}
