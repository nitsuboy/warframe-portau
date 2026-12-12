import { gameDictionaries } from './i18n';

/**
 * Deployment descriptor. The composition root selects exactly one of these, so
 * a second game is a new folder plus a different import in `main.tsx`.
 */
export const portauGame = {
  id: 'portau-skeleton',
  title: 'Portau',
  i18n: gameDictionaries,
};
