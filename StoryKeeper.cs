using Triforge.Api;

namespace Cheats;

/// <summary>
/// Keeps the story whole when Link owns things before the story gives them. The game was written for one order: it looks at
/// his sword to know whether Zelda was taken again, writes the level of what it gives over a better one, and drops no prize
/// for a boss whose crystal he has. Nothing here runs in a game file where no cheat was used.
/// </summary>
internal sealed class StoryKeeper
{
    private readonly ModContext _ctx;
    private readonly Powers _powers;

    public StoryKeeper(ModContext ctx, Powers powers) => (_ctx, _powers) = (ctx, powers);

    /// <summary>Zelda is safe: the escape, whose scenes need Link where they put him, is over.</summary>
    public static bool IsEscapeOver => Game.World.Here != null && Game.Story.Progress >= StoryProgress.ZeldaRescued;

    /// <summary>Nobody walks with Link: a trip would leave them, or their scene, behind.</summary>
    public static bool IsAlone => Game.Link.Follower == Follower.None;

    public void Start()
    {
        Game.Events.Player.ItemGiving.Subscribe(_ => Remember());
        Game.Events.Game.FileStarted.Subscribe(_ => Forget());
        Game.Events.Game.StateLoaded.Subscribe(_ => Forget());
        Game.Events.Frame.Ended.Subscribe(_ => Frame());
    }

    private void Forget() => (_before, _darkDungeon) = (null, NoDungeon);

    private void Frame()
    {
        if (Tower.IsClimbing) { _before = null; return; }   // what the tower gives him is not the story's: no better sword from before is put back over it, no mark moves on
        if (Game.World.Here == null || !_powers.WasUsed)
        {
            KeepZelda(false);
            _before = null;
            return;
        }
        KeepBest();
        KeepZelda(SwordIsAhead);
        KeepMapMark();
        KeepWorld();   // before the prize: the game reads the world to know which it is
        KeepBossPrize();
    }

    // ---------------------------------------------------------------- the best level of everything

    // What Link had as the game gives him something: the uncle's, the pedestal's and the chests' gifts set their own level,
    // the Master Sword in place of the Golden Sword, a plain bow in place of the silver arrows.
    private Dictionary<Item, int> _before;
    private int _wait;

    private void Remember()
    {
        if (!_powers.WasUsed) return;
        _before = Gifts.Leveled.ToDictionary(i => i, i => i.IsAtSmiths ? 0 : i.OwnedLevel);
        _wait = 2;
    }

    private void KeepBest()
    {
        if (_before == null) return;
        foreach (var (item, level) in _before)
            if (!item.IsAtSmiths && item.OwnedLevel > 0 && item.OwnedLevel < level) Gifts.Set(item, level);
        if (--_wait <= 0) _before = null;
    }

    // ---------------------------------------------------------------- Zelda and the priest

    private const int PedestalFlags = 0x280 + 0x80, SwordDrawn = 0x40;   // the game file's marks of the Master Sword's grove

    /// <summary>A Master Sword or better that the pedestal did not give.</summary>
    private static bool SwordIsAhead
    {
        get
        {
            var sword = Game.Items[Equipment.Sword];
            return (sword.IsAtSmiths || sword.OwnedLevel >= 2) && (Game.File[PedestalFlags] & SwordDrawn) == 0 && Game.Story.Progress < StoryProgress.AgahnimBeaten;
        }
    }

    // The game takes such a sword for the pedestal's: Zelda gone from her cell or from the Sanctuary, the priest dying. Until
    // the pedestal has really given its sword they stay.
    private bool _keptZelda;

    private void KeepZelda(bool keep)
    {
        if (keep == _keptZelda) return;
        var world = Game.Rules.World;
        if (keep && (world.Corrected & GameFaults.MasterSwordEndsEscape) != 0) return;   // another mod sees to it
        _keptZelda = keep;
        if (keep) world.Corrected |= GameFaults.MasterSwordEndsEscape;
        else world.Corrected &= ~GameFaults.MasterSwordEndsEscape;
    }

