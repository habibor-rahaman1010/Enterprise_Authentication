import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { definePreset } from '@primeuix/themes';
import Aura from '@primeuix/themes/aura';
import { ConfirmationService, MessageService } from 'primeng/api';
import { providePrimeNG } from 'primeng/config';
import { routes } from './app.routes';
import { AuthStore } from './core/auth/auth.store';
import { authInterceptor } from './core/interceptors/auth.interceptor';
import { errorInterceptor } from './core/interceptors/error.interceptor';
import { loadingInterceptor } from './core/interceptors/loading.interceptor';

/** Aura with an indigo primary colour. Light/dark surfaces switch automatically with the '.app-dark' class. */
const ErpPreset = definePreset(Aura, {
  semantic: {
    primary: {
      50: '{indigo.50}',
      100: '{indigo.100}',
      200: '{indigo.200}',
      300: '{indigo.300}',
      400: '{indigo.400}',
      500: '{indigo.500}',
      600: '{indigo.600}',
      700: '{indigo.700}',
      800: '{indigo.800}',
      900: '{indigo.900}',
      950: '{indigo.950}',
    },
  },
});

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    // Order matters: error (outermost, sees final errors) -> loading -> auth (innermost, adds token / refreshes on 401)
    provideHttpClient(
      withFetch(),
      withInterceptors([errorInterceptor, loadingInterceptor, authInterceptor]),
    ),
    providePrimeNG({
      ripple: true,
      theme: {
        preset: ErpPreset,
        options: {
          darkModeSelector: '.app-dark',
          // Put PrimeNG in its own CSS layer (order declared in src/tailwind.css) so Tailwind utilities can override it.
          cssLayer: { name: 'primeng', order: 'theme, base, primeng' },
        },
      },
    }),
    MessageService,
    ConfirmationService,
    // Restore the session (refresh token -> access token -> permissions) before the first route is activated.
    provideAppInitializer(() => inject(AuthStore).initialize()),
  ],
};
