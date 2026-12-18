import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from '../services/auth.service';
import { environment } from '../../environments/environment';

describe('authInterceptor', () => {
  let http: HttpClient;
  let controller: HttpTestingController;
  let authStub: { getToken: () => string | null; logout: () => void };

  beforeEach(() => {
    authStub = {
      getToken: () => 'jwt-token-123',
      logout: () => {},
    };

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: authStub },
      ],
    });

    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
  });

  afterEach(() => controller.verify());

  it('добавляет Authorization Bearer к запросу на наш API', () => {
    http.get(`${environment.apiUrl}/api/listings`).subscribe();

    const req = controller.expectOne(`${environment.apiUrl}/api/listings`);
    expect(req.request.headers.get('Authorization')).toBe('Bearer jwt-token-123');
    req.flush([]);
  });

  it('не добавляет токен к запросу на чужой адрес', () => {
    http.get('https://example.com').subscribe();

    const req = controller.expectOne('https://example.com');
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush({});
  });
});
