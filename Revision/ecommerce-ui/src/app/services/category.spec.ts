
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';

import {
  CategoryService,
  CategoryCreate,
  CategoryUpdate
} from './category';

describe('CategoryService', () => {
  let service: CategoryService;
  let httpMock: HttpTestingController;

  const apiUrl = 'http://localhost:5259/api/categories';

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        CategoryService,
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(CategoryService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should get all categories', () => {
    const mockData = [
      {
        categoryId: 1,
        categoryName: 'Electronics',
        description: 'Electronic products',
        isActive: true
      }
    ];

    service.getCategories().subscribe(data => {
      expect(data).toEqual(mockData);
    });

    const request = httpMock.expectOne(apiUrl);
    expect(request.request.method).toBe('GET');
    request.flush(mockData);
  });

  it('should add a category', () => {
    const category: CategoryCreate = {
      categoryName: 'Books',
      description: 'Educational books'
    };

    service.addCategory(category).subscribe();

    const request = httpMock.expectOne(apiUrl);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(category);
    request.flush({});
  });

  it('should update a category', () => {
    const category: CategoryUpdate = {
      categoryName: 'Updated Books',
      description: 'Updated description',
      isActive: true
    };

    service.updateCategory(1, category).subscribe();

    const request = httpMock.expectOne(`${apiUrl}/1`);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(category);
    request.flush({});
  });

  it('should delete a category', () => {
    service.deleteCategory(1).subscribe();

    const request = httpMock.expectOne(`${apiUrl}/1`);
    expect(request.request.method).toBe('DELETE');
    request.flush({});
  });
});