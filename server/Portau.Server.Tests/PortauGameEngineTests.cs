using System.Text.Json;
using GameKit.Domain;
using Portau.Domain;

namespace Portau.Server.Tests;

public class PortauGameActionsTests
{
    private static PortauAction Decode(JsonElement json)
    {
        Assert.True(PortauGameActions.TryDecode(json, out var decoded), json.GetRawText());
        return decoded;
    }

    [Fact]
    public void RoundTripsEveryActionShape()
    {
        Assert.Equal(new PortauAction("play", "suns-3", 3), Decode(PortauGameActions.Play("suns-3", 3)));
        Assert.Equal(new PortauAction("play", "joker-0", null), Decode(PortauGameActions.Play("joker-0", null)));
        Assert.Equal(new PortauAction("swap", "moons-7"), Decode(PortauGameActions.Swap("moons-7")));
        Assert.Equal(new PortauAction("trade", "cores-11"), Decode(PortauGameActions.Trade("cores-11")));
        Assert.Equal(new PortauAction("mulligan"), Decode(PortauGameActions.Mulligan()));
        Assert.Equal(new PortauAction("endTurn"), Decode(PortauGameActions.EndTurn()));
    }

    [Fact]
    public void EncodesBotMoves()
    {
        Assert.Equal(
            new PortauAction("play", "blooms-0", 0),
            Decode(PortauGameActions.Encode(new PortauMove(PortauMoveType.Play, "blooms-0", 0))));
        Assert.Equal(
            new PortauAction("endTurn"),
            Decode(PortauGameActions.Encode(new PortauMove(PortauMoveType.EndTurn))));
    }

    [Theory]
    [InlineData("""{"type":"play","slot":3}""")]
    [InlineData("""{"type":"play","cardId":"","slot":3}""")]
    [InlineData("""{"type":"trade","cardId":7}""")]
    [InlineData("""{"type":"play","cardId":"suns-3","slot":"three"}""")]
    [InlineData("""{"type":"unknown"}""")]
    [InlineData("""[]""")]
    public void RejectsMalformedActions(string raw)
    {
        using var document = JsonDocument.Parse(raw);

        Assert.False(PortauGameActions.TryDecode(document.RootElement, out _));
    }
}

public class PortauGameEngineTests
{
    private static PortauGameEngine NewEngine(int seed = 42) => new(new PortauMatch(seed: seed));

    private static void PlayOneTurn(PortauGameEngine engine)
    {
        var seat = engine.ActiveSeat ?? throw new InvalidOperationException("No active seat.");
        var match = engine.Match;
        var card = match.HandOf(seat).First(candidate => PortauRules.IsPlayable(candidate, match.Board));
        int? slot = card.IsJoker
            ? Array.IndexOf(match.Board.ToArray(), null)
            : null;

        Assert.True(
            engine.TryAct(seat, PortauGameActions.Play(card.Id, slot), out var error),
            error);
        Assert.True(engine.CanAdvance);
    }

    [Fact]
    public void RejectsActionsFromTheWaitingSeat()
    {
        var engine = NewEngine();
        var waiting = (engine.ActiveSeat ?? throw new InvalidOperationException()).Opponent();

        Assert.False(engine.TryAct(waiting, PortauGameActions.Mulligan(), out var error));
        Assert.Equal("invalid_pick", error);
        Assert.False(engine.CanAdvance);
    }

    [Fact]
    public void TradesStayOnTheSameTurnAndBlockMulligan()
    {
        var engine = NewEngine(seed: 7);

        PlayOneTurn(engine);
        engine.Advance();
        PlayOneTurn(engine);
        engine.Advance();

        var acting = engine.ActiveSeat ?? throw new InvalidOperationException("No active seat.");
        var match = engine.Match;
        var scoreBefore = match.ScoreOf(acting);
        var tradesBefore = match.TradesLeft(acting);
        var card = match.HandOf(acting).First(candidate => !match.IsFresh(acting, candidate.Id));

        Assert.True(
            engine.TryAct(acting, PortauGameActions.Trade(card.Id), out var error),
            error);

        Assert.False(engine.CanAdvance);
        Assert.Equal(acting, engine.ActiveSeat);
        Assert.Equal(scoreBefore - PortauRules.TradeCost, match.ScoreOf(acting));
        Assert.Equal(tradesBefore - 1, match.TradesLeft(acting));
        Assert.True(match.HasTradedThisTurn);
        Assert.DoesNotContain(match.HandOf(acting), candidate => candidate.Id == card.Id);

        Assert.False(engine.TryAct(acting, PortauGameActions.Mulligan(), out var mulliganError));
        Assert.Equal("invalid_pick", mulliganError);
    }

    [Fact]
    public void TenConsecutiveTimeoutsEndAsADraw()
    {
        var engine = NewEngine(seed: 3);

        for (var i = 0; i < PortauRules.ForfeitDrawLimit; i++)
        {
            var step = engine.AdvanceTimeout();

            Assert.Equal(i == PortauRules.ForfeitDrawLimit - 1, step.GameOver);
            Assert.Null(step.Winner);
        }

        Assert.True(engine.IsOver);
        Assert.Null(engine.Winner);
        Assert.Equal(GamePhase.Over, engine.Phase);
    }
}
