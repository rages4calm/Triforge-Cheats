using Microsoft.Xna.Framework.Input;
using Triforge.Api;
using Buttons = Triforge.Api.Buttons;

namespace Cheats;

/// <summary>
/// What opens the cheats' menu while playing: one input or two held together, on the keyboard and on a controller. The
/// player gives them (<see cref="OpenerScreen"/>, or the Keybind Manager mod when it is there), so that they never have to
/// share one with the game or another mod.
/// </summary>
internal sealed class Opener
{
    private const string KeyboardSetting = "OpenKeys", ControllerSetting = "OpenButtons", Unset = "?";
    private const string FromManager = "OpenFromKeybindManager";

    private readonly ModContext _ctx;
    private ControlInput[] _keyboard, _controller;

    public Opener(ModContext ctx)
    {
        _ctx = ctx;
        // 1.0.0 kept one key and one button, under other names: a choice made there stays
        string keys = ctx.Settings.Get(KeyboardSetting, Unset), pad = ctx.Settings.Get(ControllerSetting, Unset);
        _keyboard = Read(keys != Unset ? keys : ((Keys)ctx.Settings.Get("Key", (int)Keys.K)).ToString(), true);
        _controller = Read(pad != Unset ? pad : ctx.Settings.Get("Controller", "L2"), false);
        TellKeybindManager();
    }

    /// <summary>One input, two held together, or none.</summary>
    public ControlInput[] Get(bool keyboard) => keyboard ? _keyboard : _controller;

    public void Set(bool keyboard, params ControlInput[] inputs) => Set(keyboard, false, inputs);

    private void Set(bool keyboard, bool manager, ControlInput[] inputs)
    {
        if (keyboard) _keyboard = inputs; else _controller = inputs;
        _ctx.Settings.Set(keyboard ? KeyboardSetting : ControllerSetting, string.Join("|", inputs.Select(NameToKeep)));
        _ctx.Settings.Set(FromManager + (keyboard ? "Keys" : "Buttons"), manager);
    }

    /// <summary>K and the left trigger: neither the game nor its online chat (T and L3) uses them.</summary>
    public void Restore()
    {
        Set(true, ControlInput.OfKey(Keys.K));
        Set(false, ControlInput.OfController("L2"));
    }

    // ---------------------------------------------------------------- the Keybind Manager

    // Ficus117's Keybind Manager lists the keys that mods tell of here, in the words of its ForModders/ModKey.cs
    // (github.com/Ficus117/TriforgeKeybinder). Without that mod nobody reads the list. ModKey itself keeps one input only:
    // two held together are told as the manager shows the pause menu's, with " + ".
    private void TellKeybindManager()
    {
        const string shared = "Triforge.Keybinds.v1";
        var all = AppDomain.CurrentDomain.GetData(shared) as IList<IDictionary<string, object>>;
        if (all == null) AppDomain.CurrentDomain.SetData(shared, all = new List<IDictionary<string, object>>());
        string Told(bool keyboard) => string.Join(" + ", Get(keyboard).Select(NameToKeep));
        lock (all)
            all.Add(new Dictionary<string, object>
            {
                ["mod"] = _ctx.Mod.Id, ["id"] = "open", ["name"] = "Open the cheats", ["scope"] = "", ["mouse"] = false,
                ["getKey"] = (Func<string>)(() => Told(true)), ["setKey"] = (Action<string>)(v => Set(true, true, Read(v ?? "", true))),
                ["getPad"] = (Func<string>)(() => Told(false)), ["setPad"] = (Action<string>)(v => Set(false, true, Read(v ?? "", false))),
            });
    }

    /// <summary>Why what is given now does not open the menu (null: it does). The manager moves the game's own actions and
    /// shows what clashes itself: what the player gave there is taken as it is.</summary>
    public string Problem(bool keyboard) =>
        Get(keyboard).Length == 0 || _ctx.Settings.Get(FromManager + (keyboard ? "Keys" : "Buttons"), false) ? null : Refusal(Get(keyboard));

    // ---------------------------------------------------------------- while playing

    private bool _held = true;   // held since before: not a press

    /// <summary>Once a frame: it was just pressed.</summary>
    public bool WasPressed()
    {
        bool held = IsHeld(true) || IsHeld(false), pressed = held && !_held;
        _held = held;
        return pressed;
    }

    private bool IsHeld(bool keyboard)
    {
        var inputs = Get(keyboard);
        return inputs.Length != 0 && inputs.All(Game.Controls.IsHeld) && Problem(keyboard) == null;
    }

    // ---------------------------------------------------------------- what the game has already

    // The game's buttons that open a screen of its own at once: nothing can be held together with them.
    private static string ScreenOf(Buttons b) => b switch { Buttons.Start => "item menu", Buttons.Select => "options", Buttons.X => "map", _ => null };

