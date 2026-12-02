using BriarSinger.Core;
using BriarSinger.Spells;
using BriarSinger.Spells.Spell_Tools;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Tools;
using static BriarSinger.Framework.HarpSword;
namespace BriarSinger.Framework;
using StardewValley.Buildings;

internal class JuniperMenu : IClickableMenu
{
    private const int WindowWidth = 800;
    private const int WindowHeight = 600;
    private const int TabHeight = 64;
    private const int TabWidth = 220;

    private readonly List<JuniperTab> pages;
    private readonly List<ClickableComponent> tabButtons = new();
    private int currentTab;

    public JuniperMenu()
        : base((Game1.uiViewport.Width - WindowWidth) / 2,
            (Game1.uiViewport.Height - WindowHeight) / 2,
            WindowWidth, WindowHeight, true)
    {
        //Tab content draw area
        var content = new Rectangle(xPositionOnScreen + 32, yPositionOnScreen + 32,
            WindowWidth - 64, WindowHeight - 64);

        pages = new List<JuniperTab> { new OfferingsTab(content), new UpgradesTab(content), new BundleTab(content) };

        //One button per tab
        for (int i = 0; i < pages.Count; i++)
        {
            tabButtons.Add(new ClickableComponent(
                new Rectangle(xPositionOnScreen + 16 + i * (TabWidth + 8),
                yPositionOnScreen - TabHeight, TabWidth, TabHeight),
                pages[i].Title));
        }
    }

    private static void DrawButton(SpriteBatch b, Rectangle r, string text, bool enabled)
    {
        IClickableMenu.drawTextureBox(b, r.X, r.Y, r.Width, r.Height, enabled ? Color.White : Color.Gray);
        Vector2 size = Game1.smallFont.MeasureString(text);
        Utility.drawTextWithShadow(b, text, Game1.smallFont,
            new Vector2(r.X + (r.Width - size.X) / 2f, r.Y + (r.Height - size.Y) / 2f),
            enabled ? Game1.textColor : Game1.textColor * 0.5f);
    }

    public override void performHoverAction(int x, int y)
    {
        base.performHoverAction(x, y);
        pages[currentTab].PerformHover(x, y);
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        base.receiveLeftClick(x, y, playSound); //close button

        for (int i = 0; i < tabButtons.Count; i++)
        {
            if (!tabButtons[i].containsPoint(x, y)) continue;

            if (i != currentTab)
            {
                currentTab = i;
                Game1.playSound("smallSelect");
            }
            return;
        }
        pages[currentTab].ReceiveLeftClick(x, y);
    }

    public override bool overrideSnappyMenuCursorMovementBan()
    {
        return true;
    }

    public override void draw(SpriteBatch b)
    {
        //Window then tabs
        IClickableMenu.drawTextureBox(b, xPositionOnScreen, yPositionOnScreen,
            WindowWidth, WindowHeight, Color.White);

        for (int i = 0; i < tabButtons.Count; i++)
        {
            bool selected = i == currentTab;
            Rectangle r = tabButtons[i].bounds;

            //tab will extend into the top border
            int height = selected ? r.Height + 12 : r.Height;
            IClickableMenu.drawTextureBox(b, r.X, r.Y, r.Width, height, selected ? Color.White : Color.Gray);

            Vector2 size = Game1.smallFont.MeasureString(tabButtons[i].name);
            Utility.drawTextWithShadow(b, tabButtons[i].name, Game1.smallFont,
                new Vector2(r.X + (r.Width - size.X) / 2f, r.Y + (r.Height - size.Y) / 2f),
                Game1.textColor);
        }

        pages[currentTab].Draw(b);

        string hover = pages[currentTab].HoverText;
        if (!string.IsNullOrEmpty(hover))
            drawHoverText(b, hover, Game1.smallFont);

        base.draw(b); //close button
        drawMouse(b);
    }

    internal abstract class JuniperTab
    {
        internal string Title { get; }
        public string HoverText { get; protected set; } = "";
        protected Rectangle Area { get; }

        protected JuniperTab(string title, Rectangle area)
        {
            Title = title;
            Area = area;
        }

        public abstract void Draw(SpriteBatch b);
        public virtual void ReceiveLeftClick(int x, int y) { }
        public virtual void PerformHover(int x, int y) { HoverText = ""; }
    }

    internal class OfferingsTab : JuniperTab
    {
        public OfferingsTab(Rectangle area) : base("Offerings", area) { } //TODO i18n

        public override void Draw(SpriteBatch b)
        {
            Utility.drawTextWithShadow(b, "Put offerings here!", Game1.smallFont, //TODO add the offerings
                new Vector2(Area.X, Area.Y), Game1.textColor);
        }
    }

