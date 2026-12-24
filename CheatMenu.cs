using Microsoft.Xna.Framework.Input;
using Triforge.Api;
using Buttons = Triforge.Api.Buttons;

namespace Cheats;

/// <summary>The cheats' menu, and the key and the controller button that open it while playing.</summary>
internal sealed class CheatMenu
{
    private readonly ModContext _ctx;
    private readonly Powers _powers;
    private readonly Travel _travel;

    public CheatMenu(ModContext ctx, Powers powers, Travel travel) => (_ctx, _powers, _travel) = (ctx, powers, travel);

    private bool May => _powers.Allowed && _powers.Get(Powers.Master);
    private bool Now => _powers.CanChange && _powers.Get(Powers.Master);
    private bool CanTravel => Now && Travel.IsOpen;

    // ---------------------------------------------------------------- the menu

    public ModMenu Main()
    {
        var m = new ModMenu("Cheats", "Everything is off until you turn it on");
        m.Text(Status);
        Switch(m, "Cheats", Powers.Master, "The main switch. Off: no cheat works, and your choices below are kept for when you turn it back on.", () => _powers.Allowed);

        m.Header("Health and supplies");
        Switch(m, "Never get hurt", Powers.NoDamage, "Enemies, spikes, traps, bombs and pits take no hearts.");
        Switch(m, "Endless magic", Powers.Magic, "The green bar stays full.");
        Switch(m, "Endless bombs", Powers.Bombs, "Bombs never run out.");
        Switch(m, "Endless arrows", Powers.Arrows, "Arrows never run out. You still need a bow.");
        Switch(m, "Full wallet", Powers.Rupees, "The rupee counter goes back to the top as you spend.");
        Switch(m, "Endless small keys", Powers.Keys, "In a dungeon, you always have one small key left.");
        Give(m, "Fill everything up", Gifts.FillUp, "Full hearts, magic, bombs and arrows, once.");

        m.Header("Moving");
        Switch(m, "Walk through walls", Powers.Walls, "Walls, water, holes and closed doors no longer stop you. Turn it off to use doors, stairs and to pick things up; "
            + "leaving a map where there is no way out can strand you: use Travel to come back.");
        m.Choice("Walking speed", new[] { "Normal", "x 1.5", "x 2", "x 3" }, () => _powers.Level(Powers.Speed), v => _powers.SetLevel(Powers.Speed, v), "How fast Link walks and swims.", () => May);
        Switch(m, "Dash at once", Powers.Dash, "The Pegasus Boots start running without waiting.");
        Switch(m, "Never a bunny", Powers.Human, "Link stays himself in the Dark World without the Moon Pearl.");
        Switch(m, "No knockback", Powers.NoKnockback, "Enemies no longer push Link back.");

        m.Header("Fighting");
        m.Choice("Hit power", new[] { "Normal", "x 2", "x 4", "One hit" }, () => _powers.Level(Powers.Power), v => _powers.SetLevel(Powers.Power, v),
            "How much your hits hurt. One hit beats any enemy your weapon can hurt. Bosses take up to 4 times the damage instead. Agahnim and Ganon fight as usual.", () => May);
        Switch(m, "Sword beams always", Powers.Beam, "Every sword shoots its beam, whatever your hearts.");
        Switch(m, "Spin attack at once", Powers.Spin, "Hold the sword button: the spin attack is ready right away.");
        Switch(m, "Enemies always drop something", Powers.Drops, "Every enemy that can leave a prize leaves one.");
        m.Toggle("Freeze everyone", () => _powers.Frozen, v => _powers.Frozen = v, "Enemies and people stand still and hurt nobody, but you cannot hit them or pick things up either. Ends when you load a game.", () => Now);
        Give(m, "Beat every enemy on screen", () =>
        {
            int n = Gifts.BeatEnemies();
            Game.Ui.Notifications.Show(null, 0, n == 0 ? "No enemy here" : n == 1 ? "1 enemy beaten" : $"{n} enemies beaten", key: "cheats.beat");
            Game.Ui.CloseMenus();
        }, "All of them but bosses, at once.");

        m.Header("Items and places");
        m.Submenu("Items and equipment", Items, "Choose each item, sword, shield, tunic, bottle and heart, or take them all.", () => Now);
        m.Submenu("Dungeons, pendants and crystals", Dungeons, "Maps, compasses, big keys, and the prizes of the story.", () => Now);
        m.Submenu("Travel", Places, "Go to a dungeon or a town of either world, or back to a spot you marked. Opens once Zelda is safe in the Sanctuary, and while nobody walks with Link.", () => CanTravel);

        m.Header("This menu");
        m.Choice("Key", s_keys.Select(k => (k, k == Keys.None ? "None" : k.ToString())).ToArray(), () => Key, v => Key = v, "Opens this menu while you play. It is always in Options > Mods > Cheats too. A key the game already uses does not open it.");
        m.Choice("Controller", s_pads, () => Pad, v => Pad = v, "Opens this menu while you play.");
        m.Button("Turn every cheat off", _powers.AllOff, "Every switch above back to off. What you gave yourself stays.", () => _powers.Count != 0 || _powers.Frozen);
        if (_powers.IsOnline && _powers.IsHost)
            m.Toggle("Everyone may cheat", () => _powers.EveryoneMay, v => _powers.EveryoneMay = v, "You host this game: let the players who joined use cheats too.");
        return m;
    }

