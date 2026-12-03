using HarmonyLib;
using Verse;
using Verse.AI;

namespace Move_Together
{
    [HarmonyPatch(typeof(Pawn_PathFollower), "SetupMoveIntoNextCell")]
    public static class CellCostPatch
    {
        private const float MaxCellCost = 450f;

        [HarmonyInfix(typeof(Pawn_PathFollower), "CostToMoveIntoCell", typeof(IntVec3))]
        public static float Postfix(float __result, IntVec3 c, Pawn ___pawn)
        {
            if (!MoveTogetherGameComponent.Followers.TryGetValue(___pawn.thingIDNumber, out PaceAdjustment adjustment))
            {
                return __result;
            }
            Job job = ___pawn.jobs.curJob;
            if (!ReferenceEquals(job, adjustment.Job) || job.loadID != adjustment.JobLoadId)
            {
                return __result;
            }
            float room = MaxCellCost - __result;
            if (room <= 0f)
            {
                return __result;
            }
            IntVec3 position = ___pawn.Position;
            float extra = c.x != position.x && c.z != position.z ? adjustment.Diagonal : adjustment.Cardinal;
            return extra < room ? __result + extra : __result + room;
        }
    }
}
