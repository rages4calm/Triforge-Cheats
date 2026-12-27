using Triforge.Api;

namespace Cheats;

/// <summary>
/// Going places: the doorstep of the dungeons and of the places that count, in both worlds, by the game's own ways out of
/// their rooms, and one spot the player marks. The trip starts once the menu is closed and Link walks around.
/// </summary>
internal sealed class Travel
{
    /// <summary>
    /// A place: its name, the room whose way out leads there, what the menu says of it. Where the door may be shut (the
    /// game opens it as Link comes out, or the story has not opened it yet), he is put that many tiles in front of it.
    /// </summary>
    public sealed record Place(string Name, RoomId Room, string Help, int InFront = 0);

    public static readonly Place[] Light =
    {
        new("Link's house", RoomId.LinksHouse, "South of Hyrule Castle."),
        new("Sanctuary", RoomId.Sanctuary, "North of Hyrule Castle.", 4),
        new("Hyrule Castle", RoomId.HyruleCastle1FMainEntrance, "The castle's front gate.", 5),
        new("Kakariko village", RoomId.KakarikoElderHouseWest, "The elder's house."),
        new("Eastern Palace", RoomId.EasternPalace1FEntrance, "The first dungeon: the Pendant of Courage."),
        new("Desert Palace", RoomId.DesertPalaceB1MainEntrance, "The second dungeon: the Pendant of Power."),
        new("Tower of Hera", RoomId.TowerOfHera2FEntrance, "The third dungeon, on Death Mountain: the Pendant of Wisdom."),
        new("Death Mountain", RoomId.OldMansCaveUpper, "The old man's cave."),
        new("Hyrule Castle Tower", (RoomId)0x0E0, "Agahnim's tower.", 2),
    };

    public static readonly Place[] Dark =
    {
        new("Pyramid of Power", RoomId.PyramidLower, "The middle of the Dark World."),
        new("Palace of Darkness", (RoomId)0x04A, "Crystal 1, in the east.", 4),
        new("Swamp Palace", RoomId.SwampPalace1FEntrance, "Crystal 2, in the south."),
        new("Skull Woods", RoomId.SkullWoodsB1BossEntrance, "Crystal 3, in the north-west.", 5),
        new("Thieves' Town", RoomId.ThievesTownB1Entrance, "Crystal 4, in the Village of Outcasts."),
        new("Ice Palace", RoomId.IcePalace1FEntrance, "Crystal 5, on the lake's island."),
        new("Misery Mire", RoomId.MiseryMire1FEntrance, "Crystal 6, in the south-west swamp.", 3),
        new("Turtle Rock", RoomId.TurtleRock1FEntrance, "Crystal 7, on top of Dark Death Mountain.", 4),
        new("Ganon's Tower", RoomId.GanonsTower2FEntrance, "On Dark Death Mountain, above it all."),
    };

    /// <summary>The spot the player marked, kept with the game file.</summary>
    public sealed class Spot
    {
        public int Area { get; set; }
        public int TileX { get; set; }
        public int TileY { get; set; }
        public string Name { get; set; }
    }

    private readonly ModContext _ctx;
    private Func<Exit> _going;
    private int _patience;
    private readonly Dictionary<(AreaId, int, int), Exit> _exits = new();   // one exit a spot, however often it is used

    public Travel(ModContext ctx) => _ctx = ctx;

    /// <summary>Before Zelda is safe, and while someone walks with Link, the game's own scenes need him where he is.</summary>
    public static bool IsOpen => StoryKeeper.IsEscapeOver && StoryKeeper.IsAlone;

    public static bool Exists(Place place) => Game.World.Exits.Find(place.Room) != null;

    public void Start() => Game.Events.Frame.Ended.Subscribe(_ =>
    {
        if (Tower.IsClimbing) _going = null;   // chosen just before the climb: it does not take him out of it
        if (_going == null) return;
        if (!Game.World.IsPlaying)
        {
            if (--_patience <= 0) _going = null;   // he never came free: forgotten rather than a surprise later
            return;
        }
        var exit = _going();
        _going = null;
        if (exit != null) Game.World.ModWorlds.Warp(null, exit);
    });

    public void Go(Place place) => Leave(() =>
    {
        var door = Game.World.Exits.Find(place.Room);
        if (door == null || place.InFront == 0) return door;
        int area = (int)door.Area, y = door.Values[4], x = door.Values[5];   // Link's y and x, as the game stores an exit
        return ExitAt(door.Area, (x + 8 - (area & 7) * 512) / 16, (y - ((area & 0x3f) >> 3) * 512) / 16 + place.InFront);
    });

    private Exit ExitAt(AreaId area, int tileX, int tileY) => _exits.TryGetValue((area, tileX, tileY), out var known) ? known
        : _exits[(area, tileX, tileY)] = Game.World.Exits.Add(area, tileX, tileY);

    private void Leave(Func<Exit> to)
    {
        _going = to;
        _patience = 120;
        Game.Ui.CloseMenus();
    }

    // ---------------------------------------------------------------- the player's own spot

    public Spot Marked => _ctx.FileData.Get<Spot>("spot");

    public static bool CanMark => Game.World.Area is { } area && (int)area < 0x80 && Game.World.ModWorld == null;

    public void Mark()
    {
        if (!CanMark) return;
        int area = (int)Game.World.Area.Value;
        _ctx.FileData.Set("spot", new Spot
        {
            Area = area,
            TileX = (Game.Link.X + 8 - (area & 7) * 512) / 16,
            TileY = (Game.Link.Y + 8 - ((area & 0x3f) >> 3) * 512) / 16,
            Name = Game.World.Here?.Name,
        });
        Game.Ui.Notifications.Show(null, 0, "Spot marked", Game.World.Here?.Name, key: "cheats.spot");
    }

    public void GoToSpot()
    {
        if (Marked is not { } s) return;
        Leave(() => ExitAt((AreaId)s.Area, s.TileX, s.TileY));
    }
}