    private string Status()
    {
        if (!_powers.Allowed) return "You joined someone else's game: only the host can cheat, unless they allow everyone.";
        int n = _powers.Count;
        string on = !_powers.Get(Powers.Master) ? "Cheats are switched off." : n == 0 ? "No cheat is on." : n == 1 ? "1 cheat is on." : $"{n} cheats are on.";
        if (Game.World.Here == null) return on + " Load a game to use the items and places.";
        return _powers.WasUsed ? on + " Cheats have been used in this game file. Achievements still count: turn them off in the options if you do not want them." : on;
    }

    private void Switch(ModMenu m, string label, string cheat, string help, Func<bool> enabled = null) =>
        m.Toggle(label, () => _powers.Get(cheat), v => _powers.Set(cheat, v), help, enabled ?? (() => May));

    // A button that gives something now, heard and counted as a cheat used.
    private void Give(ModMenu m, string label, Action give, string help) =>
        m.Button(label, () => { give(); Changed(); }, help, () => Now);

    private void Changed()
    {
        _powers.Used();
        Game.Sound.PlayEffect(SoundEffect.Secret);
    }

    // ---------------------------------------------------------------- items

    private ModMenu Items()
    {
        var m = new ModMenu("Items and equipment", "Kept with your game when you save");
        if (!StoryKeeper.IsEscapeOver) m.Text(Later);
        Give(m, "Give me everything", Gifts.Everything, "Every item and piece of equipment at its best, 20 hearts, quarter magic, bigger bags, a fairy in each empty bottle. The story goes on as before: its scenes, bosses and gifts still wait for you, and none of them takes away something better.");
        Give(m, "All the items", Gifts.AllItems, "Every item of the item menu but the bottles.");
        Give(m, "All the equipment", Gifts.AllGear, "Golden Sword, Mirror Shield, red tunic, Titan's Mitts, boots, flippers and Moon Pearl.");

        m.Header("Equipment");
        Gear(m, "Sword", Equipment.Sword, "None", "Fighter's Sword", "Master Sword", "Tempered Sword", "Golden Sword");
        Gear(m, "Shield", Equipment.Shield, "None", "Fighter's Shield", "Fire Shield", "Mirror Shield");
        Gear(m, "Tunic", Equipment.Armor, "Green", "Blue", "Red");
        Gear(m, "Gloves", Equipment.Gloves, "None", "Power Glove", "Titan's Mitts");
        Owned(m, "Pegasus Boots", Game.Items[Equipment.Boots]);
        Owned(m, "Zora's Flippers", Game.Items[Equipment.Flippers]);
        Owned(m, "Moon Pearl", Game.Items[Equipment.MoonPearl]);

        m.Header("Hearts, magic and counters");
        m.Slider("Hearts", 1, Game.Link.Limits.MaxHearts, () => Game.Link.MaxHealth / 8, v =>
        {
            Game.Link.MaxHealth = v * 8;
            Game.Link.Health = Game.Link.MaxHealth;
            _powers.Used();
        }, 1, "How many hearts Link has.", v => v == 1 ? "1 heart" : $"{v} hearts", () => Now);
        Pick(m, "Magic use", new[] { (0, "Normal"), (1, "Half"), (2, "Quarter") }, () => Game.Link.MagicUse, v => Game.Link.MagicUse = v, "How much magic items take.");
        Give(m, "100 rupees", () => Gifts.AddRupees(100), "More money.");
        Give(m, "Fill everything up", Gifts.FillUp, "Full hearts, magic, bombs and arrows.");

        m.Header("Items");
        Item(m, "Bow", ItemId.Bow, (0, "None"), (2, "Bow and arrows"), (4, "Silver arrows"));
        Item(m, "Boomerang", ItemId.Boomerang, (0, "None"), (1, "Blue"), (2, "Red"));
        Owned(m, "Hookshot", Game.Items[ItemId.Hookshot]);
        Item(m, "Mushroom or powder", ItemId.Mushroom, (0, "None"), (1, "Mushroom"), (2, "Magic Powder"));
        Owned(m, "Fire Rod", Game.Items[ItemId.FireRod]);
        Owned(m, "Ice Rod", Game.Items[ItemId.IceRod]);
        Owned(m, "Bombos Medallion", Game.Items[ItemId.Bombos]);
        Owned(m, "Ether Medallion", Game.Items[ItemId.Ether]);
        Owned(m, "Quake Medallion", Game.Items[ItemId.Quake]);
        Owned(m, "Lamp", Game.Items[ItemId.Lamp]);
        Owned(m, "Magic Hammer", Game.Items[ItemId.Hammer]);
        Item(m, "Shovel or flute", ItemId.Flute, (0, "None"), (1, "Shovel"), (2, "Flute"), (3, "Flute that calls the bird"));
        Owned(m, "Bug-Catching Net", Game.Items[ItemId.BugNet]);
        Owned(m, "Book of Mudora", Game.Items[ItemId.Book]);
        Owned(m, "Cane of Somaria", Game.Items[ItemId.CaneOfSomaria]);
        Owned(m, "Cane of Byrna", Game.Items[ItemId.CaneOfByrna]);
        Owned(m, "Magic Cape", Game.Items[ItemId.Cape]);
        Item(m, "Magic Mirror", ItemId.Mirror, (0, "None"), (2, "Magic Mirror"));

        m.Header("Bottles");
        foreach (var bottle in Game.Items.Bottles)
        {
            var b = bottle;
            m.Choice($"Bottle {b.Number}", s_contents, () => b.Content, v => { b.Content = v; _powers.Used(); }, "What the bottle holds.", () => Now && b.Content != BottleContent.Held);
        }
        return m;
    }

