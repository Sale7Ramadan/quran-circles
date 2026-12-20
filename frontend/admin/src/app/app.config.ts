import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter, withInMemoryScrolling } from '@angular/router';
import { providePrimeNG } from 'primeng/config';

import { routes } from './app.routes';
import { appTheme } from './core/config/app-theme';
import { arabicTranslation } from './core/config/arabic-translation';
import { authInterceptor } from './core/auth/auth.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withInterceptors([authInterceptor])),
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
