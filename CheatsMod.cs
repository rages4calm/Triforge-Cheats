using Triforge.Api;

namespace Cheats;

/// <summary>Who may cheat in a game played together: decided by the server, shared with every player.</summary>
public sealed class OnlineRules
{
    public bool Everyone { get; set; }
}

/// <summary>
/// Cheats for the game: a menu of switches (Options > Mods > Cheats, or its own key), everything off until it is asked.
/// Written with the modding API only; no file of the game.
/// </summary>
public sealed class CheatsMod : Mod
{
    public override string Id => "Cheats";
    public override string Name => "Cheats";
    public override Version Version => new(1, 2, 0);
    public override string Author => "Crono";
    public override string Website => "https://github.com/rages4calm/Triforge-Cheats";
    public override string Description =>
        "A cheat menu you open while you play (K, or the left trigger). Never get hurt, endless magic, bombs, arrows, "
        + "rupees and keys, walk through walls, run faster, beat enemies in one hit, choose every item, bottle, heart, pendant "
        + "and crystal, and travel to any dungeon or town of both worlds. Everything is off until you turn it on. It is made "
        + "so the story still works when you take items early: people stay where they should be, and no gift of the story replaces a "
        + "better one. What you give yourself is kept when you save. Playing online, only the host can cheat unless they allow everyone. "
        + "In Hyrule Below, the tower of a hundred floors, the cheats take a rest: enjoy the climb!";

    // On the server: whether the players who joined may cheat. Only an operator (the host) changes it.
    public override void LoadServer(ModServer server)
    {
        var rules = new OnlineRules();
        server.Share("rules", () => rules);
        server.On<OnlineRules>("rules", (player, asked) =>
        {
            if (player == null || player.IsOperator)
                rules = new OnlineRules { Everyone = asked.Everyone };
        });
    }

    // Nothing to do: what the mod keeps in the game file ("used", "spot", "prizeAside") is set there the moment it changes.
    public override void OnSaving(ModFileData data) { }

    public override void Load(ModContext context)
    {
        Tower.Tell();
        var powers = new Powers(context);
        var travel = new Travel(context);
        var menu = new CheatMenu(context, powers, travel);
        context.AddMenu("Cheats", menu.Main);
        powers.Start();
        new StoryKeeper(context, powers).Start();
        travel.Start();
        menu.Start();
    }
}
