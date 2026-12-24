using Triforge.Api;

namespace Cheats;

/// <summary>What the menu gives at once: items, counters, dungeons' keys. Nothing Link has already is made worse.</summary>
internal static class Gifts
{
    private const int MostHearts = 20;

    // the bags' upgrades go by steps (the wishing pond's), each a size
    private const int MostUpgrades = 7;
    private static readonly int[] s_bombs = { 10, 15, 20, 25, 30, 35, 40, 50 }, s_arrows = { 30, 35, 40, 45, 50, 55, 60, 70 };

    /// <summary>
    /// What would let Link walk out of the escape, past the guards and the scenes that wait for him: given once Zelda is safe.
    /// (The sword too, above the fighter's.)
    /// </summary>
    public static bool Waits(Item item) => !StoryKeeper.IsEscapeOver && (item.IsEquipment
        ? item.Equipment is Equipment.Sword or Equipment.Gloves or Equipment.Flippers
        : item.YItem is ItemId.Hookshot or ItemId.Hammer or ItemId.Flute or ItemId.Mirror);

    /// <summary>Everything that has levels the story's own gifts could lower.</summary>
    public static IEnumerable<Item> Leveled => s_items.Where(i => i.Item != ItemId.Mushroom).Select(i => Game.Items[i.Item]).Concat(s_gear.Select(g => Game.Items[g.Item]));

    /// <summary>The Y items at their best level (the bombs and bottles apart), as (item, level).</summary>
    private static readonly (ItemId Item, int Level)[] s_items =
    {
        (ItemId.Bow, 4), (ItemId.Boomerang, 2), (ItemId.Hookshot, 1), (ItemId.Mushroom, 2), (ItemId.FireRod, 1), (ItemId.IceRod, 1),
        (ItemId.Bombos, 1), (ItemId.Ether, 1), (ItemId.Quake, 1), (ItemId.Lamp, 1), (ItemId.Hammer, 1), (ItemId.Flute, 3),
        (ItemId.BugNet, 1), (ItemId.Book, 1), (ItemId.CaneOfSomaria, 1), (ItemId.CaneOfByrna, 1), (ItemId.Cape, 1), (ItemId.Mirror, 2),
    };

    private static readonly (Equipment Item, int Level)[] s_gear =
    {
        (Equipment.Sword, 4), (Equipment.Shield, 3), (Equipment.Armor, 2), (Equipment.Gloves, 2), (Equipment.Boots, 1), (Equipment.Flippers, 1), (Equipment.MoonPearl, 1),
    };

    public static void Everything()
    {
        AllItems();
        AllGear();
        foreach (var b in Game.Items.Bottles)
            if (b.Content is BottleContent.None or BottleContent.Empty) b.Content = BottleContent.Fairy;
        Game.Link.MagicUse = 2;
        Game.Link.BombUpgrades = MostUpgrades;
        Game.Link.ArrowUpgrades = MostUpgrades;
        Game.Link.MaxHealth = Math.Max(Game.Link.MaxHealth, MostHearts * 8);
        FillUp();
    }

    public static void AllItems()
    {
        foreach (var (item, level) in s_items) Raise(Game.Items[item], level);
        if (Game.Link.Bombs < 10) Game.Link.Bombs = 10;
    }

    public static void AllGear()
    {
        foreach (var (item, level) in s_gear) Raise(Game.Items[item], level);
    }

    private static void Raise(Item item, int level)
    {
        if (item.IsAtSmiths || Waits(item)) return;   // the smiths give the sword back themselves
        if (item.OwnedLevel < level) Set(item, level);
    }

    /// <summary>An item at a level. The boots and the flippers also bring what Link can do with them (dash, swim), as in the game.</summary>
    public static void Set(Item item, int level)
    {
        item.Level = level;
        int ability = !item.IsEquipment ? 0 : item.Equipment switch { Equipment.Boots => 4, Equipment.Flippers => 2, _ => 0 };
        if (ability != 0)
            Game.File[Abilities] = level > 0 ? Game.File[Abilities] | ability : Game.File[Abilities] & ~ability;
    }

    private const int Abilities = 0x379;   // the game file's marks of what Link can do (the item menu's words: RUN, SWIM...)

    /// <summary>Hearts, magic, bombs and arrows full.</summary>
    public static void FillUp()
    {
        var link = Game.Link;
        link.Health = link.MaxHealth;
        link.Magic = link.Limits.MaxMagic;
        link.Bombs = Math.Max(link.Bombs, link.Limits.MaxBombs ?? s_bombs[Math.Min(link.BombUpgrades, MostUpgrades)]);
        link.Arrows = Math.Max(link.Arrows, link.Limits.MaxArrows ?? s_arrows[Math.Min(link.ArrowUpgrades, MostUpgrades)]);
    }

    public static void AddRupees(int amount) => Game.Link.Rupees = Math.Clamp(Game.Link.Rupees + amount, 0, Game.Link.Limits.MaxRupees);

    /// <summary>The map, compass and big key of every dungeon of the game.</summary>
    public static void DungeonItems()
    {
        foreach (var d in Game.World.Dungeons)
            d.HasMap = d.HasCompass = d.HasBigKey = true;
    }

    /// <summary>Every enemy on the screen beaten (never a boss).</summary>
    public static int BeatEnemies()
    {
        int beaten = 0;
        foreach (var enemy in Game.Actors.Enemies.Alive.ToList())
            if (enemy.SpriteType is EnemyType && Game.World.IsOnScreen(enemy.X, enemy.Y, 16, 16))
            {
                enemy.Kill();
                beaten++;
            }
        return beaten;
    }
}
