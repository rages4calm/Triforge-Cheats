using Triforge.Api;

namespace Cheats;

/// <summary>
/// The cheats that stay on: each a setting of the mod, applied while Link plays. What a cheat changes in the game's
/// rules is put back once when it is turned off, and never touched while it is off (another mod may use the same rule).
/// </summary>
internal sealed class Powers
{
    private readonly ModContext _ctx;
    private readonly Dictionary<string, bool> _on = new();
    private readonly Dictionary<string, int> _level = new();
    private readonly HashSet<string> _applied = new();
    private OnlineRules _rules = new();

    public Powers(ModContext ctx) => _ctx = ctx;

    // the switches' names in the mod's settings
    public const string Master = "Enabled", NoDamage = "NoDamage", NoKnockback = "NoKnockback", Magic = "EndlessMagic",
        Bombs = "EndlessBombs", Arrows = "EndlessArrows", Rupees = "FullWallet", Keys = "EndlessKeys", Walls = "WalkThroughWalls",
        Dash = "InstantDash", Human = "NeverABunny", Beam = "SwordBeam", Spin = "InstantSpin", Drops = "AlwaysDrop";
    public const string Speed = "Speed", Power = "Power";   // choices

    private static readonly string[] s_switches = { NoDamage, NoKnockback, Magic, Bombs, Arrows, Rupees, Keys, Walls, Dash, Human, Beam, Spin, Drops };

    public static readonly float[] Speeds = { 1f, 1.5f, 2f, 3f };
    public const int PowerNormal = 0, PowerDouble = 1, PowerQuadruple = 2, PowerOneHit = 3;

    public bool Get(string cheat) => _on.TryGetValue(cheat, out bool on) ? on : _on[cheat] = _ctx.Settings.Get(cheat, cheat == Master);

    public void Set(string cheat, bool on)
    {
        _on[cheat] = on;
        _ctx.Settings.Set(cheat, on);
        if (on && cheat != Master) Used();
        Apply();
    }

    public int Level(string choice) => _level.TryGetValue(choice, out int v) ? v : _level[choice] = Math.Clamp(_ctx.Settings.Get(choice, 0), 0, 3);

    public void SetLevel(string choice, int level)
    {
        _level[choice] = Math.Clamp(level, 0, 3);
        _ctx.Settings.Set(choice, _level[choice]);
        if (level != 0) Used();
        Apply();
    }

    /// <summary>How many cheats are on.</summary>
    public int Count => s_switches.Count(Get) + (Level(Speed) != 0 ? 1 : 0) + (Level(Power) != 0 ? 1 : 0);

    /// <summary>Everyone but Link stands still; not kept from one play to the next (the game ends it with the game file).</summary>
    public bool Frozen
    {
        get => Game.Actors.AreHeld;
        set { Game.Actors.AreHeld = _froze = value; if (value) Used(); }
    }

    private bool _froze;   // by this mod: what another one holds still (a scene of the tower) is not its to let go

    /// <summary>Every cheat off (what Link was given stays).</summary>
    public void AllOff()
    {
        Frozen = false;
        foreach (var s in s_switches.Where(Get)) { _on[s] = false; _ctx.Settings.Set(s, false); }
        foreach (var c in new[] { Speed, Power }.Where(c => Level(c) != 0)) { _level[c] = 0; _ctx.Settings.Set(c, 0); }
        Apply();
    }

    // ---------------------------------------------------------------- who may cheat

    public bool IsOnline => Game.Players.Count > 1 || Game.Players.IsRemote;
    public bool IsHost => !Game.Players.IsRemote || Game.Players.Me?.IsOperator == true;
    public bool EveryoneMay
    {
        get => _rules.Everyone;
        set { _rules = new OnlineRules { Everyone = value }; _ctx.Server.Send("rules", _rules); }
    }

    /// <summary>This player may cheat: nobody in the tower, elsewhere whoever is alone, hosts, or is allowed by the host.</summary>
    public bool Allowed => !Tower.IsClimbing && (IsHost || _rules.Everyone);

    /// <summary>Link is in a game file, and this player may change it.</summary>
    public bool CanChange => Allowed && Game.World.Here != null;

    private bool Active(string cheat) => Allowed && Get(Master) && Get(cheat);
    private int ActiveLevel(string choice) => Allowed && Get(Master) ? Level(choice) : 0;

    /// <summary>A cheat was used in the game file played: kept with it, shown in the menu.</summary>
    public void Used()
    {
        if (Game.World.Here != null && !WasUsed) _ctx.FileData.Set("used", true);
    }

    public bool WasUsed => _ctx.FileData.Get("used", false);

    // ---------------------------------------------------------------- applying them

    public void Start()
    {
        _ctx.Server.OnShared<OnlineRules>("rules", r => { _rules = r ?? new(); Apply(); });
        Game.Events.Frame.Ended.Subscribe(_ => Frame());
        Game.Events.Game.StateLoaded.Subscribe(_ => { if (!Active(Walls)) Game.Memory.cheatWalkThroughWalls = 0; });   // (a state brings the walls of its own moment)
        Game.Events.Player.Damaging.Subscribe(e =>
        {
            if (!Active(NoDamage)) return;
            e.Cancel = true;
            // As after a blow that hurts, he cannot be touched for a moment: an enemy that stays on him does not pin him.
            if (Game.Link.Blinking == 0) Game.Memory.countdown_for_blink = 58;
        });
        Game.Events.Player.FallHurting.Subscribe(e => { if (Active(NoDamage)) e.Amount = 0; });
        Game.Events.Player.PushedBack.Subscribe(e =>
        {
            if (Active(NoKnockback)) e.VelocityX = e.VelocityY = e.VelocityZ = 0;
        });
        Game.Events.Sprites.Damaging.Subscribe(StrongerHit);
        Apply();
    }

