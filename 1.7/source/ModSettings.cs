using UnityEngine;
using Verse;

namespace Move_Together
{
    public class ModSettings : Verse.ModSettings
    {
        public const float DefaultJoinRadius = 12f;
        public const float MinJoinRadius = 4f;
        public const float MaxJoinRadius = 50f;

        public static float JoinRadius = DefaultJoinRadius;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref JoinRadius, "joinRadius", DefaultJoinRadius);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                JoinRadius = Mathf.Clamp(JoinRadius, MinJoinRadius, MaxJoinRadius);
            }
        }
    }
}
