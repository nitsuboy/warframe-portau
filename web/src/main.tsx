import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { I18nProvider } from '@kit/i18n';
import { portauGame } from '@game/index';
import App from './App';
import './index.css';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <I18nProvider game={portauGame.i18n}>
      <App />
    </I18nProvider>
  </StrictMode>,
);