    internal class UpgradesTab : JuniperTab
    {
        private readonly Rectangle harpSlot, fuseSlot, infuseButton;
        private readonly List<(HarpUpgrade Upgrade, Rectangle Bounds)> upgradeIcons = new();
        private readonly InventoryMenu inventory;

        private static bool IsFusable(Item item) => item is MeleeWeapon || item is Slingshot;
        private MeleeWeapon harp;
        private Item fuse;

        public UpgradesTab(Rectangle area) : base("Weapon Upgrades", area) //TODO i18n
        {
            //Left: two slots and button
            harpSlot = new Rectangle(area.X + 16, area.Y + 40, 80, 80);
            fuseSlot = new Rectangle(area.X + 16, area.Y + 150, 80, 80);
            infuseButton = new Rectangle(area.X + 120, area.Y + 100, 140, 56);

            //Right: icons for upgrades
            int perRow = 6;
            for (int i = 0; i < HarpUpgrades.All.Count; i++)
            {
                upgradeIcons.Add((HarpUpgrades.All[i],
                    new Rectangle(area.X + 320 + (i % perRow) * 80, area.Y + 40 + (i / perRow) * 80, 64, 64)));
            }
            //bottom: inventory
            inventory = new InventoryMenu(area.X, area.Bottom - 3 * 64 - 8, true, null, IsFusable);
        }

        //Upgrade that fuse slot gives
        private HarpUpgrade Match => HarpUpgrades.FindFor(fuse);

        private bool CanInfuse => harp != null && Match != null
            && !HarpUpgrades.Has(Game1.player, Match.Id)
            && Game1.player.Items.Contains(harp) && Game1.player.Items.Contains(fuse);

        public override void ReceiveLeftClick(int x, int y)
        {
            //click a weapon to send it to the slot
            Item clicked = inventory.getItemAt(x, y);
            if (clicked != null && IsFusable(clicked))
            {
                if (clicked is MeleeWeapon w && w.ItemId == HarpSword.WeaponId)
                    harp = w;
                else
                    fuse = clicked;
                Game1.playSound("smallSelect");
                return;
            }
            //click a slot to clear it
            if (harpSlot.Contains(x, y)) { harp = null; return; }
            if (fuseSlot.Contains(x, y)) { fuse = null; return; }

            if (infuseButton.Contains(x, y))
                TryInfuse();
        }

        private void TryInfuse()
        {
            if (!CanInfuse) { Game1.playSound("cancel"); return; }

            HarpUpgrades.Apply(Game1.player, Match.Id);
            Game1.player.removeItemFromInventory(fuse); //destroy fused weapon
            fuse = null;
            Game1.playSound("powerup");
        }

        public override void PerformHover(int x, int y)
        {
            HoverText = "";
            foreach (var (upgrade, bounds) in upgradeIcons)
            {
                if (!bounds.Contains(x, y)) continue;

                bool owned = harp != null && HarpUpgrades.Has(Game1.player, upgrade.Id);
                string fuseName = ItemRegistry.GetDataOrErrorItem(upgrade.FuseItemId).DisplayName;

                HoverText = owned
                    ? $"{upgrade.Name} (applied)\n{upgrade.Description}"
                    : $"{upgrade.Name}\n{upgrade.Description}\nFuse with: {fuseName}"; //TODO i18n
            }
        }


