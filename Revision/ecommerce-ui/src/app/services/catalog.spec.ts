import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CatalogService } from './catalog';

describe('CatalogService', () => {
  let service: CatalogService; let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [CatalogService, provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(CatalogService); http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());
  it('sends search, filter, sort and pagination parameters', () => {
    service.search({ q: 'phone', categoryId: 3, minPrice: 10, maxPrice: 900, sort: 'priceDesc', page: 2, pageSize: 8 }).subscribe();
    const req = http.expectOne(r => r.url === 'http://localhost:5259/api/catalog/products');
    expect(req.request.params.get('q')).toBe('phone');
    expect(req.request.params.get('categoryId')).toBe('3');
    expect(req.request.params.get('sort')).toBe('priceDesc');
    expect(req.request.params.get('page')).toBe('2');
    expect(req.request.params.get('pageSize')).toBe('8');
    req.flush({ items: [], page: 2, pageSize: 8, totalCount: 0, totalPages: 0 });
  });
});
