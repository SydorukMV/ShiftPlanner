import { Injectable, computed, inject, signal } from '@angular/core';
import { OAuthService } from 'angular-oauth2-oidc';
import { environment } from '../../../environments/environment';

export type Role = 'admin' | 'manager' | 'employee';

export interface CurrentUser {
  name: string;
  email: string;
  roles: Role[];
}

interface AccessTokenClaims {
  name?: string;
  preferred_username?: string;
  email?: string;
  roles?: Role[];
}

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private readonly oauth = inject(OAuthService);
  private readonly userState = signal<CurrentUser | null>(null);

  readonly user = this.userState.asReadonly();
  readonly isAuthenticated = computed(() => this.user() !== null);

  async init(): Promise<void> {
    this.oauth.configure({
      issuer: environment.auth.issuer,
      clientId: environment.auth.clientId,
      redirectUri: `${window.location.origin}/`,
      postLogoutRedirectUri: `${window.location.origin}/login`,
      responseType: 'code',
      scope: 'openid profile email',
      requireHttps: false,
      showDebugInformation: !environment.production
    });

    await this.oauth.loadDiscoveryDocumentAndTryLogin();
    this.refreshUser();

    const returnUrl = this.oauth.state ? decodeURIComponent(this.oauth.state) : null;
    if (this.isAuthenticated() && returnUrl?.startsWith('/')) {
      window.history.replaceState(null, '', returnUrl);
    }
  }

  token(): string | null {
    return this.oauth.hasValidAccessToken() ? this.oauth.getAccessToken() : null;
  }

  hasRole(...roles: Role[]): boolean {
    const userRoles = this.user()?.roles ?? [];
    return roles.some(role => userRoles.includes(role));
  }

  login(returnUrl = '/shifts'): void {
    this.oauth.initCodeFlow(returnUrl);
  }

  logout(): void {
    this.userState.set(null);
    this.oauth.logOut();
  }

  clearSession(): void {
    this.userState.set(null);
    this.oauth.logOut(true);
  }

  private refreshUser(): void {
    const token = this.token();
    if (!token) {
      this.userState.set(null);
      return;
    }

    const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    const bytes = Uint8Array.from(atob(payload), c => c.charCodeAt(0));
    const claims = JSON.parse(new TextDecoder().decode(bytes)) as AccessTokenClaims;
    this.userState.set({
      name: claims.name ?? claims.preferred_username ?? '',
      email: claims.email ?? '',
      roles: claims.roles ?? []
    });
  }
}
