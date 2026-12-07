
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Products } from './products';
import { ProductService } from '../services/product';
import { CategoryService } from '../services/category';
import { of, throwError } from 'rxjs';

describe('Products', () => {
  let component: Products;
  let fixture: ComponentFixture<Products>;

  const mockProducts = [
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

  const mockCategories = [
    {
      categoryId: 1,
      categoryName: 'Electronics',
      description: 'Electronic products',
      isActive: true
    }
  ];

  const productServiceMock = {
    getProducts: vi.fn(),
    addProduct: vi.fn(),
    updateProduct: vi.fn(),
    deleteProduct: vi.fn()
  };

  const categoryServiceMock = {
    getCategories: vi.fn()
  };

  beforeEach(async () => {
    productServiceMock.getProducts.mockReturnValue(of(mockProducts));
    categoryServiceMock.getCategories.mockReturnValue(of(mockCategories));

    await TestBed.configureTestingModule({
      imports: [Products],
      providers: [
        { provide: ProductService, useValue: productServiceMock },
        { provide: CategoryService, useValue: categoryServiceMock }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(Products);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  it('should load products', () => {
    expect(component.products.length).toBe(1);
    expect(component.products[0].productName).toBe('Laptop');
  });

  it('should load categories', () => {
    expect(component.categories.length).toBe(1);
    expect(component.categories[0].categoryName).toBe('Electronics');
  });

  it('should handle product loading errors', () => {
    productServiceMock.getProducts.mockReturnValue(
      throwError(() => new Error('API error'))
    );

    component.loadProducts();

    expect(component.errorMessage).toBe(
      'Unable to load products. Check API connection.'
    );
  });
});