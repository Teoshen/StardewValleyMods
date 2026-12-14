using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Monsters;
using StardewValley.Projectiles;
using StardewValley.TerrainFeatures;

namespace BriarSinger.Spells.Components
{ 
        internal static class SirensCall
    {
        public const string BuffId = "Teoshen.BriarSinger_SirensCall";
        private const int DurationMs = 120_000;

        public static void Apply(Farmer who)
        {
            var buff = new Buff(
                id: BuffId,
                displayName: "Siren's Call", //TODO i18n
                description: "Fish are called to your location.", //TODO i18n
                iconTexture: Game1.content.Load<Texture2D>("BriarSinger/SirensCallIcon"), //TODO don't forget to make this
                iconSheetIndex: 0,
                duration: DurationMs);

            who.applyBuff(buff);
        }

        public static bool IsActive(Farmer who) => who.hasBuff(BuffId);
    } 
}