    /// <summary>Why these cannot open the menu (null: they can).</summary>
    public static string Refusal(IReadOnlyList<ControlInput> inputs)
    {
        var c = Game.Controls;
        foreach (var i in inputs)
        {
            if (i.Key is { } key && EngineUse(key) is { } what) return $"{Show(i)} is Triforge's own key ({what}). Try another one.";
            if (ScreenOf(GameUse(i)) is { } screen) return $"{Show(i)} already opens the game's {screen}. Try another one.";
        }
        var menu = inputs[0].IsKeyboard ? c.MenuKeyboard : c.MenuController;
        if (menu.Count != 0 && menu.All(m => inputs.Any(m.Equals))) return $"{Show(inputs)} opens the pause menu. Try another one.";
        if (inputs.Count == 1 && GameUse(inputs[0]) is var used and not Buttons.None && (used & (Buttons.L | Buttons.R)) == 0)
            return $"{Show(inputs[0])} is a button you play with. Hold it together with another one, or try another one.";
        return null;
    }

    /// <summary>A word of care for inputs that can be used, but that the game sees too (null: none).</summary>
    public static string Care(IReadOnlyList<ControlInput> inputs) =>
        inputs.All(i => GameUse(i) == Buttons.None) ? null
        : inputs.All(i => GameUse(i) is Buttons.None or Buttons.L or Buttons.R) ? "The game only uses it if you turned on Items on L and R."
        : "The game sees it too, so Link may act as you press it.";

    private static Buttons GameUse(ControlInput i)
    {
        var c = Game.Controls;
        foreach (var b in c.All)
            if (i.Equals(i.IsKeyboard ? c.Keyboard(b) : c.Controller(b))) return b;
        // the left stick moves Link as the cross does
        return i.IsKeyboard ? Buttons.None : NameToKeep(i) switch { "LsUp" => Buttons.Up, "LsDown" => Buttons.Down, "LsLeft" => Buttons.Left, "LsRight" => Buttons.Right, _ => Buttons.None };
    }

    private static string EngineUse(Keys k) => k switch
    {
        Keys.Escape => "the pause menu",
        >= Keys.F1 and <= Keys.F10 => "saving and loading",
        Keys.F11 => "screenshots",
        Keys.F12 => "tests",
        Keys.P => "pause",
        Keys.OemTilde => "turbo",
        Keys.LeftControl or Keys.RightControl => "its shortcuts",
        _ => null,
    };

    // ---------------------------------------------------------------- names

    /// <summary>The inputs as the player reads them.</summary>
    public static string Show(IReadOnlyList<ControlInput> inputs) => inputs.Count == 0 ? "None" : string.Join(" + ", inputs.Select(Show));

    private static string Show(ControlInput i) => i.IsKeyboard ? i.Name : NameToKeep(i) switch
    {
        "L2" => "Left trigger", "R2" => "Right trigger", "Lb" => "Left shoulder", "Rb" => "Right shoulder",
        "L3" => "Left stick click", "R3" => "Right stick click", _ => i.Name,
    };

    // The names ControlInput.OfController reads, for every input a controller can have.
    private static readonly string[] s_names = new[]
        {
            "A", "B", "X", "Y", "Back", "Guide", "Start", "L3", "R3", "Lb", "Rb", "L2", "R2", "DpadUp", "DpadDown", "DpadLeft", "DpadRight",
            "LsUp", "LsDown", "LsLeft", "LsRight", "RsUp", "RsDown", "RsLeft", "RsRight",
        }
        .Concat(Enumerable.Range(0, 64).Select(n => $"Joy Button {n}"))
        .Concat(Enumerable.Range(0, 16).SelectMany(n => new[] { $"Joy Axis {n}+", $"Joy Axis {n}-" }))
        .Concat(Enumerable.Range(0, 4).SelectMany(n => new[] { "Up", "Down", "Left", "Right" }.Select(d => $"Joy Hat {n} {d}")))
        .ToArray();

    private static string NameToKeep(ControlInput i) => i.Key is { } k ? k.ToString() : s_names.FirstOrDefault(n => i.Equals(ControlInput.OfController(n))) ?? "";

    /// <summary>It can be kept in the settings (an input of an unknown kind cannot).</summary>
    public static bool CanKeep(ControlInput i) => NameToKeep(i).Length != 0;

    private static ControlInput[] Read(string names, bool keyboard) => names.Split('|', StringSplitOptions.RemoveEmptyEntries).Take(2)
        .Select(n => !keyboard ? ControlInput.OfController(n) : Enum.TryParse<Keys>(n, out var k) && k != Keys.None ? ControlInput.OfKey(k) : null)
        .Where(i => i != null).ToArray();
}
