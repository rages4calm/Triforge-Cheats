using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;
using Keys = Microsoft.Xna.Framework.Input.Keys;

namespace Cheats;

/// <summary>
/// The player gives the key and the controller button that open the cheats' menu: choose a line, press what you want, or hold
/// two together. It works as the game's own screen for its buttons.
/// </summary>
internal sealed class OpenerScreen : ModHdScreen
{
    private const int KeyboardRow = 0, ControllerRow = 1, RestoreRow = 2, Rows = 3;
    private const double ListenFor = 6;

    private readonly Opener _opener;
    private readonly Rectangle[] _rows = new Rectangle[Rows];
    private int _row = Game.Controls.ConnectedControllers().Count != 0 ? ControllerRow : KeyboardRow;
    private bool _listening, _deleteHeld;
    private double _since, _quietUntil;
    private ControlInput _first;   // the first of two held together
    private string _status;
    private Color _ink;

    public OpenerScreen(Opener opener) => _opener = opener;

    public override bool TakesKeyboard => _listening;

    private void Say(string text, Color ink) => (_status, _ink) = (text, ink);

    public override void Update(UiInput input)
    {
        if (_listening) { Listen(input); return; }
        if (Age < _quietUntil) return;   // what was just given is still down: not a press for this screen
        if (input.Back) { Close(); return; }
        if (input.Up) _row = (_row + Rows - 1) % Rows;
        if (input.Down) _row = (_row + 1) % Rows;
        bool delete = input.Keyboard.IsKeyDown(Keys.Delete), clear = input.PageUp || delete && !_deleteHeld;
        _deleteHeld = delete;
        int under = Array.FindIndex(_rows, r => r.Contains(input.Mouse));
        if (under >= 0 && (input.MouseMoved || input.Click)) _row = under;
        if (clear && _row != RestoreRow)
        {
            _opener.Set(_row == KeyboardRow);
            Say("Cleared. The menu is always in Options > Mods > Cheats too.", UiTheme.Dim);
        }
        else if (input.Confirm || input.Click && under >= 0) Pick();
    }

    private void Pick()
    {
        if (_row == RestoreRow)
        {
            _opener.Restore();
            Say("Back to K and the left trigger.", UiTheme.Ok);
            return;
        }
        (_listening, _since, _first) = (true, Age, null);
        Game.Controls.StartListening();
        Say(_row == KeyboardRow ? "Press the key you want, or hold two together. Escape cancels."
            : "Press the button you want, or hold two together. Wait a moment to cancel.", UiTheme.Section);
    }

    // One input let go, or a second pressed while the first is held.
    private void Listen(UiInput input)
    {
        var got = Game.Controls.Listen();
        if (got?.Key == Keys.Escape || input.Click || _first == null && Age - _since > ListenFor)
        {
            Stop("Nothing changed.", UiTheme.Dim);
            return;
        }
        if (got != null && got.IsKeyboard == (_row == KeyboardRow) && Opener.CanKeep(got) && !got.Equals(_first))
        {
            if (_first != null) { Take(_first, got); return; }
            _first = got;
        }
        else if (_first != null && !Game.Controls.IsHeld(_first)) Take(_first);
    }

    private void Take(params ControlInput[] inputs)
    {
        if (Opener.Refusal(inputs) is { } why) { Stop(why, UiTheme.Bad); return; }
        _opener.Set(_row == KeyboardRow, inputs);
        string set = $"{Opener.Show(inputs)} now opens the cheats.";
        if (Opener.Care(inputs) is { } care) Stop($"{set} {care}", UiTheme.Warn);
        else Stop(set, UiTheme.Ok);
    }

    private void Stop(string text, Color ink)
    {
        (_listening, _first, _quietUntil) = (false, null, Age + 0.3);
        Say(text, ink);
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S, M = 44 * S;
        p.Background();
        float x = M + p.Logo(M, 22 * S, 46 * S) + 22 * S;
        x += p.Text("Cheats  ›  ", x, 26 * S, UiTheme.Faint, UiTextSize.Title);
        p.Text("Open this menu with", x, 26 * S, UiTheme.Text, UiTextSize.Title);

        var panel = new Rectangle((int)M, (int)(96 * S), (int)(p.Width - 2 * M), (int)(p.Height - 160 * S));
        p.Panel(panel);
        float pad = 24 * S, left = panel.X + pad, width = panel.Width - 2 * pad, line = p.LineHeight(UiTextSize.Normal);
        float rowH = Math.Max(52 * S, line + 20 * S), y = panel.Y + pad;
        y += p.Paragraph("Choose a line, then press what you want. Pick something no other mod of yours uses.", left, y, width, UiTheme.HelpText) + 16 * S;

        for (int row = 0; row < Rows; row++, y += rowH + 8 * S)
        {
            var r = _rows[row] = new Rectangle((int)left, (int)y, (int)width, (int)rowH);
            bool sel = row == _row;
            p.Fill(r, sel ? UiTheme.RowSel : UiTheme.Row);
            if (sel) p.Fill(new Rectangle(r.X, r.Y, Math.Max(2, (int)(4 * S)), r.Height), UiTheme.Gold);
            float ty = y + (rowH - line) / 2;
            p.Text(row switch { KeyboardRow => "Keyboard", ControllerRow => "Controller", _ => "Put back K and the left trigger" }, r.X + 20 * S, ty, sel ? Color.White : UiTheme.Text);
            if (row == RestoreRow) continue;
            var given = _opener.Get(row == KeyboardRow);
            string value = !(sel && _listening) ? Opener.Show(given)
                : _first != null ? $"{Opener.Show(new[] { _first })} + ..." : $"Press now... {Math.Max(1, (int)Math.Ceiling(ListenFor - (Age - _since)))}";
            p.TextRight(value, r.Right - 20 * S, ty, sel && _listening ? UiTheme.Gold : given.Length == 0 ? UiTheme.Faint : UiTheme.Ok);
        }

        // what just happened, else what is wrong with the chosen line (the game took that button since)
        var now = _row == RestoreRow ? Array.Empty<ControlInput>() : _opener.Get(_row == KeyboardRow);
        string wrong = _status == null && now.Length != 0 ? Opener.Refusal(now) : null;
        if ((_status ?? wrong) is { } text) p.Paragraph(text, left, y + 10 * S, width, _status != null ? _ink : UiTheme.Bad);

        if (!_listening) p.Hints(M, p.Height - 42 * S, ("↑ ↓", "Choose"), ("Enter / A", "Change"), ("Del / Y", "Clear"), ("Esc / B", "Back"));
    }
}