        public override void Draw(SpriteBatch b)
        {
            DrawSlot(b, harpSlot, harp, "HarpSword");
            DrawSlot(b, fuseSlot, fuse, "Fuse Weapon");

            //upgrade icons will dim by default and light up when fuse weapon matches
            var match = Match;
            float pulse = 0.5f + 0.5f * (float)Math.Sin(Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 250.0);

            foreach (var (upgrade, bounds) in upgradeIcons)
            {
                bool owned = harp != null && HarpUpgrades.Has(Game1.player, upgrade.Id);
                bool lit = match == upgrade && !owned;

                if (match != null && HarpUpgrades.Has(Game1.player, match.Id))
                    Utility.drawTextWithShadow(b, "Already applied", Game1.smallFont,
                        new Vector2(infuseButton.X, infuseButton.Bottom + 8), Color.Red); //TODO i18n

                if (lit)
                {
                    Rectangle glow = bounds;
                    glow.Inflate(6, 6);
                    b.Draw(Game1.staminaRect, glow, Color.Gold * (0.35f + 0.35f * pulse));
                }

                Texture2D tex = upgrade.Icon ?? Game1.mouseCursors; //placeholder TODO
                Rectangle src = upgrade.Icon != null
                    ? new Rectangle(0, 0, upgrade.Icon.Width, upgrade.Icon.Height)
                    : new Rectangle(0, 0, 16, 16);

                b.Draw(tex, bounds, src, (lit || owned) ? Color.White : Color.DimGray);
            }

            inventory.draw(b);
            DrawButton(b, infuseButton, "Infuse", CanInfuse); //TODO i18n
        }
        private static void DrawSlot(SpriteBatch b, Rectangle slot, Item item, string label)
        {
            Utility.drawTextWithShadow(b, label, Game1.smallFont,
                new Vector2(slot.X, slot.Y - 28), Game1.textColor);
            IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
                slot.X, slot.Y, slot.Width, slot.Height, Color.White);
            item?.drawInMenu(b, new Vector2(slot.Y + 8), 1f);
        }
       
    }

    //Start the forest bundles section
    internal class BundleRequirement
    {
        public string ItemId;
        public int Count = 1;
        public int MinQuality = 0;
    }
    internal static class ForestUpgrades
    {
        private static readonly Dictionary<int, List<BundleRequirement>> Stages = new()
        {
            [1] = new()
            {
                new BundleRequirement { ItemId = "(O)388", Count = 50 }, //TODO make these real when I decide what to make them
                new BundleRequirement { ItemId = "(O)388", Count = 40 },
                new BundleRequirement { ItemId = "(O)388", Count = 30 },
                new BundleRequirement { ItemId = "(O)388", Count = 20 },
                new BundleRequirement { ItemId = "(O)388", Count = 10 }
            },
            [2] = new()
            {
                new BundleRequirement { ItemId = "(O)388", Count = 50 }, //TODO make these real when I decide what to make them
                new BundleRequirement { ItemId = "(O)388", Count = 40 },
                new BundleRequirement { ItemId = "(O)388", Count = 30 },
                new BundleRequirement { ItemId = "(O)388", Count = 20 },
                new BundleRequirement { ItemId = "(O)388", Count = 10 }
            },
            [3] = new()
            {
                new BundleRequirement { ItemId = "(O)388", Count = 50 }, //TODO make these real when I decide what to make them
                new BundleRequirement { ItemId = "(O)388", Count = 40 },
                new BundleRequirement { ItemId = "(O)388", Count = 30 },
                new BundleRequirement { ItemId = "(O)388", Count = 20 },
                new BundleRequirement { ItemId = "(O)388", Count = 10 }
            }
        };
        public static List<BundleRequirement> ForStage(int stage) =>
            Stages.TryGetValue(stage, out var list) ? list : null;

        private static string SlotKey(int stage, int slot) => $"{ModEntry.UniqueID}/Bundles/{stage}/{slot}";
        private static string PendingKey => $"{ModEntry.UniqueID}/AdvancePending";

        public static bool IsFilled(Building tree, int stage, int slot) => tree.modData.ContainsKey(SlotKey(stage, slot));

        public static void MarkFilled(Building tree, int stage, int slot) => tree.modData[SlotKey(stage, slot)] = "1";

        public static bool AllFilled(Building tree, int stage)
        {
            var reqs = ForStage(stage);
            return reqs != null && Enumerable.Range(0, reqs.Count).All(i => IsFilled(tree, stage, i));
        }
        public static bool IsPending(Building tree) => tree.modData.ContainsKey(PendingKey);
        public static void SetPending(Building tree) => tree.modData[PendingKey] = "1";
        public static void ClearPending(Building tree) => tree.modData.Remove(PendingKey);
    }

    internal class BundleTab : JuniperTab
    {
        private readonly Building tree;
        private readonly int stage;
        private readonly List<BundleRequirement> reqs;
        private readonly List<Item> icons = new();
        private readonly List<Rectangle> slots = new();
        private readonly Rectangle centerButton;
        private readonly InventoryMenu inventory;

     

        public BundleTab(Rectangle area) : base("Bundles", area) //TODO i18n
        {
            tree = JuniperBuilding.Find();
            stage = tree != null ? JuniperBuilding.GetStage(tree) : 1;
            reqs = tree != null ? ForestUpgrades.ForStage(stage) : null;

            Point center = new Point(area.Center.X, area.Y + 190);
            centerButton = new Rectangle(center.X - 60, center.Y - 40, 120, 80);

            if (reqs != null)
            {
                for (int i = 0; i < reqs.Count; i++)
                {
                    icons.Add(ItemRegistry.Create(reqs[i].ItemId));

                    double angle = -Math.PI / 2 + i * 2 * Math.PI / reqs.Count; //makes a circle around the center button
                    slots.Add(new Rectangle(
                        center.X + (int)(Math.Cos(angle) * 150) - 40,
                        center.Y + (int)(Math.Sin(angle) * 150) - 40,
                        80, 80));
                }
            }

            //dim items that don't count
            inventory = new InventoryMenu(area.X, area.Bottom - 3 * 64 - 8, true, null, item =>
            FindSlotFor(item) >= 0);
        }

        private int FindSlotFor(Item item)
        {
            if (reqs == null || item == null) return -1;

            for (int i = 0; i < reqs.Count; i++)
            {
                if (ForestUpgrades.IsFilled(tree, stage, i)) continue;
                var r = reqs[i];
                if (item.QualifiedItemId == r.ItemId && item.Quality >= r.MinQuality && item.Stack >= r.Count)
                    return i;
            }
            return -1;
        }
        private bool CanAdvance => 
            reqs != null && ForestUpgrades.AllFilled(tree, stage) && !ForestUpgrades.IsPending(tree);

        public override void ReceiveLeftClick(int x, int y)
        {
            if (reqs == null) return;

            Item clicked = inventory.getItemAt(x, y);
            if (clicked != null)
            {
                int slot = FindSlotFor(clicked);
                if (slot < 0) { Game1.playSound("cancel"); return; }
                Offer(clicked, slot);
                return;
            }
            if (centerButton.Contains(x, y))
                TryAdvance();
        }

        //lock bundles as they are filled and remove items from inventory
        private void Offer(Item item, int slot)
        {
            int count = reqs[slot].Count;

            if (item.Stack > count) item.Stack -= count;
            else
                Game1.player.removeItemFromInventory(item);
            ForestUpgrades.MarkFilled(tree, stage, slot);
            Game1.playSound("newArtifact"); //TODO decide on sound
        }

        private void TryAdvance()
        {
            if (!CanAdvance) { Game1.playSound("cancel"); return; }

            ForestUpgrades.SetPending(tree);
            JuniperBuilding.PlayAdvanceAnimation(tree);
            Game1.exitActiveMenu();
            Game1.drawObjectDialogue("The Juniper stirs. By morning it will have grown."); //TODO i18n
        }

        public override void PerformHover(int x, int y)
        {
            HoverText = "";
            for (int i = 0; i < slots.Count(); i++)
            {
                if (!slots[i].Contains(x, y)) continue;
                string name = icons[i].DisplayName;
                HoverText = reqs[i].Count > 1 ? $"{name} x{reqs[i].Count}" : name;
                return;
            }
        }

        public override void Draw(SpriteBatch b)
        {
           if (reqs == null)
            {
                Utility.drawTextWithShadow(b, "The Juniper is fully grown.", Game1.smallFont, //TODO i18n
                                                                                              new Vector2(Area.X, Area.Y), Game1.textColor);
                return;
            }

           //draw the tab at the top
            Utility.drawTextWithShadow(b, "Put bundles here!", Game1.smallFont, //TODO add the bundles
                new Vector2(Area.X, Area.Y), Game1.textColor);

            float pulse = 0.5f  + 0.5f *
                (float)Math.Sin(Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 250.0);

            for (int i = 0; i < slots.Count; i++)
            {
                Rectangle slot = slots[i];
                bool filled = ForestUpgrades.IsFilled(tree, stage, i);

                IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
                    slot.X, slot.Y, slot.Width, slot.Height, Color.White);

                //dim then solid
                icons[i].drawInMenu(b, new Vector2(slot.X + 8, slot.Y + 8), 1f,
                    filled ? 1f : 0.3f, 0.9f, StackDrawType.Hide, Color.White, false);

                if (!filled && reqs[i].Count > 1)
                    Utility.drawTinyDigits(reqs[i].Count, b, new Vector2(slot.Right - 36, slot.Bottom - 24), 3f, 1f, Color.White);

                if (filled)
                    b.Draw(Game1.mouseCursors, new Rectangle(slot.Right - 28, slot.Bottom - 28, 32, 32),
                        new Rectangle(128, 256, 64, 64), Color.White); //checkmark
            }

            //center button glows when ready to advance
            if (CanAdvance)
            {
                Rectangle glow = centerButton;
                glow.Inflate(8, 8);
                b.Draw(Game1.staminaRect, glow, Color.Gold * (0.3f + 0.4f * pulse));
            }

            string label = ForestUpgrades.IsPending(tree) ? "Growing..." : "Advance"; //TODO i18n
            DrawButton(b, centerButton, label, CanAdvance);

            inventory.draw(b);
        }
    }

}
