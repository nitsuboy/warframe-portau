using GameKit.Domain;

namespace Portau.Domain;

/// <summary>
/// Pure rules state for one Portau match. It knows nothing about clocks, rooms,
/// sockets or bots: it validates actions, scores placements and decides when a
/// turn or the match is over.
///
/// The GameKit adapter calls a <c>Try…</c> method for one action. A turn-ending
/// action leaves a pending <see cref="PortauTurnResult"/> and
/// <see cref="CanAdvance"/> becomes true; the adapter then calls
/// <see cref="CompleteTurn"/> once to switch seats. Trades never end a turn, so
/// they leave no pending step and the framework only rebroadcasts state.
/// </summary>
public sealed class PortauMatch
{
    private readonly List<PortauCard?> _board =
        new(Enumerable.Repeat<PortauCard?>(null, PortauRules.SlotCount));

    private readonly List<PortauCard>[] _hands = [new(), new()];
    private readonly HashSet<string>[] _fresh = [new(), new()];
    private readonly List<PortauCard> _deck = new();
    private readonly List<PortauCard> _discard = new();
    private readonly int[] _scores = new int[2];
    private readonly int[] _tradesUsed = new int[2];
    private readonly Random _rng;

    private Seat _activeSeat;
    private int _consecutiveForfeits;
    private bool _hasTradedThisTurn;
    private bool _over;
    private Seat? _winner;
    private PortauTurnResult? _pending;
    private int _completedTurns;

    /// <summary>Shuffles a fresh deck, deals four cards each and places the opening card.</summary>
    public PortauMatch(int? seed = null, Seat? firstSeat = null)
    {
        _rng = seed is { } value ? new Random(value) : new Random();
        _deck.AddRange(PortauDeck.Shuffled(_rng));
        Deal(Seat.A, PortauRules.HandSize);
        Deal(Seat.B, PortauRules.HandSize);
        PlaceOpeningCard();
        _activeSeat = firstSeat ?? NextSeat();
    }

    /// <summary>An exact starting position for tests.</summary>
    internal PortauMatch(
        IReadOnlyList<PortauCard?> board,
        IReadOnlyList<PortauCard> handA,
        IReadOnlyList<PortauCard> handB,
        IReadOnlyList<PortauCard> deck,
        IReadOnlyList<PortauCard>? discard = null,
        Seat activeSeat = Seat.A,
        int scoreA = 0,
        int scoreB = 0,
        int tradesUsedA = 0,
        int tradesUsedB = 0,
        int consecutiveForfeits = 0,
        bool hasTradedThisTurn = false,
        IReadOnlyList<string>? freshA = null,
        IReadOnlyList<string>? freshB = null,
        int? seed = null)
    {
        if (board.Count != PortauRules.SlotCount)
        {
            throw new ArgumentException($"A Portau board has {PortauRules.SlotCount} slots.", nameof(board));
        }

        _rng = seed is { } value ? new Random(value) : new Random();

        _board.Clear();
        _board.AddRange(board);
        _hands[(int)Seat.A].AddRange(handA);
        _hands[(int)Seat.B].AddRange(handB);
        _deck.AddRange(deck);
        if (discard is not null)
        {
            _discard.AddRange(discard);
        }

        _activeSeat = activeSeat;
        _scores[(int)Seat.A] = scoreA;
        _scores[(int)Seat.B] = scoreB;
        _tradesUsed[(int)Seat.A] = tradesUsedA;
        _tradesUsed[(int)Seat.B] = tradesUsedB;
        _consecutiveForfeits = consecutiveForfeits;
        _hasTradedThisTurn = hasTradedThisTurn;
        if (freshA is not null)
        {
            _fresh[(int)Seat.A].UnionWith(freshA);
        }

        if (freshB is not null)
        {
            _fresh[(int)Seat.B].UnionWith(freshB);
        }

        if (_board.All(slot => slot is not null))
        {
            _over = true;
            _winner = CompareScores();
        }
    }

