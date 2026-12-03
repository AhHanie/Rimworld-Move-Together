using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Move_Together
{
    [HarmonyPatch(typeof(MultiPawnGotoController), "IssueGotoJobs")]
    public static class GroupGotoPatch
    {
        public static void Postfix(List<Pawn> ___pawns, List<IntVec3> ___dests)
        {
            MoveTogetherGameComponent component = MoveTogetherGameComponent.Instance;
            if (component == null)
            {
                return;
            }
            try
            {
                component.RegisterOrder(___pawns, ___dests);
            }
            catch (Exception exception)
            {
                Logger.Exception(exception, "GroupGotoPatch");
            }
        }
    }
}
