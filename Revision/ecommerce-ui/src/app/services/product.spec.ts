
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';

import {
  ProductService,
  ProductCreate,
  ProductUpdate
} from './product';

describe('ProductService', () => {
  let service: ProductService;
  let httpMock: HttpTestingController;

  const apiUrl = 'http://localhost:5259/api/products';

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        ProductService,
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(ProductService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should get all products', () => {
    const mockData = [
      {
        productId: 1,
        productName: 'Laptop',
        description: 'Dell Laptop',
        price: 50000,
        stockQuantity: 10,
        categoryId: 1,
        categoryName: 'Electronics',
        isActive: true
      }
    ];

    service.getProducts().subscribe(data => {
      expect(data).toEqual(mockData);
    });

    const request = httpMock.expectOne(apiUrl);
    expect(request.request.method).toBe('GET');
    request.flush(mockData);
  });

  it('should add a product', () => {
    const product: ProductCreate = {
      productName: 'Mouse',
      description: 'Wireless Mouse',
      price: 500,
      stockQuantity: 20,
      categoryId: 1
    };

    service.addProduct(product).subscribe();

    const request = httpMock.expectOne(apiUrl);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(product);
    request.flush({});
  });

  it('should update a product', () => {
    const product: ProductUpdate = {
      productName: 'Updated Mouse',
      description: 'Updated description',
      price: 700,
      stockQuantity: 15,
      categoryId: 1,
      isActive: true
    };

    service.updateProduct(1, product).subscribe();

    const request = httpMock.expectOne(`${apiUrl}/1`);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(product);
    request.flush({});
  });

  it('should delete a product', () => {
    service.deleteProduct(1).subscribe();

    const request = httpMock.expectOne(`${apiUrl}/1`);
    expect(request.request.method).toBe('DELETE');
    request.flush({});
  });
});