    public Seat ActiveSeat => _activeSeat;

    public bool IsOver => _over;

    public Seat? Winner => _winner;

    public bool CanAdvance => _pending is not null;

    public int ConsecutiveForfeits => _consecutiveForfeits;

    public int CompletedTurns => _completedTurns;

    public int DeckCount => _deck.Count;

    public bool HasTradedThisTurn => _hasTradedThisTurn;

    /// <summary>Test seam: the remaining deck, top first.</summary>
    internal IReadOnlyList<PortauCard> DeckCards => _deck;

    /// <summary>Test seam: mulligan discards waiting to be reshuffled.</summary>
    internal IReadOnlyList<PortauCard> DiscardCards => _discard;

    public IReadOnlyList<PortauCard?> Board => _board;

    public IReadOnlyList<PortauCard> HandOf(Seat seat) => _hands[(int)seat];

    public int ScoreOf(Seat seat) => _scores[(int)seat];

    public int TradesLeft(Seat seat) => PortauRules.MaxTradesPerMatch - _tradesUsed[(int)seat];

    public bool IsFresh(Seat seat, string cardId) => _fresh[(int)seat].Contains(cardId);

    public bool HasPlayable(Seat seat) =>
        !_over && _hands[(int)seat].Any(card => PortauRules.IsPlayable(card, _board));

    public bool HasSwap(Seat seat) =>
        !_over && _hands[(int)seat].Any(card => PortauRules.IsSwap(card, _board));

    public bool CanMulligan(Seat seat) =>
        !_over
        && seat == _activeSeat
        && !_hasTradedThisTurn
        && !HasPlayable(seat)
        && !HasSwap(seat);

    public bool CanTrade(Seat seat) =>
        !_over
        && seat == _activeSeat
        && _scores[(int)seat] >= PortauRules.TradeCost
        && TradesLeft(seat) > 0
        && _hands[(int)seat].Any(card => !IsFresh(seat, card.Id))
        && CanDraw();

    public bool CanEndTurn(Seat seat) =>
        !_over && seat == _activeSeat && !HasPlayable(seat);

    /// <summary>Places a normal card on its slot or a Joker on any empty slot.</summary>
    public bool TryPlay(Seat seat, string? cardId, int? slot, out string? error)
    {
        if (!CanAct(seat, out error))
        {
            return false;
        }

        var index = FindHandCard(seat, cardId);
        if (index < 0)
        {
            error = "card_not_in_hand";
            return false;
        }

        var card = _hands[(int)seat][index];
        int target;

        if (card.IsJoker)
        {
            if (slot is null)
            {
                error = "slot_required";
                return false;
            }

            target = slot.Value;
            if (!PortauRules.IsValidSlot(target))
            {
                error = "invalid_slot";
                return false;
            }
        }
        else
        {
            target = card.Slot;
            if (slot is not null && slot.Value != target)
            {
                error = "wrong_slot";
                return false;
            }
        }

        if (_board[target] is not null)
        {
            error = "slot_occupied";
            return false;
        }

        var points = PortauScoring.Points(_board, target);
        _hands[(int)seat].RemoveAt(index);
        _board[target] = card;
        _scores[(int)seat] += points;
        _fresh[(int)seat].Remove(card.Id);
        _consecutiveForfeits = 0;

        if (_board.All(entry => entry is not null))
        {
            _over = true;
            _winner = CompareScores();
        }
        else
        {
            // The hand returns to four. If the board just filled, the match is
            // over and no replacement is drawn.
            var drawn = DrawTop();
            if (drawn is not null)
            {
                _hands[(int)seat].Add(drawn);
            }
        }

        _pending = NewResult(seat, PortauTurnAction.Play, card, target, points);
        error = null;
        return true;
    }