    // ---------------------------------------------------------------- the world map's marks

    // The marks only go forward. Out of order they went back (the third pendant after Agahnim), or missed a step (Sahasrahla
    // says where the pendants are as he gives the boots, which Link has already).
    private static void KeepMapMark()
    {
        var story = Game.Story;
        if (story.Progress == StoryProgress.AgahnimBeaten && story.MapMarker is >= MapMarker.Pendants and < MapMarker.FirstCrystal)
            story.MapMarker = !Game.Items.Crystals[0].Has ? MapMarker.FirstCrystal : MapMarker.Crystals;
        else if (story.MapMarker is MapMarker.Kakariko or MapMarker.EldersHideout && Game.Items.Pendants[0].Has && Game.Items[Equipment.Boots].Has)
            story.MapMarker = MapMarker.Pendants;
    }

    // ---------------------------------------------------------------- the Dark World before Agahnim

    // Until Agahnim is beaten the game takes whoever dies for one of the Light World, and marks the file so, yet he starts
    // again at the door of the dungeon he died in. In one of the Dark World the boss then left no crystal to an owner of the
    // pendant with the same number in the file, and outside, the next area's edge led to the Light World.
    private const int NoDungeon = 0xff, DarkWorld = 0x40;
    private int _darkDungeon = NoDungeon;   // the dungeon Link is in, when he came from the Dark World

    private void KeepWorld()
    {
        if (Game.World.Module != GameModule.Dungeon) return;
        int dungeon = Game.Memory.cur_palace_index_x2;
        if (dungeon == _darkDungeon && dungeon != NoDungeon && Game.Story.Progress < StoryProgress.AgahnimBeaten)
            Game.Memory.savegame_is_darkworld = DarkWorld;
        else _darkDungeon = Game.Memory.savegame_is_darkworld == DarkWorld ? dungeon : NoDungeon;
    }

    // ---------------------------------------------------------------- a boss's prize Link has already

    // With its prize owned, a boss leaves nothing: no crystal, no maiden, and no way out that comes with her. In the room of a
    // boss still to beat the prize is put aside: he wins it as in the story, or has it back when he leaves.
    private const string Aside = "prizeAside";
    private const int BossBeaten = 0x800, BeatenNow = 0x8000;   // the room's mark in the game file, and while Link is still in it

    private void KeepBossPrize()
    {
        int aside = _ctx.FileData.Get(Aside, 0);
        var here = Game.World.CurrentDungeon;
        if (aside != 0)
        {
            var owed = PrizeOf(aside);
            if (owed.Has) _ctx.FileData.Remove(Aside);
            else if (Game.World.IsPlaying && !(here?.Prize is { } p && Number(p) == aside && IsBossRoom))
            {
                owed.Give();
                _ctx.FileData.Remove(Aside);
            }
            return;
        }
        if (!Game.World.IsPlaying || !IsBossRoom || here?.Prize is not { } prize || !prize.Has) return;
        if ((Game.World.Rooms[(RoomId)Game.World.Here.Id].Flags & BossBeaten) != 0 || (Game.Memory.dung_savegame_state_bits & BeatenNow) != 0) return;
        _ctx.FileData.Set(Aside, Number(prize));
        prize.Take();
    }

    private static bool IsBossRoom => Game.World.Here is { Kind: PlaceKind.Room } here && s_bossRooms.Contains(here.Id);

    private static readonly int[] s_bossRooms = { 200, 51, 7, 6, 90, 41, 144, 222, 164, 172 };

    private static int Number(DungeonPrize p) => p.Kind == PrizeKind.Pendant ? p.Number : 10 + p.Number;
    private static DungeonPrize PrizeOf(int n) => n < 10 ? DungeonPrize.Pendant(n) : DungeonPrize.Crystal(n - 10);
}
