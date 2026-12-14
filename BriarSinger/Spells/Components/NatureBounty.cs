using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Monsters;
using StardewValley.TerrainFeatures;
using SObject = StardewValley.Object;

namespace BriarSinger.Spells.Components
{

    public static class NaturesBounty
    {
        private static readonly Vector2[] Neighbors =
        {
        new(-1, -1), new(0, -1), new(1, -1),
        new(-1, 0),             new(1, 0),
        new(-1, 1), new(0, 1), new(1, 1),
    };

        private static string[] PoolFor(Season season) => season switch
        {
            Season.Spring => new[] { "(O)16", "(O)18", "(O)20", "(O)22", "(O)399" },
            Season.Summer => new[] { "(O)396", "(O)398", "(O)402" },
            Season.Fall => new[] { "(O)404", "(O)406", "(O)408", "(O)410" },
            _ => new[] { "(O)412", "(O)414", "(O)416", "(O)418", "(O)283" },
        };

        private static bool CanPlaceForageAt(GameLocation location, Vector2 tile)
        {
            int x = (int)tile.X, y = (int)tile.Y;

            if (location.terrainFeatures.TryGetValue(tile, out var feature) && feature is not Grass)
                return false;

            return !location.objects.ContainsKey(tile)
                && location.isTileLocationOpen(new xTile.Dimensions.Location(x, y))
                && location.doesTileHaveProperty(x, y, "Diggable", "Back") != null;
        }

        public static List<Vector2> ValidTiles(Farmer caster)
        {
            var result = new List<Vector2>();
            foreach (Vector2 offset in Neighbors)
            {
                Vector2 tile = caster.Tile + offset;
                if (CanPlaceForageAt(caster.currentLocation, tile))
                    result.Add(tile);
            }
            return result;
        }

        public static void PlaceForage(GameLocation location, Vector2 tile)
        {
            string[] pool = PoolFor(location.GetSeason());
            string id = pool[Game1.random.Next(pool.Length)];

            SObject forage = ItemRegistry.Create<SObject>(id);
            forage.IsSpawnedObject = true;
            forage.TileLocation = tile;
            location.objects.Add(tile, forage);

            Roots.SpawnGreenPulse(location, tile * 64f + new Vector2(32f, 32f), 32);
        }
    }
}