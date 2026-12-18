import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from './auth.service';
import { environment } from '../../environments/environment';

function fakeJwt(sub: number, expSeconds: number): string {
  const header = btoa(JSON.stringify({ alg: 'HS256', typ: 'JWT' }));
  const payload = btoa(JSON.stringify({ sub: String(sub), email: 'u@test.uz', exp: expSeconds }));
  return `${header}.${payload}.sig`;
}

describe('AuthService', () => {
  let service: AuthService;
  let controller: HttpTestingController;
  let router: Router;

  beforeEach(() => {
    localStorage.clear();

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
      ],
    });

    service = TestBed.inject(AuthService);
    controller = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    controller.verify();
    localStorage.clear();
  });

  it('после login сохраняет токен и определяет userId и isLoggedIn', async () => {
    const token = fakeJwt(15, Math.floor(Date.now() / 1000) + 3600);
    const loginPromise = service.login({ email: 'u@test.uz', password: 'secret' });

    const req = controller.expectOne(`${environment.apiUrl}/api/auth/login`);
    expect(req.request.method).toBe('POST');
    req.flush({
      token,
      expiresAt: new Date(Date.now() + 3600_000).toISOString(),
      userId: 15,
      email: 'u@test.uz',
    });

    await loginPromise;

    expect(service.isLoggedIn()).toBe(true);
    expect(service.userId()).toBe(15);
    expect(localStorage.getItem('auth_token')).toBe(token);
  });

  it('при logout очищает токен и переводит на главную', () => {
    const token = fakeJwt(15, Math.floor(Date.now() / 1000) + 3600);
    localStorage.setItem('auth_token', token);
    let navigatedTo: unknown = null;
    router.navigate = ((commands: unknown) => {
      navigatedTo = commands;
      return Promise.resolve(true);
    }) as typeof router.navigate;

    service.logout();

    expect(localStorage.getItem('auth_token')).toBeNull();
    expect(service.isLoggedIn()).toBe(false);
    expect(navigatedTo).toEqual(['/']);
  });
});
