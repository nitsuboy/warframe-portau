using GameKit.Domain;

namespace Portau.Domain;

/// <summary>
/// A deliberately simple bot: take the highest-scoring legal placement, prefer
/// a real card over a Joker on a tie, trade permanently dead cards, and use the
/// Joker swap / mulligan / end-turn paths when nothing can be played.
/// </summary>
public static class PortauBot
{
    public static PortauMove? Choose(PortauMatch match, Seat seat)
    {
        if (match.IsOver || match.ActiveSeat != seat)
        {
            return null;
        }

        var hand = match.HandOf(seat);
        var play = BestPlay(match, seat);

        if (play is not null)
        {
            if (match.CanTrade(seat))
            {
                var dead = hand.FirstOrDefault(card =>
                    !PortauRules.IsPlayable(card, match.Board)
                    && !PortauRules.IsSwap(card, match.Board)
                    && !match.IsFresh(seat, card.Id));

                if (dead is not null)
                {
                    return new PortauMove(PortauMoveType.Trade, dead.Id);
                }
            }

            return play;
        }

        if (match.HasSwap(seat))
        {
            var swap = hand.FirstOrDefault(card => PortauRules.IsSwap(card, match.Board));
            if (swap is not null)
            {
                return new PortauMove(PortauMoveType.Swap, swap.Id);
            }
        }

        if (match.CanMulligan(seat))
        {
            return new PortauMove(PortauMoveType.Mulligan);
        }

        if (match.CanTrade(seat))
        {
            var tradable = hand.FirstOrDefault(card => !match.IsFresh(seat, card.Id));
            if (tradable is not null)
            {
                return new PortauMove(PortauMoveType.Trade, tradable.Id);
            }
        }

        return match.CanEndTurn(seat)
            ? new PortauMove(PortauMoveType.EndTurn)
            : null;
    }

    private static PortauMove? BestPlay(PortauMatch match, Seat seat)
    {
        PortauMove? best = null;
        var bestPoints = -1;
        var bestIsJoker = true;

        foreach (var card in match.HandOf(seat))
        {
            if (card.IsJoker)
            {
                for (var slot = 0; slot < PortauRules.SlotCount; slot++)
                {
                    if (match.Board[slot] is not null)
                    {
                        continue;
                    }

                    var points = PortauScoring.Points(match.Board, slot);
                    if (points > bestPoints || (points == bestPoints && bestIsJoker))
                    {
                        best = new PortauMove(PortauMoveType.Play, card.Id, slot);
                        bestPoints = points;
                        bestIsJoker = true;
                    }
                }

                continue;
            }

            if (match.Board[card.Slot] is not null)
            {
                continue;
            }

            var value = PortauScoring.Points(match.Board, card.Slot);
            if (value > bestPoints || (value == bestPoints && bestIsJoker))
            {
                best = new PortauMove(PortauMoveType.Play, card.Id, card.Slot);
                bestPoints = value;
                bestIsJoker = false;
            }
        }

        return best;
    }
}
