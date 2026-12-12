import type { BaseTranslationKey, Dictionaries, TranslateParams } from '@kit/i18n';
import { useI18n } from '@kit/i18n';
import { gameEn } from './en';
import type { GameTranslationKey } from './en';
import { gamePt } from './pt';
import { gameZh } from './zh';

export type { GameTranslationKey };
export type TranslationKey = BaseTranslationKey | GameTranslationKey;

export const gameDictionaries: Dictionaries = {
  en: gameEn,
  pt: gamePt,
  zh: gameZh,
};

/**
 * Widens the kit hook to the game's own keys. Components use this instead of
 * the kit's `useI18n` so game strings stay type-checked.
 */
export function useGameI18n() {
  const i18n = useI18n();
  return {
    ...i18n,
    t: (key: TranslationKey, params?: TranslateParams) => i18n.t(key, params),
  };
}
