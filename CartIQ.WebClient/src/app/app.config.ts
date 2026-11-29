import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';

import { routes } from './app.routes';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideZonelessChangeDetection } from '@angular/core';
import { apiBaseUrlInterceptor } from './application/interceptors/apiBaseUrl.interceptor';
import { API_BASE_URL } from '@data/config/api-base-url.token';
import { environment } from 'environments/environment';
import { provideSpartanHlm } from '@spartan-ng/helm/utils';

export const appConfig: ApplicationConfig = {
  providers: [
    provideZonelessChangeDetection(),
    provideHttpClient(withInterceptors([apiBaseUrlInterceptor])),
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideSpartanHlm(),
    { provide: API_BASE_URL, useValue: environment.apiUrl },
  ]
};
