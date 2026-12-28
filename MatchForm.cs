using Beech;

namespace OasisDobutsuShogi;

internal sealed class MatchForm : Form
{
    private static readonly Color Ink = Color.FromArgb(30, 53, 70);
    private static readonly Color Coral = Color.FromArgb(170, 68, 42);
    private static readonly Color Mint = Color.FromArgb(167, 225, 205);
    private readonly BeechBoard board = new();
    private readonly Button[] hand = new Button[3];
    private readonly ComboBox opponents = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly CheckBox second = new() { Text = "後手で遊ぶ", AutoSize = true };
    private readonly Label status = new() { AutoEllipsis = true };
    private readonly Label reserve = new();
    private readonly ListBox history = new() { IntegralHeight = false, BorderStyle = BorderStyle.None };
    private readonly Button restart = new() { Text = "新しい対局" };
    private readonly CancellationTokenSource lifetime = new();
    private readonly IReadOnlyList<EngineSpec> players;
    private Game game = new();
    private EngineClient? client;
    private DateTimeOffset started;
    private bool busy;
    private bool humanFirst;
    private int selected = -2;
    private char drop = '.';

    public MatchForm(IReadOnlyList<EngineSpec> players)
    {
        this.players = players;
        Text = "Oasis Dobutsu Shogi  /  どうぶつしょうぎ";
        Font = new Font("Yu Gothic UI", 11);
        BackColor = Color.FromArgb(248, 246, 238);
        ForeColor = Ink;
        ClientSize = new Size(682, 646);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        void Add(Control control, int x, int y, int w, int h)
        {
            control.SetBounds(x, y, w, h);
            Controls.Add(control);
        }

        Add(new Label { Text = "どうぶつしょうぎ", Font = new Font(Font.FontFamily, 21, FontStyle.Bold) }, 24, 15, 350, 48);
        Add(status, 26, 69, 372, 32);
        Add(reserve, 50, 108, 350, 30);
        for (int i = 0; i < 12; i++)
        {
            if (i < 3) Add(new Label { Text = "ABC"[i].ToString(), TextAlign = ContentAlignment.MiddleCenter }, 50 + i * 120, 138, 116, 23);
            if (i % 3 == 0) Add(new Label { Text = (i / 3 + 1).ToString(), TextAlign = ContentAlignment.MiddleCenter }, 14, 162 + i / 3 * 94, 34, 90);
        }
        board.SquareClicked += async square => await SelectSquare(square);
        Add(board, 40, 152, 376, 396);
        Add(new Label { Text = "あなたの持ち駒" }, 50, 552, 348, 26);
        for (int i = 0; i < hand.Length; i++)
        {
            char kind = Position.Droppable[i];
            var button = hand[i] = new Button { FlatStyle = FlatStyle.Flat, Image = PieceArt.Create(kind),
                ImageAlign = ContentAlignment.MiddleLeft, TextAlign = ContentAlignment.MiddleRight,
                AccessibleName = Position.Animal(kind) };
            var fullImage = button.Image!;
            button.Image = new Bitmap(fullImage, 40, 40);
            fullImage.Dispose();
            button.Click += (_, _) => SelectSource(-1, kind);
            Add(button, 50 + i * 120, 580, 116, 44);
        }
        Add(new Label { Text = "ブナの森の対局室", Font = new Font(Font, FontStyle.Bold) }, 430, 18, 228, 28);
        string[] portraits = ["muzudho", "kifuwarabe", "hiyoko"];
        for (int i = 0; i < portraits.Length; i++)
        {
            var portrait = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom,
                Image = Image.FromFile(Path.Combine(AppContext.BaseDirectory, "assets", portraits[i] + ".png")),
                AccessibleName = portraits[i] };
            Add(portrait, 438 + i * 72, 48, 56, 54);
        }
        foreach (var player in players) opponents.Items.Add(player.Name);
        opponents.SelectedIndex = 0;
        Add(opponents, 430, 106, 228, 36);
        Add(second, 430, 151, 220, 32);
        restart.FlatStyle = FlatStyle.Flat;
        restart.BackColor = Ink;
        restart.ForeColor = Color.White;
        restart.Click += async (_, _) => await BeginMatch();
        Add(restart, 430, 195, 228, 44);
        Add(new Label { Text = "指し手" }, 430, 265, 220, 28);
        Add(history, 430, 298, 228, 240);
        Add(new Label { Text = "駒の点は進める方向。\n駒を選び、緑のマスへ。\n持ち駒も打てます。" }, 430, 552, 228, 86);
        Shown += async (_, _) => await BeginMatch();
    }

    private async Task BeginMatch()
    {
        if (busy) return;
        if (game.History.Count > 0 && game.Result == null &&
            MessageBox.Show("今の対局を中断しますか？", Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        await Run(async () =>
        {
            await Release();
            game = new();
            history.Items.Clear();
            selected = -2;
            humanFirst = !second.Checked;
            started = DateTimeOffset.UtcNow;
            client = await EngineClient.Start(players[opponents.SelectedIndex], lifetime.Token);
            await Respond();
        });
    }

    private void SelectSource(int from, char piece)
    {
        selected = from;
        drop = piece;
        RefreshBoard();
    }

    private async Task SelectSquare(int square)
    {
        if (busy || client == null || game.Result != null || game.Current.First != humanFirst) return;
        if (game.Current.Owns(game.Current.Board[square]))
        {
            SelectSource(square, '.');
            return;
        }
        var move = new Beech.Move(selected, square, drop);
        if (!game.Current.Moves().Contains(move)) return;
        await Run(async () =>
        {
            var side = Match.Side(game.Current);
            MakeMove(move.ToString());
            if (game.Result == null)
            {
                await client.Command($"play {side} {move}", lifetime.Token);
                await Respond();
            }
        });
    }

    private async Task Respond()
    {
        if (game.Current.First == humanFirst) return;
        string move = await client!.Command($"genmove {Match.Side(game.Current)}", lifetime.Token);
        MakeMove(move);
    }

    private void MakeMove(string token)
    {
        selected = -2;
        string sign = game.Current.First ? "▲" : "▼";
        game.Play(token);
        history.Items.Add($"{game.History.Count,3}   {sign}  {game.History[^1]}");
        history.TopIndex = history.Items.Count - 1;
        RefreshBoard();
        if (game.Result == null) return;
        var human = new Participant("あなた", "human", null, null, new Dictionary<string,string>());
        var bot = client!.Participant;
        Match.Save(Path.Combine(Program.RecordRoot, Guid.NewGuid().ToString("N")), started,
            humanFirst ? human : bot, humanFirst ? bot : human, game);
    }

    private void RefreshBoard()
    {
        var p = game.Current;
        bool active = !busy && client != null && game.Result == null;
        string sign = humanFirst ? "▲" : "▼";
        var targets = active ? p.Moves().Where(m => m.From == selected && m.Drop == drop).Select(m => m.To).ToHashSet() : [];
        board.Position = p;
        board.Selected = selected;
        board.Targets = targets;
        board.Invalidate();
        var reserveImage = new Bitmap(350, 30);
        using (var graphics = Graphics.FromImage(reserveImage))
        {
            using var brush = new SolidBrush(Ink);
            graphics.DrawString("相手の持ち駒", Font, brush, 0, 5);
            int x = 125;
            foreach (char piece in p.Hand.Where(c => char.IsUpper(c) != humanFirst))
            {
                using var art = PieceArt.Create(char.ToUpperInvariant(piece));
                graphics.DrawImage(art, x, 0, 30, 30);
                x += 30;
            }
        }
        var previousImage = reserve.Image;
        reserve.ImageAlign = ContentAlignment.MiddleLeft;
        reserve.Image = reserveImage;
        previousImage?.Dispose();
        for (int i = 0; i < hand.Length; i++)
        {
            char kind = Position.Droppable[i];
            int count = p.Hand.Count(c => c == Position.Piece(kind, humanFirst));
            hand[i].Text = $"×{count}  ";
            hand[i].Enabled = active && count > 0;
            hand[i].BackColor = selected == -1 && drop == kind ? Color.Gold : Color.White;
        }
        restart.Enabled = opponents.Enabled = second.Enabled = !busy;
        string reason = game.Reason switch
        {
            "try" => "トライ", "catch" => "キャッチ", "repetition" => "同一局面３回", _ => "手数上限"
        };
        status.Text = game.Result switch
        {
            "draw" => $"引き分け（{reason}）",
            "first-win" or "second-win" => $"{(p.First == humanFirst ? "相手" : "あなた")}の勝ち（{reason}）",
            _ => busy ? "準備・思考中…" : $"あなたの手番　{sign} {(humanFirst ? "先手" : "後手")}"
        };
    }

    private async Task Run(Func<Task> action)
    {
        busy = true;
        RefreshBoard();
        string? error = null;
        try { await action(); }
        catch (Exception ex) { error = ex.Message; }
        finally
        {
            if (error != null || game.Result != null || lifetime.IsCancellationRequested) await Release();
            busy = false;
            RefreshBoard();
            if (error != null) status.Text = error;
            if (lifetime.IsCancellationRequested) Close();
        }
    }

    private async Task Release()
    {
        var old = client;
        client = null;
        if (old != null) await old.DisposeAsync();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            reserve.Image?.Dispose();
            foreach (var button in hand) button.Image?.Dispose();
            foreach (var picture in Controls.OfType<PictureBox>()) picture.Image?.Dispose();
            lifetime.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel) return;
        if (busy || client != null)
        {
            e.Cancel = true;
            lifetime.Cancel();
            if (!busy) await Run(Release);
        }
    }
}