    // The game's rules that a cheat changes: set when it goes on, put back when it goes off.
    private void Apply()
    {
        var rules = Game.Items.Functions;
        Rule(Bombs, () => rules.EndlessBombs = true, () => rules.EndlessBombs = false);
        Rule(Arrows, () => rules.EndlessArrows = true, () => rules.EndlessArrows = false);
        Rule(Beam, () => { rules.SwordBeamAtAnyHealth = true; rules.SwordBeamFrom = 1; }, () => { rules.SwordBeamAtAnyHealth = false; rules.SwordBeamFrom = null; });
        Rule(Drops, () => rules.DropChances = new byte[7], () => rules.DropChances = null);   // 0: always
        Rule(Walls, () => Game.Memory.cheatWalkThroughWalls = 1, () => Game.Memory.cheatWalkThroughWalls = 0);

        int speed = ActiveLevel(Speed);
        string wanted = speed == 0 ? null : "speed" + speed;
        if (wanted == null ? _applied.RemoveWhere(a => a.StartsWith("speed")) != 0 : !_applied.Contains(wanted))
        {
            _applied.RemoveWhere(a => a.StartsWith("speed"));
            if (wanted != null) _applied.Add(wanted);
            var s = Game.Link.Speeds;
            float? times(float normal) => speed == 0 ? null : normal * Speeds[speed];
            s.Walking = times(1.5f);
            s.Slowed = times(s.Original[12] / 16f);
            s.Swimming = speed == 0 ? null : Math.Min(4f, 15 / 16f * Speeds[speed]);
        }
    }

    private void Rule(string cheat, Action on, Action off)
    {
        if (Active(cheat)) { if (_applied.Add(cheat)) on(); }
        else if (_applied.Remove(cheat)) off();
    }

    private bool _couldCheat = true;

    private void Frame()
    {
        if (_couldCheat != Allowed) { _couldCheat = Allowed; Apply(); }   // joined another's game, or left it; into the tower, or out of it
        if (_froze && (Tower.IsClimbing || !Game.Actors.AreHeld)) Frozen = false;   // (the climb ends it, as a file or a state loaded does)
        if (Game.World.Here == null || !Allowed || !Get(Master)) return;
        if (!WasUsed && Count != 0) Used();   // (turned on before this game file was picked: the switches are kept from one to the next)
        var link = Game.Link;
        if (Get(Walls)) Game.Memory.cheatWalkThroughWalls = 1;   // (a file loaded clears it, a state brings its own)
        if (Get(Magic) && link.Magic < link.Limits.MaxMagic) link.Magic = link.Limits.MaxMagic;
        if (Get(Bombs) && link.Bombs == 0) link.Bombs = 1;       // (with none, the item menu does not let him take them)
        if (Get(Rupees) && link.Rupees < link.Limits.MaxRupees) link.Rupees = link.Limits.MaxRupees;
        if (Get(Keys) && Game.World.IsPlaying && Game.World.CurrentDungeon is { } dungeon && link.Keys == 0) SetKeys(dungeon, 1);
        if (Get(Dash) && link.State == LinkState.StartDash && link.DashCharge > 1) link.DashCharge = 1;
        if (Get(Spin) && link.SwordFrames >= 9 && link.SpinCharge is > 0 and < 48) link.SpinCharge = 48;
        if (Get(Human) && link.IsBunny && Game.World.IsPlaying) link.ForceNotBunny();
        // The game marks a touch now and throws him back on his next step: unmarked, he walks on. (A shock, and running into a wall, stay the game's own.)
        if (Get(NoKnockback) && Game.Memory.link_auxiliary_state == 1 && Game.Memory.link_electrocute_on_touch == 0 && Game.Memory.link_want_make_noise_when_dashed == 0
            && link.State is LinkState.Ground or LinkState.StartDash)
        {
            Game.Memory.link_auxiliary_state = 0;
            link.StunFrames = 0;
        }
    }

    /// <summary>The small keys of the dungeon Link is in: those he holds (the game keeps them apart until he leaves), and the dungeon's own count.</summary>
    public static void SetKeys(Dungeon here, int keys)
    {
        here.Keys = keys;
        Game.Memory.link_num_keys = (byte)keys;
    }

    /// <summary>
    /// Enemies take 2 or 4 times the damage, or fall at once. The bosses' fights go by their health, step by step: they take
    /// up to 4 times the damage, never enough to jump over a step. Agahnim and Ganon, whose fights the story needs whole,
    /// are left alone. Only a blow that hurts already is made stronger.
    /// </summary>
    private void StrongerHit(DamageArgs e)
    {
        int power = ActiveLevel(Power);
        if (power == PowerNormal || e.Sprite is not { } sprite || e.Amount <= 0) return;
        int times = power == PowerDouble ? 2 : 4;
        if (sprite.SpriteType is BossType)
        {
            if ((BossId)(int)sprite.GameType is BossId.Agahnim or BossId.Ganon or BossId.GanonInvincible) return;
            e.Amount = Math.Max(e.Amount, Math.Min(64, e.Amount * times));
        }
        else if (sprite.SpriteType is EnemyType)
            e.Amount = power == PowerOneHit ? 250 : Math.Min(250, e.Amount * times);
    }
}
