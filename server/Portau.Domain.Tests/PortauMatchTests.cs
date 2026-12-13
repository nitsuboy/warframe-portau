using GameKit.Domain;
using Portau.Domain;

namespace Portau.Domain.Tests;

public class PortauMatchTests
{
    private static PortauCard Card(CardSuit suit, int rank) =>
        new($"{suit.ToString().ToLowerInvariant()}-{rank}", suit, rank);

    private static PortauCard Joker(int index = 0) => new($"joker-{index}", null, null);

    private static PortauCard?[] Board(params (int Slot, PortauCard Card)[] cards)
    {
        var board = new PortauCard?[PortauRules.SlotCount];
        foreach (var (slot, card) in cards)
        {
            board[slot] = card;
        }

        return board;
    }

    private static PortauMatch State(
        PortauCard?[] board,
        IReadOnlyList<PortauCard> handA,
        IReadOnlyList<PortauCard> handB,
        IReadOnlyList<PortauCard>? deck = null,
        Seat active = Seat.A,
        int scoreA = 0,
        int scoreB = 0,
        int tradesA = 0,
        int tradesB = 0,
        int forfeits = 0,
        bool tradedThisTurn = false,
        IReadOnlyList<string>? freshA = null,
        IReadOnlyList<string>? freshB = null,
        IReadOnlyList<PortauCard>? discard = null) =>
        new(
            board,
            handA,
            handB,
            deck ?? [],
            discard,
            active,
            scoreA,
            scoreB,
            tradesA,
            tradesB,
            forfeits,
            tradedThisTurn,
            freshA,
            freshB,
            1234);

    private static bool Apply(PortauMatch match, Seat seat, PortauMove move) => move.Type switch
    {
        PortauMoveType.Play => match.TryPlay(seat, move.CardId, move.Slot, out _),
        PortauMoveType.Swap => match.TrySwap(seat, move.CardId, out _),
        PortauMoveType.Trade => match.TryTrade(seat, move.CardId, out _),
        PortauMoveType.Mulligan => match.TryMulligan(seat, out _),
        PortauMoveType.EndTurn => match.TryEndTurn(seat, out _),
        _ => false,
    };

    [Fact]
    public void DeckHasFiftySixUniqueCards()
    {
        var deck = PortauDeck.Full();

        Assert.Equal(56, deck.Count);
        Assert.Equal(52, deck.Count(card => !card.IsJoker));
        Assert.Equal(4, deck.Count(card => card.IsJoker));
        Assert.Equal(56, deck.Select(card => card.Id).Distinct().Count());
        Assert.All(
            deck.Where(card => !card.IsJoker),
            card => Assert.InRange(card.Rank!.Value, 0, PortauRules.SlotCount - 1));
    }

    [Fact]
    public void NewMatchDealsFourEachAndPlacesOneNonJokerOpeningCard()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var match = new PortauMatch(seed);

            Assert.Equal(PortauRules.HandSize, match.HandOf(Seat.A).Count);
            Assert.Equal(PortauRules.HandSize, match.HandOf(Seat.B).Count);
            Assert.True(match.ActiveSeat is Seat.A or Seat.B);

            var occupied = match.Board.Where(card => card is not null).ToArray();
            Assert.Single(occupied);
            Assert.False(occupied[0]!.IsJoker);
            Assert.Equal(47, match.DeckCount);

            var all = match.HandOf(Seat.A)
                .Concat(match.HandOf(Seat.B))
                .Append(occupied[0]!)
                .Concat(match.DeckCards)
                .ToArray();

