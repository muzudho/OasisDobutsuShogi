using Beech;
using GameOasis.Shared.LocalApplications;

namespace OasisDobutsuShogi;

internal static class Match
{
    public static string Side(Position p) => p.First ? "first" : "second";

    public static string Save(string directory, DateTimeOffset started, Participant first, Participant second, Game game)
    {
        if (game.Result is null) throw new InvalidOperationException("未終局です。");
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "record.json");
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        System.Text.Json.JsonSerializer.Serialize(file, new
        {
            schemaVersion = 1, game = "DobutsuShogi", rules = "catch-try-v1", startedAt = started,
            finishedAt = DateTimeOffset.UtcNow, first, second, moves = game.History,
            result = game.Result, reason = game.Reason
        }, LocalApplicationRequest.Json);
        return path;
    }

    public static async Task<LeagueGameResult> Play(LeagueGameRequest request, CancellationToken cancellation)
    {
        var started = DateTimeOffset.UtcNow;
        await using var first = await EngineClient.Start(EngineSpec.From(request.First), cancellation);
        await using var second = await EngineClient.Start(EngineSpec.From(request.Second), cancellation);
        var game = new Game();
        while (game.Result == null)
        {
            cancellation.ThrowIfCancellationRequested();
            var current = game.Current.First ? first : second;
            var opponent = game.Current.First ? second : first;
            string side = Side(game.Current);
            string move = await current.Command($"genmove {side}", cancellation);
            game.Play(move);
            await opponent.Command($"play {side} {move}", cancellation);
            LocalLeague.ReportProgress(request, new(null, null, game.History.Count));
        }
        string record = Save(request.RecordDirectory, started, first.Participant, second.Participant, game);
        var outcome = game.Result switch
        {
            "first-win" => LeagueOutcome.FirstWin,
            "second-win" => LeagueOutcome.SecondWin,
            _ => LeagueOutcome.Draw
        };
        return new(outcome, record, null);
    }
}