    /// <summary>Replaces a Joker on the board with the real card of that rank.</summary>
    public bool TrySwap(Seat seat, string? cardId, out string? error)
    {
        if (!CanAct(seat, out error))
        {
            return false;
        }

        var index = FindHandCard(seat, cardId);
        if (index < 0)
        {
            error = "card_not_in_hand";
            return false;
        }

        var card = _hands[(int)seat][index];
        if (card.IsJoker)
        {
            error = "joker_has_no_slot";
            return false;
        }

        var slot = card.Slot;
        if (_board[slot] is not { IsJoker: true } joker)
        {
            error = "no_joker_to_swap";
            return false;
        }

        _hands[(int)seat].RemoveAt(index);
        _board[slot] = card;
        _hands[(int)seat].Add(joker);
        _fresh[(int)seat].Remove(card.Id);
        _fresh[(int)seat].Remove(joker.Id);
        _consecutiveForfeits = 0;
        // A swap scores nothing and does not draw: the Joker fills the hand.
        _pending = NewResult(seat, PortauTurnAction.Swap, card, slot, 0);
        error = null;
        return true;
    }

    /// <summary>Pays one point to replace one non-fresh hand card. Never ends the turn.</summary>
    public bool TryTrade(Seat seat, string? cardId, out string? error)
    {
        if (!CanAct(seat, out error))
        {
            return false;
        }

        var index = FindHandCard(seat, cardId);
        if (index < 0)
        {
            error = "card_not_in_hand";
            return false;
        }

        var card = _hands[(int)seat][index];
        if (IsFresh(seat, card.Id))
        {
            error = "fresh_card";
            return false;
        }

        if (_scores[(int)seat] < PortauRules.TradeCost)
        {
            error = "not_enough_points";
            return false;
        }

        if (TradesLeft(seat) <= 0)
        {
            error = "no_trades_left";
            return false;
        }

        if (!CanDraw())
        {
            error = "deck_empty";
            return false;
        }

        _scores[(int)seat] -= PortauRules.TradeCost;
        _tradesUsed[(int)seat]++;
        _hands[(int)seat].RemoveAt(index);
        _fresh[(int)seat].Remove(card.Id);
        // The traded card leaves the game; it is never reshuffled.

        var drawn = DrawTop();
        if (drawn is not null)
        {
            _hands[(int)seat].Add(drawn);
            _fresh[(int)seat].Add(drawn.Id);
        }

        _hasTradedThisTurn = true;
        _consecutiveForfeits = 0;
        error = null;
        return true;
    }

    /// <summary>
    /// Discards the whole hand for four new cards. Only available before a
    /// trade, with no playable card and no Joker swap.
    /// </summary>
    public bool TryMulligan(Seat seat, out string? error)
    {
        if (!CanAct(seat, out error))
        {
            return false;
        }

        if (_hasTradedThisTurn)
        {
            error = "already_traded";
            return false;
        }

        if (HasPlayable(seat))
        {
            error = "has_playable";
            return false;
        }

        if (HasSwap(seat))
        {
            error = "swap_available";
            return false;
        }

        _discard.AddRange(_hands[(int)seat]);
        _hands[(int)seat].Clear();
        _fresh[(int)seat].Clear();

        for (var i = 0; i < PortauRules.HandSize; i++)
        {
            var card = DrawTop();
            if (card is null)
            {
                break;
            }

            _hands[(int)seat].Add(card);
        }

        _consecutiveForfeits = 0;
        _pending = NewResult(seat, PortauTurnAction.Mulligan, null, null, 0);
        error = null;
        return true;
    }

    /// <summary>Passes the turn when the active seat has no playable card.</summary>
    public bool TryEndTurn(Seat seat, out string? error)
    {
        if (!CanAct(seat, out error))
        {
            return false;
        }

        if (HasPlayable(seat))
        {
            error = "has_playable";
            return false;
        }

        _consecutiveForfeits = 0;
        _pending = NewResult(seat, PortauTurnAction.EndTurn, null, null, 0);
        error = null;
        return true;
    }

