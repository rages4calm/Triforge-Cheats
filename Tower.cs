using Triforge.Api;

namespace Cheats;

/// <summary>
/// No cheats in Hyrule Below, the tower of a hundred floors: the climb is meant to be enjoyed as it is. The two mods find
/// each other by two notes that every mod can read, whichever loads first: the tower says when Link is climbing it, and this
/// mod says that it asks.
/// </summary>
internal static class Tower
{
    private const string Climbing = "HyruleBelow.Climbing", Asks = "Cheats.KnowsTower";

    /// <summary>What the player is told, in the lines of the game's text box.</summary>
    public const string Answer = "Cheats do not work in\nHyrule Below.\nEnjoy the climb!";

    /// <summary>Told while this mod loads: the tower does not open for a version of it that does not ask.</summary>
    public static void Tell() => AppDomain.CurrentDomain.SetData(Asks, true);

    /// <summary>Link is climbing the tower now. Without that mod, or when it cannot say: no.</summary>
    public static bool IsClimbing
    {
        get
        {
            try { return AppDomain.CurrentDomain.GetData(Climbing) is Func<bool> climbing && climbing(); }
            catch { return false; }
        }
    }

    /// <summary>The menu was asked for up there: the game's own "can't" sound, and its text box. The box stops what Link is
    /// doing: during a blow, a fall or a scene a card at the edge says it instead.</summary>
    public static void Refuse()
    {
        Game.Sound.PlayEffect(SoundEffect.Error);
        if (Game.Link.State == LinkState.Ground && Game.Memory.link_auxiliary_state == 0 && !Game.Actors.AreHeld) Game.Texts.Show(Answer);
        else if (Game.Ui.Notifications.Find("cheats.tower") == null) Game.Ui.Notifications.Show(null, 0, "No cheats in Hyrule Below", "Enjoy the climb!", key: "cheats.tower");
    }
}
