using UnityEngine;
using Verse;

namespace Move_Together
{
    public static class ModSettingsWindow
    {
        public static void Draw(Rect parent)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(parent);

            listing.Label("MoveTogether.SettingsJoinRadius".Translate(ModSettings.JoinRadius.ToString("0")), -1f, "MoveTogether.SettingsJoinRadiusDesc".Translate());
            float radius = listing.Slider(ModSettings.JoinRadius, ModSettings.MinJoinRadius, ModSettings.MaxJoinRadius);
            ModSettings.JoinRadius = Mathf.Clamp(Mathf.Round(radius), ModSettings.MinJoinRadius, ModSettings.MaxJoinRadius);
            listing.Gap(6f);
            listing.Label("MoveTogether.SettingsJoinRadiusExplain".Translate());
            listing.Gap(12f);

            if (listing.ButtonText("MoveTogether.SettingsReset".Translate()))
            {
                ModSettings.JoinRadius = ModSettings.DefaultJoinRadius;
            }

            listing.End();
        }
    }
}
