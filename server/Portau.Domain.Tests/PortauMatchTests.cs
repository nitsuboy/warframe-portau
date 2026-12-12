using GameKit.Domain;
using Portau.Domain;

namespace Portau.Domain.Tests;

public class PortauMatchTests
{
    [Fact]
    public void HigherPickWinsTheRound()
    {
        var match = new PortauMatch();

        Assert.True(match.TryPick(Seat.A, 4, out _));
        Assert.True(match.TryPick(Seat.B, 2, out _));

        var result = match.Resolve();

        Assert.Equal(Seat.A, result.RoundWinner);
        Assert.Equal(1, result.ScoreA);
        Assert.Equal(0, result.ScoreB);
        Assert.False(result.MatchOver);
        Assert.Equal(2, match.RoundNumber);
        Assert.False(match.HasPicked(Seat.A));
        Assert.False(match.HasPicked(Seat.B));
    }

    [Fact]
    public void EqualPicksDrawTheRound()
    {
        var match = new PortauMatch();

        match.TryPick(Seat.A, 3, out _);
        match.TryPick(Seat.B, 3, out _);

        var result = match.Resolve();

        Assert.Null(result.RoundWinner);
        Assert.Equal(0, result.ScoreA);
        Assert.Equal(0, result.ScoreB);
        Assert.Equal(2, match.RoundNumber);
    }

    [Fact]
    public void FirstToThreeRoundsWinsTheMatch()
    {
        var match = new PortauMatch();

        for (var round = 0; round < PortauRules.RoundsToWin; round++)
        {
            Assert.True(match.TryPick(Seat.B, 5, out _));
            Assert.True(match.TryPick(Seat.A, 1, out _));
            match.Resolve();
        }

        Assert.True(match.IsOver);
        Assert.Equal(Seat.B, match.Winner);
        Assert.Equal(PortauRules.RoundsToWin, match.ScoreFor(Seat.B));
    }

    [Fact]
    public void MissingPickLosesToAPick()
    {
        var match = new PortauMatch();

        Assert.True(match.TryPick(Seat.A, 2, out _));

        var result = match.ResolveTimeout();

        Assert.Equal(Seat.A, result.RoundWinner);
        Assert.Equal(1, result.ScoreA);
        Assert.Null(result.PickB);
    }

    [Fact]
    public void DoubleTimeoutReplaysTheRound()
    {
        var match = new PortauMatch();

        var result = match.ResolveTimeout();

        Assert.Null(result.RoundWinner);
        Assert.Equal(0, result.ScoreA);
        Assert.Equal(0, result.ScoreB);
        Assert.False(match.IsOver);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void PicksOutsideTheRangeAreRejected(int pick)
    {
        var match = new PortauMatch();

        Assert.False(match.TryPick(Seat.A, pick, out var error));
        Assert.Equal("invalid_pick", error);
    }

    [Fact]
    public void SeatCannotPickTwiceInTheSameRound()
    {
        var match = new PortauMatch();

        Assert.True(match.TryPick(Seat.A, 1, out _));
        Assert.False(match.TryPick(Seat.A, 2, out var error));
        Assert.Equal("already_picked", error);
    }

    [Fact]
    public void PickingAfterTheMatchIsOverIsRejected()
    {
        var match = new PortauMatch();

        for (var round = 0; round < PortauRules.RoundsToWin; round++)
        {
            match.TryPick(Seat.A, 5, out _);
            match.TryPick(Seat.B, 1, out _);
            match.Resolve();
        }

        Assert.True(match.IsOver);
        Assert.False(match.TryPick(Seat.A, 3, out var error));
        Assert.Equal("match_over", error);
    }

    [Fact]
    public void BotPicksStayInsideTheRange()
    {
        var random = new Random(1234);
        for (var i = 0; i < 200; i++)
        {
            var pick = PortauBot.Choose(random);
            Assert.True(PortauRules.IsValidPick(pick));
        }
    }
}
