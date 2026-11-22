import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ShiftApiService } from './shift-api-service';

describe('ShiftApiService', () => {
  let service: ShiftApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(ShiftApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('should send filters and paging as query parameters', () => {
    service.getAll({ zoneId: 2, status: 'Published', from: null, onlyUnderstaffed: true, page: 3, pageSize: 10 })
      .subscribe(response => expect(response.totalCount).toBe(21));

    const request = http.expectOne(r => r.url === '/api/v1/shifts');
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('zoneId')).toBe('2');
    expect(request.request.params.get('status')).toBe('Published');
    expect(request.request.params.get('onlyUnderstaffed')).toBe('true');
    expect(request.request.params.get('page')).toBe('3');
    expect(request.request.params.has('from')).toBe(false);
    request.flush({ items: [], page: 3, pageSize: 10, totalCount: 21, totalPages: 3 });
  });

  it('should send version with PUT and use DELETE for removal', () => {
    const input = { workZoneId: 1, shiftTypeId: 1, startsAt: '2026-12-01T06:00:00', requiredEmployees: 2, status: 'Draft' as const };
    service.update(5, input, 'AAAAAAAAB9E=').subscribe();
    service.delete(5).subscribe();

    const put = http.expectOne({ method: 'PUT', url: '/api/v1/shifts/5' });
    expect(put.request.body).toEqual({ ...input, version: 'AAAAAAAAB9E=' });
    put.flush(null, { status: 204, statusText: 'No Content' });

    http.expectOne({ method: 'DELETE', url: '/api/v1/shifts/5' }).flush(null, { status: 204, statusText: 'No Content' });
  });
});
