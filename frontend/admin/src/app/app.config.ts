import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withInMemoryScrolling } from '@angular/router';
import { providePrimeNG } from 'primeng/config';

import { routes } from './app.routes';
import { appTheme } from './core/config/app-theme';
import { arabicTranslation } from './core/config/arabic-translation';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(
      routes,
      withInMemoryScrolling({ anchorScrolling: 'enabled', scrollPositionRestoration: 'enabled' }),
    ),
    providePrimeNG({
      translation: arabicTranslation,
      theme: {
        preset: appTheme,
        options: {
          darkModeSelector: false,
          cssLayer: { name: 'primeng', order: 'base, bootstrap, primeng, utilities' },
        },
      },
    }),
  ],
};
