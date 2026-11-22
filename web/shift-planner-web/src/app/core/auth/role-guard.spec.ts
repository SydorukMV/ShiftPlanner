import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { AuthService, Role } from './auth-service';
import { roleGuard } from './role-guard';

describe('roleGuard', () => {
  function run(authenticated: boolean, roles: Role[]) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { isAuthenticated: () => authenticated, hasRole: (...r: Role[]) => r.some(x => roles.includes(x)) } }
      ]
    });
    const guard = roleGuard('manager', 'admin');
    return TestBed.runInInjectionContext(() =>
      guard({} as ActivatedRouteSnapshot, { url: '/shifts/new' } as RouterStateSnapshot));
  }

  afterEach(() => TestBed.resetTestingModule());

  it('should allow manager', () => {
    expect(run(true, ['manager', 'employee'])).toBe(true);
  });

  it('should redirect employee to forbidden page', () => {
    const result = run(true, ['employee']) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(result)).toBe('/forbidden');
  });

  it('should redirect anonymous user to login with return url', () => {
    const result = run(false, []) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(result)).toBe('/login?returnUrl=%2Fshifts%2Fnew');
  });
});
