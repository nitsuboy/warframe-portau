import { SUIT_GLYPHS } from '../game/rules';
import type { CardState } from '../game/types';
import { useGameI18n } from '../i18n';

interface CardFaceProps {
  card: CardState;
  compact?: boolean;
  selected?: boolean;
  dimmed?: boolean;
}

/**
 * One physical card. Public information: both hands and the board are open, so
 * the same face is used everywhere. Interaction lives in the parent button.
 */
export function CardFace({ card, compact = false, selected = false, dimmed = false }: CardFaceProps) {
  const { t } = useGameI18n();
  const classes = [
    'card-face',
    card.joker ? 'joker' : '',
    card.color ?? '',
    compact ? 'compact' : '',
    selected ? 'selected' : '',
    dimmed ? 'dimmed' : '',
  ]
    .filter(Boolean)
    .join(' ');

  return (
    <span className={classes} aria-hidden="true">
      {card.joker ? (
        <>
          <span className="card-rank">◈</span>
          <span className="card-suit">{t('game.joker').toUpperCase()}</span>
        </>
      ) : (
        <>
          <span className="card-rank">{card.rank}</span>
          <span className="card-suit">{card.suit ? SUIT_GLYPHS[card.suit] : ''}</span>
        </>
      )}
      {card.fresh && <span className="card-fresh">{t('game.fresh')}</span>}
    </span>
  );
}