    private static readonly (BottleContent, string)[] s_contents =
    {
        (BottleContent.None, "No bottle"), (BottleContent.Empty, "Empty"), (BottleContent.RedPotion, "Red potion"), (BottleContent.GreenPotion, "Green potion"),
        (BottleContent.BluePotion, "Blue potion"), (BottleContent.Fairy, "Fairy"), (BottleContent.Bee, "Bee"), (BottleContent.GoodBee, "Good bee"),
    };

    private void Pick(ModMenu m, string label, (int, string)[] values, Func<int> get, Action<int> set, string help, Func<bool> enabled = null) =>
        m.Choice(label, values, get, v => { set(v); _powers.Used(); }, help, enabled ?? (() => Now));

    // Between two levels the menu names, the lower one (a bow with no arrows yet is a bow).
    private void Item(ModMenu m, string label, ItemId id, params (int, string)[] levels) =>
        Pick(m, label, levels, () => levels.Last(l => l.Item1 <= RoundUp(id, Game.Items[id].Level)).Item1, v => Game.Items[id].Level = v, null, () => Now && !Gifts.Waits(Game.Items[id]));

    private static int RoundUp(ItemId id, int level) => (id is ItemId.Bow or ItemId.Mirror) && (level & 1) != 0 ? level + 1 : level;

    private const string Later = "The better swords, the gloves, the flippers, the hookshot, the hammer, the flute and the mirror open once Zelda is safe in the Sanctuary: with them the escape could not go on.";

    private void Gear(ModMenu m, string label, Equipment gear, params string[] names) =>
        Pick(m, label, names.Select((n, i) => (i, n)).ToArray(), () => Game.Items[gear].Level, v => Gifts.Set(Game.Items[gear], v),
            gear == Equipment.Sword ? "While the smiths have your sword, wait for them to give it back." : null, () => Now && !Game.Items[gear].IsAtSmiths && !Gifts.Waits(Game.Items[gear]));

    private void Owned(ModMenu m, string label, Item item) =>
        m.Toggle(label, () => item.Has, v => { Gifts.Set(item, v ? item.MaxLevel : 0); _powers.Used(); }, null, () => Now && !Gifts.Waits(item));

    // ---------------------------------------------------------------- dungeons

