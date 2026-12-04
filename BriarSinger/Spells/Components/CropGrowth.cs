using System;
using BriarSinger.Core;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace BriarSinger.Spells.Components
{
    public static class CropGrowth
    {
        private const int AreaRadius = 1; //3x3

        private static string GrownKey => $"{ModEntry.UniqueID}/CropGrownDay";

        private static bool GrownToday(HoeDirt dirt) =>
            dirt.modData.TryGetValue(GrownKey, out string day) && day == Game1.Date.TotalDays.ToString();

        private static HoeDirt GetDirt(GameLocation location, Vector2 tile)
        {
            if (location.terrainFeatures.TryGetValue(tile, out var feature) && feature is HoeDirt dirt)
                return dirt;
            if (location.objects.TryGetValue(tile, out var obj) && obj is IndoorPot pot)
                return pot.hoeDirt.Value;
            return null;
        }

        private static bool CanGrow(GameLocation location, Vector2 tile)
        {
            HoeDirt dirt = GetDirt(location, tile);
            Crop crop = dirt?.crop;
            return crop != null && !crop.dead.Value && !crop.fullyGrown.Value && !GrownToday(dirt);
        }

        public static List<Vector2> GrowableTiles(GameLocation location, Vector2 center)
        {
            var result = new List<Vector2>();
            for (int dx = -AreaRadius; dx <= AreaRadius; dx++) 
                for (int dy = -AreaRadius; dy <= AreaRadius; dy++)
                {
                    Vector2 tile = center + new Vector2(dx, dy);
                    if (CanGrow(location, tile)) result.Add(tile);
                }
            return result;
        }

        public static int DaysToAdvance(Crop crop)
        {
            var data = crop.GetData();
            if (data == null) return 0;

            int total = data.DaysInPhase.Sum();
            return Math.Max(2, (int)Math.Ceiling(total / 4.0));
        }

        public static void Grow(GameLocation location, Vector2 tile)
        {
            HoeDirt dirt = GetDirt(location, tile);
            Crop crop = dirt?.crop;
            if (crop == null) return;

            AdvanceDays(crop, DaysToAdvance(crop));
            dirt.modData[GrownKey] = Game1.Date.TotalDays.ToString();

            // TODO add jumino effect here
        }

        //move crops forward
        private static void AdvanceDays(Crop crop, int days)
        {
            for (int d = 0; d < days; d++)
            {
                int last = crop.phaseDays.Count - 1;
                if (crop.fullyGrown.Value || crop.currentPhase.Value >= last) break; //stops if the crop is done

                crop.dayOfCurrentPhase.Value++;
                if (crop.dayOfCurrentPhase.Value >= crop.phaseDays[crop.currentPhase.Value])
                {
                    crop.currentPhase.Value++;
                    crop.dayOfCurrentPhase.Value = 0;

                    //skip zero day phases
                    while (crop.currentPhase.Value < last && crop.phaseDays[crop.currentPhase.Value] <= 0)
                        crop.currentPhase.Value++;
                }
            }

            crop.fullyGrown.Value = crop.dayOfCurrentPhase.Value <= 0
                && crop.currentPhase.Value >= crop.phaseDays.Count - 1;
        }
    }
}