    /// <summary>
    /// The active seat did not act before the clock expired. Its turn is lost;
    /// ten consecutive forfeits end the match as a draw.
    /// </summary>
    public PortauTurnResult ForfeitTurn()
    {
        if (_over || _pending is not null)
        {
            throw new InvalidOperationException("No active turn can be forfeited.");
        }

        var actor = _activeSeat;
        _fresh[(int)actor].Clear();
        _consecutiveForfeits++;

        if (_consecutiveForfeits >= PortauRules.ForfeitDrawLimit)
        {
            _over = true;
            _winner = null;
        }

        _pending = NewResult(actor, PortauTurnAction.Timeout, null, null, 0);
        return CompleteTurn();
    }

    /// <summary>Finishes the pending turn and hands play to the other seat.</summary>
    public PortauTurnResult CompleteTurn()
    {
        var result = _pending
            ?? throw new InvalidOperationException("No turn is ready to complete.");

        _pending = null;
        _hasTradedThisTurn = false;
        _fresh[(int)Seat.A].Clear();
        _fresh[(int)Seat.B].Clear();
        _completedTurns++;

        if (!_over)
        {
            _activeSeat = _activeSeat.Opponent();
        }

        return result;
    }

    private bool CanAct(Seat seat, out string? error)
    {
        if (_over)
        {
            error = "match_over";
            return false;
        }

        if (_pending is not null)
        {
            error = "turn_already_ended";
            return false;
        }

        if (seat != _activeSeat)
        {
            error = "not_your_turn";
            return false;
        }

        error = null;
        return true;
    }

    private int FindHandCard(Seat seat, string? cardId)
    {
        if (string.IsNullOrEmpty(cardId))
        {
            return -1;
        }

        var hand = _hands[(int)seat];
        for (var i = 0; i < hand.Count; i++)
        {
            if (string.Equals(hand[i].Id, cardId, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    private PortauTurnResult NewResult(
        Seat actor,
        PortauTurnAction action,
        PortauCard? card,
        int? slot,
        int points) =>
        new(
            actor,
            action,
            card,
            slot,
            points,
            _scores[(int)Seat.A],
            _scores[(int)Seat.B],
            _over,
            _winner,
            _completedTurns + 1);

    private void Deal(Seat seat, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var card = DrawTop()
                ?? throw new InvalidOperationException("The deck ran out during the initial deal.");
            _hands[(int)seat].Add(card);
        }
    }

    private void PlaceOpeningCard()
    {
        // A Joker opening card goes to the bottom and another card is drawn.
        for (var attempt = 0; attempt <= PortauDeck.JokerCount; attempt++)
        {
            var card = DrawTop()
                ?? throw new InvalidOperationException("The deck ran out while placing the opening card.");

            if (card.IsJoker)
            {
                _deck.Add(card);
                continue;
            }

            _board[card.Slot] = card;
            return;
        }

        throw new InvalidOperationException("Could not find a non-Joker opening card.");
    }

    private PortauCard? DrawTop()
    {
        if (_deck.Count == 0)
        {
            ReshuffleDiscard();
        }

        if (_deck.Count == 0)
        {
            return null;
        }

        var card = _deck[0];
        _deck.RemoveAt(0);
        return card;
    }

    /// <summary>Only mulligan discards return to the deck. Traded cards are gone.</summary>
    private void ReshuffleDiscard()
    {
        if (_discard.Count == 0)
        {
            return;
        }

        for (var i = _discard.Count - 1; i > 0; i--)
        {
            var j = _rng.Next(i + 1);
            (_discard[i], _discard[j]) = (_discard[j], _discard[i]);
        }

        _deck.AddRange(_discard);
        _discard.Clear();
    }

    private bool CanDraw() => _deck.Count > 0 || _discard.Count > 0;

    private Seat? CompareScores() =>
        _scores[(int)Seat.A] > _scores[(int)Seat.B]
            ? Seat.A
            : _scores[(int)Seat.B] > _scores[(int)Seat.A]
                ? Seat.B
                : null;

    private Seat NextSeat() => _rng.Next(2) == 0 ? Seat.A : Seat.B;
}