    private ModMenu Dungeons()
    {
        var m = new ModMenu("Dungeons, pendants and crystals", "Kept with your game when you save");
        Give(m, "Every map, compass and big key", Gifts.DungeonItems, "For every dungeon of the game.");
        if (Game.World.CurrentDungeon is { } here)
        {
            m.Header(here.Name);
            m.Slider("Small keys", 0, 9, () => Math.Min(9, Game.Link.Keys), v => { Powers.SetKeys(here, v); _powers.Used(); }, 1, "The small keys of this dungeon you hold.", null, () => Now);
            Flag(m, "Big key", () => here.HasBigKey, v => here.HasBigKey = v);
            Flag(m, "Map", () => here.HasMap, v => here.HasMap = v);
            Flag(m, "Compass", () => here.HasCompass, v => here.HasCompass = v);
        }
        m.Header("Pendants");
        m.Text("Pendants and crystals move the story on: with three pendants the Master Sword can be drawn, with seven crystals Ganon's Tower opens. A boss you have yet to beat still gives you his the usual way. They open once Zelda is safe.");
        foreach (var p in Game.Items.Pendants) Prize(m, p);
        m.Header("Crystals");
        foreach (var c in Game.Items.Crystals) Prize(m, c);
        return m;
    }

    private void Flag(ModMenu m, string label, Func<bool> get, Action<bool> set) => m.Toggle(label, get, v => { set(v); _powers.Used(); }, null, () => Now);

    private void Prize(ModMenu m, DungeonPrize prize) => m.Toggle(prize.Name, () => prize.Has, v => { if (v) prize.Give(); else prize.Take(); _powers.Used(); }, null, () => Now && StoryKeeper.IsEscapeOver);

    // ---------------------------------------------------------------- places

    private ModMenu Places()
    {
        var m = new ModMenu("Travel", "Choose a place: the menu closes and Link is on his way");
        m.Header("Your spot");
        m.Button("Mark this spot", () => { _travel.Mark(); _powers.Used(); }, "Outdoors only. Kept with your game when you save.", () => CanTravel && Travel.CanMark);
        m.Button("Go to the marked spot", () => { _powers.Used(); _travel.GoToSpot(); }, _travel.Marked is { } s ? $"Marked in {s.Name}." : "Mark a spot first.", () => CanTravel && _travel.Marked != null);
        m.Header("Light World");
        Trips(m, Travel.Light);
        m.Header("Dark World");
        m.Text("Without the Moon Pearl, Link is a bunny there. The Magic Mirror takes him back.");
        Trips(m, Travel.Dark);
        return m;
    }

    private void Trips(ModMenu m, Travel.Place[] places)
    {
        foreach (var place in places.Where(Travel.Exists))
            m.Button(place.Name, () => { _powers.Used(); _travel.Go(place); }, place.Help, () => CanTravel);
    }

    // ---------------------------------------------------------------- the key and the button

    private static readonly Keys[] s_keys =
    {
        Keys.None, Keys.K, Keys.G, Keys.H, Keys.J, Keys.L, Keys.M, Keys.N, Keys.O, Keys.T, Keys.U, Keys.Y, Keys.Tab, Keys.Insert, Keys.Home, Keys.End, Keys.PageUp, Keys.PageDown,
    };

    private static readonly (string, string)[] s_pads = { ("", "None"), ("L3", "Left stick click"), ("R3", "Right stick click"), ("Back", "Back / Select") };

    private Keys Key
    {
        get => (Keys)_ctx.Settings.Get("Key", (int)Keys.K);
        set => _ctx.Settings.Set("Key", (int)value);
    }

    private string Pad
    {
        get => _ctx.Settings.Get("Controller", "L3");
        set => _ctx.Settings.Set("Controller", value);
    }

    private bool _held = true;   // held since before: not a press

    public void Start() => Game.Events.Frame.Ended.Subscribe(_ =>
    {
        bool held = IsOpenerHeld();
        bool pressed = held && !_held;
        _held = held;
        if (pressed && Game.World.IsPlaying) Game.Ui.Screens.Open(Main());
    });

    private bool IsOpenerHeld()
    {
        var c = Game.Controls;
        if (Key != Keys.None && ControlInput.OfKey(Key) is { } key && c.IsHeld(key) && !Taken(key, true)) return true;
        return Pad.Length != 0 && ControlInput.OfController(Pad) is { } pad && c.IsHeld(pad) && !Taken(pad, false);
    }

    // The player gave that key to the game itself, or to its pause menu.
    private static bool Taken(ControlInput input, bool keyboard)
    {
        var c = Game.Controls;
        return c.All.Any(b => input.Equals(keyboard ? c.Keyboard(b) : c.Controller(b)))
            || (keyboard ? c.MenuKeyboard : c.MenuController).Contains(input);
    }
}
