using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Move_Together
{
    [StaticConstructorOnStartup]
    [HarmonyPatch(typeof(Pawn_DraftController), "GetGizmos")]
    public static class PawnGizmosPatch
    {
        private const string IconPath = "MoveTogether/UI/Commands/MoveTogether";

        private static readonly Texture2D Icon = ContentFinder<Texture2D>.Get(IconPath);

        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn_DraftController __instance)
        {
            if (!__instance.Drafted || MoveTogetherGameComponent.Instance == null)
            {
                return __result;
            }
            return Append(__result, __instance.pawn);
        }

        private static IEnumerable<Gizmo> Append(IEnumerable<Gizmo> source, Pawn pawn)
        {
            foreach (Gizmo gizmo in source)
            {
                yield return gizmo;
            }
            MoveTogetherGameComponent component = MoveTogetherGameComponent.Instance;
            yield return new Command_Toggle
            {
                defaultLabel = "MoveTogether.ToggleLabel".Translate(),
                defaultDesc = "MoveTogether.ToggleDesc".Translate(),
                icon = Icon,
                isActive = () => component.IsEnabled(pawn),
                toggleAction = () => component.SetEnabled(pawn, !component.IsEnabled(pawn))
            };
        }
    }
}