            Assert.Equal(56, all.Length);
            Assert.Equal(56, all.Select(card => card.Id).Distinct().Count());
        }
    }

    [Fact]
    public void ScoringUsesNearestNeighbours()
    {
        var board = Board(
            (1, Card(CardSuit.Moons, 1)),
            (3, Card(CardSuit.Moons, 3)),
            (8, Card(CardSuit.Moons, 8)),
            (12, Card(CardSuit.Moons, 12)));

        // Outside the occupied range on one side.
        Assert.Equal(2, PortauScoring.Points(board, 0));
        // Between 4 and 9: two slots from the 4, three from the 9.
        Assert.Equal(4, PortauScoring.Points(board, 5));
        // Between 9 and King, exactly in the middle.
        Assert.Equal(7, PortauScoring.Points(board, 10));
    }

    [Fact]
    public void ScoringMatchesTheOfficialExamples()
    {
        var board = Board(
            (0, Card(CardSuit.Suns, 0)),
            (4, Card(CardSuit.Suns, 4)));

        // Slot 3 (rank 3) is two from the A and two from the 5.
        Assert.Equal(7, PortauScoring.Points(board, 2));
        // Slot 2 is one from the A and three from the 5.
        Assert.Equal(4, PortauScoring.Points(board, 1));
    }

    [Fact]
    public void ScoringCountsJokersAsOccupied()
    {
        var board = Board(
            (0, Card(CardSuit.Suns, 0)),
            (4, Joker()));

        Assert.Equal(7, PortauScoring.Points(board, 2));
        Assert.Equal(4, PortauScoring.Points(board, 1));
        Assert.Equal(2, PortauScoring.Points(board, 5));
    }

    [Fact]
    public void PlayScoresDrawsBackToFourAndEndsTheTurn()
    {
        var opening = Card(CardSuit.Blooms, 4);
        var ace = Card(CardSuit.Suns, 0);
        var replacement = Card(CardSuit.Cores, 11);

        var match = State(
            Board((4, opening)),
            [ace, Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3)],
            [Card(CardSuit.Moons, 0), Card(CardSuit.Moons, 1), Card(CardSuit.Moons, 2)],
            deck: [replacement, Card(CardSuit.Cores, 12)]);

        Assert.True(match.TryPlay(Seat.A, ace.Id, null, out var error), error);
        Assert.Null(error);
        Assert.Equal(2, match.ScoreOf(Seat.A));
        Assert.Equal(ace, match.Board[0]);
        Assert.Equal(4, match.HandOf(Seat.A).Count);
        Assert.Contains(match.HandOf(Seat.A), card => card.Id == replacement.Id);
        Assert.True(match.CanAdvance);

        var result = match.CompleteTurn();

        Assert.Equal(PortauTurnAction.Play, result.Action);
        Assert.Equal(2, result.Points);
        Assert.Equal(1, result.TurnNumber);
        Assert.Equal(Seat.B, match.ActiveSeat);
        Assert.False(match.CanAdvance);
    }

    [Fact]
    public void PlayCanScoreSevenInTheMiddleOfAGap()
    {
        var three = Card(CardSuit.Suns, 2);
        var match = State(
            Board(
                (0, Card(CardSuit.Moons, 0)),
                (4, Card(CardSuit.Moons, 4))),
            [three, Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 3), Card(CardSuit.Suns, 5)],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1)]);

        Assert.True(match.TryPlay(Seat.A, three.Id, null, out var error), error);
        Assert.Equal(7, match.ScoreOf(Seat.A));
        Assert.Equal(three, match.Board[2]);
    }

    [Fact]
    public void JokerPlaysOnAnyEmptySlotAndScoresLikeANormalCard()
    {
        var joker = Joker();
        var match = State(
            Board(
                (0, Card(CardSuit.Moons, 0)),
                (6, Card(CardSuit.Moons, 6))),
            [joker, Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3)],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1)]);

        Assert.True(match.TryPlay(Seat.A, joker.Id, 3, out var error), error);
        Assert.Equal(7, match.ScoreOf(Seat.A));
        Assert.True(match.Board[3]!.IsJoker);
        Assert.Equal(4, match.HandOf(Seat.A).Count);
    }

    [Fact]
    public void JokerNeedsAnEmptyValidSlot()
    {
        var joker = Joker();
        var match = State(
            Board((0, Card(CardSuit.Moons, 0))),
            [joker, Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3)],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1)]);

        Assert.False(match.TryPlay(Seat.A, joker.Id, null, out var error));
        Assert.Equal("slot_required", error);

        Assert.False(match.TryPlay(Seat.A, joker.Id, PortauRules.SlotCount, out error));
        Assert.Equal("invalid_slot", error);

        Assert.False(match.TryPlay(Seat.A, joker.Id, 0, out error));
        Assert.Equal("slot_occupied", error);
    }

    [Fact]
    public void NormalCardCannotBePlayedOntoAnotherSlot()
    {
        var ace = Card(CardSuit.Suns, 0);
        var match = State(
            Board((8, Card(CardSuit.Moons, 8))),
            [ace, Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3)],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1)]);

        Assert.False(match.TryPlay(Seat.A, ace.Id, 1, out var error));
        Assert.Equal("wrong_slot", error);
    }

    [Fact]
    public void CannotActOutOfTurnOrAfterTheMatch()
    {
        var ace = Card(CardSuit.Suns, 0);
        var match = State(
            Board((8, Card(CardSuit.Moons, 8))),
            [ace, Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3)],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1)]);

        Assert.False(match.TryPlay(Seat.B, ace.Id, null, out var error));
        Assert.Equal("not_your_turn", error);

        Assert.False(match.TryPlay(Seat.A, "not-a-card", null, out error));
        Assert.Equal("card_not_in_hand", error);
    }

    [Fact]
    public void SwapTakesTheJokerWithoutScoringOrDrawing()
    {
        var real = Card(CardSuit.Suns, 4);
        var joker = Joker();
        var match = State(
            Board((4, joker)),
            [real, Card(CardSuit.Suns, 0), Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2)],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1), Card(CardSuit.Cores, 2)],
            scoreA: 5);

        Assert.True(match.TrySwap(Seat.A, real.Id, out var error), error);
        Assert.Null(error);
        Assert.Equal(5, match.ScoreOf(Seat.A));
        Assert.Equal(real, match.Board[4]);
        Assert.Contains(match.HandOf(Seat.A), card => card.Id == joker.Id);
        Assert.Equal(4, match.HandOf(Seat.A).Count);
        Assert.Equal(2, match.DeckCount);
        Assert.True(match.CanAdvance);

        var result = match.CompleteTurn();
        Assert.Equal(PortauTurnAction.Swap, result.Action);
        Assert.Equal(0, result.Points);
        Assert.Equal(Seat.B, match.ActiveSeat);
    }

    [Fact]
    public void SwapNeedsARealCardForAnOccupiedJokerSlot()
    {
        var match = State(
            Board((4, Card(CardSuit.Moons, 4)), (5, Joker())),
            [Card(CardSuit.Suns, 4), Card(CardSuit.Suns, 5), Card(CardSuit.Suns, 0), Card(CardSuit.Suns, 1)],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1)]);

        Assert.False(match.TrySwap(Seat.A, Card(CardSuit.Suns, 4).Id, out var error));
        Assert.Equal("no_joker_to_swap", error);

        Assert.True(match.TrySwap(Seat.A, Card(CardSuit.Suns, 5).Id, out error));
        Assert.Null(error);
    }

    [Fact]
    public void SwapBlocksMulligan()
    {
        var real = Card(CardSuit.Suns, 4);
        var match = State(
            Board(
                (0, Card(CardSuit.Moons, 0)),
                (1, Card(CardSuit.Moons, 1)),
                (2, Card(CardSuit.Moons, 2)),
                (3, Card(CardSuit.Moons, 3)),
                (4, Joker())),
            [real, Card(CardSuit.Suns, 0), Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2)],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1)]);

        Assert.False(match.HasPlayable(Seat.A));
        Assert.True(match.HasSwap(Seat.A));
        Assert.False(match.CanMulligan(Seat.A));
        Assert.True(match.CanEndTurn(Seat.A));

        Assert.False(match.TryMulligan(Seat.A, out var error));
        Assert.Equal("swap_available", error);
    }

    [Fact]
    public void TradeCostsOnePointMarksTheNewCardFreshAndKeepsTheTurnOpen()
    {
        var traded = Card(CardSuit.Suns, 0);
        var replacement = Card(CardSuit.Cores, 11);
        var match = State(
            Board((8, Card(CardSuit.Moons, 8))),
            [traded, Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3)],
            [Card(CardSuit.Cores, 0)],
            deck: [replacement, Card(CardSuit.Cores, 12)],
            scoreA: 5);

        Assert.True(match.TryTrade(Seat.A, traded.Id, out var error), error);
        Assert.Null(error);
        Assert.Equal(4, match.ScoreOf(Seat.A));
        Assert.Equal(3, match.TradesLeft(Seat.A));
        Assert.True(match.HasTradedThisTurn);
        Assert.False(match.CanAdvance);
        Assert.Equal(4, match.HandOf(Seat.A).Count);
        Assert.DoesNotContain(match.HandOf(Seat.A), card => card.Id == traded.Id);
        Assert.True(match.IsFresh(Seat.A, replacement.Id));

        Assert.False(match.TryTrade(Seat.A, replacement.Id, out error));
        Assert.Equal("fresh_card", error);

        var older = Card(CardSuit.Suns, 1);
        Assert.True(match.TryTrade(Seat.A, older.Id, out error), error);
        Assert.Equal(3, match.ScoreOf(Seat.A));
        Assert.Equal(2, match.TradesLeft(Seat.A));
    }

    [Fact]
    public void TradeRequiresAPointAndARemainingTrade()
    {
        var card = Card(CardSuit.Suns, 0);
        var match = State(
            Board((8, Card(CardSuit.Moons, 8))),
            [card, Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3)],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1)],
            scoreA: 0);

        Assert.False(match.CanTrade(Seat.A));
        Assert.False(match.TryTrade(Seat.A, card.Id, out var error));
        Assert.Equal("not_enough_points", error);

        var capped = State(
            Board((8, Card(CardSuit.Moons, 8))),
            [card, Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3)],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1)],
            scoreA: 5,
            tradesA: PortauRules.MaxTradesPerMatch);

        Assert.False(capped.CanTrade(Seat.A));
        Assert.False(capped.TryTrade(Seat.A, card.Id, out error));
        Assert.Equal("no_trades_left", error);
    }

    [Fact]
    public void MulliganDiscardsTheHandAndDrawsFour()
    {
        var oldHand = new[]
        {
            Card(CardSuit.Suns, 0),
            Card(CardSuit.Suns, 1),
            Card(CardSuit.Suns, 2),
            Card(CardSuit.Suns, 3),
        };

        var deck = new[]
        {
            Card(CardSuit.Cores, 10),
            Card(CardSuit.Cores, 11),
            Card(CardSuit.Cores, 12),
            Card(CardSuit.Cores, 9),
            Card(CardSuit.Cores, 8),
        };

        var match = State(
            Board(
                (0, Card(CardSuit.Moons, 0)),
                (1, Card(CardSuit.Moons, 1)),
                (2, Card(CardSuit.Moons, 2)),
                (3, Card(CardSuit.Moons, 3))),
            oldHand,
            [Card(CardSuit.Cores, 0)],
            deck: deck);

        Assert.False(match.HasPlayable(Seat.A));
        Assert.False(match.HasSwap(Seat.A));
        Assert.True(match.CanMulligan(Seat.A));

        Assert.True(match.TryMulligan(Seat.A, out var error), error);
        Assert.Null(error);
        Assert.Equal(4, match.HandOf(Seat.A).Count);
        Assert.Equal(4, match.DiscardCards.Count);
        Assert.All(oldHand, card => Assert.Contains(match.DiscardCards, entry => entry.Id == card.Id));
        Assert.Contains(match.HandOf(Seat.A), card => card.Id == Card(CardSuit.Cores, 10).Id);
        Assert.True(match.CanAdvance);

        var result = match.CompleteTurn();
        Assert.Equal(PortauTurnAction.Mulligan, result.Action);
        Assert.Equal(0, result.Points);
        Assert.Equal(Seat.B, match.ActiveSeat);
        Assert.False(match.HasTradedThisTurn);
    }

    [Fact]
    public void MulliganRequiresNoPlayableCardAndNoSwap()
    {
        var match = State(
            Board((0, Card(CardSuit.Moons, 0))),
            [Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3), Card(CardSuit.Suns, 4)],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1)]);

        Assert.True(match.HasPlayable(Seat.A));
        Assert.False(match.CanMulligan(Seat.A));
        Assert.False(match.TryMulligan(Seat.A, out var error));
        Assert.Equal("has_playable", error);
    }

    [Fact]
    public void MulliganIsNotAvailableAfterATrade()
    {
        var first = Card(CardSuit.Suns, 0);
        var match = State(
            Board(
                (0, Card(CardSuit.Moons, 0)),
                (1, Card(CardSuit.Moons, 1)),
                (2, Card(CardSuit.Moons, 2)),
                (3, Card(CardSuit.Moons, 3))),
            [first, Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3)],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1), Card(CardSuit.Cores, 2)],
            scoreA: 3);

        Assert.True(match.CanMulligan(Seat.A));
        Assert.True(match.TryTrade(Seat.A, first.Id, out var error), error);
        Assert.True(match.HasTradedThisTurn);
        Assert.False(match.CanMulligan(Seat.A));
        Assert.False(match.TryMulligan(Seat.A, out error));
        Assert.Equal("already_traded", error);
    }

    [Fact]
    public void EndTurnIsOnlyAllowedWithoutAPlayableCard()
    {
        var match = State(
            Board(
                (0, Card(CardSuit.Moons, 0)),
                (1, Card(CardSuit.Moons, 1)),
                (2, Card(CardSuit.Moons, 2)),
                (3, Card(CardSuit.Moons, 3))),
            [Card(CardSuit.Suns, 0), Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3)],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1)]);

        Assert.True(match.CanEndTurn(Seat.A));
        Assert.True(match.TryEndTurn(Seat.A, out var error), error);
        Assert.Equal(PortauTurnAction.EndTurn, match.CompleteTurn().Action);
        Assert.Equal(Seat.B, match.ActiveSeat);

        var playable = State(
            Board((0, Card(CardSuit.Moons, 0))),
            [Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3), Card(CardSuit.Suns, 4)],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1)]);

        Assert.False(playable.CanEndTurn(Seat.A));
        Assert.False(playable.TryEndTurn(Seat.A, out error));
        Assert.Equal("has_playable", error);
    }

    [Fact]
    public void ARealActionResetsTheForfeitCounter()
    {
        var ace = Card(CardSuit.Suns, 0);
        var match = State(
            Board((8, Card(CardSuit.Moons, 8))),
            [ace, Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3)],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1)],
            forfeits: 5);

        Assert.Equal(5, match.ConsecutiveForfeits);
        Assert.True(match.TryPlay(Seat.A, ace.Id, null, out var error), error);
        Assert.Equal(0, match.ConsecutiveForfeits);
    }

    [Fact]
    public void ForfeitLosesTheTurnAndTenInARowEndAsADraw()
    {
        var first = State(
            Board((8, Card(CardSuit.Moons, 8))),
            [Card(CardSuit.Suns, 0), Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3)],
            [Card(CardSuit.Cores, 0)]);

        var result = first.ForfeitTurn();
        Assert.Equal(PortauTurnAction.Timeout, result.Action);
        Assert.Equal(1, first.ConsecutiveForfeits);
        Assert.Equal(Seat.B, first.ActiveSeat);
        Assert.False(result.MatchOver);
        Assert.False(first.CanAdvance);

        var nine = State(
            Board((8, Card(CardSuit.Moons, 8))),
            [Card(CardSuit.Suns, 0), Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3)],
            [Card(CardSuit.Cores, 0)],
            forfeits: PortauRules.ForfeitDrawLimit - 1);

        var final = nine.ForfeitTurn();
        Assert.True(final.MatchOver);
        Assert.Null(final.Winner);
        Assert.True(nine.IsOver);
        Assert.Null(nine.Winner);
        Assert.Equal(PortauRules.ForfeitDrawLimit, nine.ConsecutiveForfeits);
    }

    [Fact]
    public void FillingTheBoardEndsTheMatchWithTheHigherScore()
    {
        var king = Card(CardSuit.Suns, 12);
        var board = new PortauCard?[PortauRules.SlotCount];
        for (var slot = 0; slot < PortauRules.SlotCount - 1; slot++)
        {
            board[slot] = Card(CardSuit.Moons, slot);
        }

        var match = State(
            board,
            [king],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1)],
            scoreA: 9,
            scoreB: 10);

        Assert.True(match.TryPlay(Seat.A, king.Id, null, out var error), error);
        Assert.True(match.IsOver);
        Assert.Equal(Seat.A, match.Winner);
        // The board filled, so no replacement card was drawn.
        Assert.Empty(match.HandOf(Seat.A));

        var result = match.CompleteTurn();
        Assert.True(result.MatchOver);
        Assert.Equal(Seat.A, result.Winner);
        Assert.False(match.CanAdvance);
    }

    [Fact]
    public void FillingTheBoardWithEqualScoresIsADraw()
    {
        var king = Card(CardSuit.Suns, 12);
        var board = new PortauCard?[PortauRules.SlotCount];
        for (var slot = 0; slot < PortauRules.SlotCount - 1; slot++)
        {
            board[slot] = Card(CardSuit.Moons, slot);
        }

        var match = State(
            board,
            [king],
            [Card(CardSuit.Cores, 0)],
            deck: [Card(CardSuit.Cores, 1)],
            scoreA: 8,
            scoreB: 10);

        Assert.True(match.TryPlay(Seat.A, king.Id, null, out var error), error);
        Assert.True(match.IsOver);
        Assert.Null(match.Winner);

        var result = match.CompleteTurn();
        Assert.True(result.MatchOver);
        Assert.Null(result.Winner);

        Assert.False(match.TryPlay(Seat.B, Card(CardSuit.Cores, 0).Id, null, out error));
        Assert.Equal("match_over", error);
    }

    [Fact]
    public void TradedCardsNeverReturnButMulliganDiscardsReshuffle()
    {
        var removed = Card(CardSuit.Suns, 0);
        var discard = new[]
        {
            Card(CardSuit.Cores, 10),
            Card(CardSuit.Cores, 11),
            Card(CardSuit.Cores, 12),
            Card(CardSuit.Cores, 9),
        };

        var traded = State(
            Board((8, Card(CardSuit.Moons, 8))),
            [removed, Card(CardSuit.Suns, 1), Card(CardSuit.Suns, 2), Card(CardSuit.Suns, 3)],
            [Card(CardSuit.Cores, 0)],
            deck: [],
            discard: discard,
            scoreA: 5);

        Assert.True(traded.TryTrade(Seat.A, removed.Id, out var error), error);
        Assert.DoesNotContain(traded.HandOf(Seat.A), card => card.Id == removed.Id);
        Assert.DoesNotContain(traded.DeckCards, card => card.Id == removed.Id);
        Assert.DoesNotContain(traded.DiscardCards, card => card.Id == removed.Id);
    }

    [Fact]
    public void MulliganReshufflesMulliganDiscardsWhenTheDeckIsEmpty()
    {
        var oldHand = new[]
        {
            Card(CardSuit.Suns, 0),
            Card(CardSuit.Suns, 1),
            Card(CardSuit.Suns, 2),
            Card(CardSuit.Suns, 3),
        };

        var discard = new[]
        {
            Card(CardSuit.Cores, 10),
            Card(CardSuit.Cores, 11),
            Card(CardSuit.Cores, 12),
            Card(CardSuit.Cores, 9),
        };

        var match = State(
            Board(
                (0, Card(CardSuit.Moons, 0)),
                (1, Card(CardSuit.Moons, 1)),
                (2, Card(CardSuit.Moons, 2)),
                (3, Card(CardSuit.Moons, 3))),
            oldHand,
            [Card(CardSuit.Cores, 0)],
            deck: [],
            discard: discard);

        Assert.True(match.TryMulligan(Seat.A, out var error), error);
        Assert.Equal(4, match.HandOf(Seat.A).Count);
        Assert.Empty(match.DiscardCards);
        Assert.Equal(4, match.DeckCards.Count);

        var pool = match.HandOf(Seat.A)
            .Concat(match.DeckCards)
            .Select(card => card.Id)
            .ToHashSet();

        Assert.Equal(8, pool.Count);
        foreach (var card in oldHand.Concat(discard))
        {
            Assert.Contains(card.Id, pool);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(12345)]
    public void BotCanFinishAWholeMatchWithLegalMoves(int seed)
    {
        var match = new PortauMatch(seed);
        var guard = 0;

        while (!match.IsOver && guard++ < 1000)
        {
            var seat = match.ActiveSeat;
            var move = PortauBot.Choose(match, seat);

            Assert.NotNull(move);
            Assert.True(Apply(match, seat, move!), $"Bot move {move} was rejected.");

            if (match.CanAdvance)
            {
                match.CompleteTurn();
            }
        }

        Assert.True(match.IsOver, "The bot match did not finish.");
    }
}
