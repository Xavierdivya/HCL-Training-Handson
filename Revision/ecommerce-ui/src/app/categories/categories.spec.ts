
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Categories } from './categories';
import { CategoryService } from '../services/category';
import { of, throwError } from 'rxjs';

describe('Categories', () => {
  let component: Categories;
  let fixture: ComponentFixture<Categories>;

  const mockCategories = [
    {
      categoryId: 1,
      categoryName: 'Electronics',
      description: 'Electronic products',
      isActive: true
    },
    {
      categoryId: 2,
      categoryName: 'Books',
      description: 'Educational books',
      isActive: true
    }
  ];

  const categoryServiceMock = {
    getCategories: vi.fn(),
    addCategory: vi.fn(),
    updateCategory: vi.fn(),
    deleteCategory: vi.fn()
  };

  beforeEach(async () => {
    categoryServiceMock.getCategories.mockReturnValue(of(mockCategories));

    await TestBed.configureTestingModule({
      imports: [Categories],
      providers: [
        { provide: CategoryService, useValue: categoryServiceMock }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(Categories);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  it('should load categories', () => {
    expect(component.categories.length).toBe(2);
    expect(component.categories[0].categoryName).toBe('Electronics');
  });

  it('should add a category successfully', () => {
    categoryServiceMock.addCategory.mockReturnValue(of({}));

    component.category = {
      categoryName: 'Furniture',
      description: 'Furniture products'
    };

    component.saveCategory();

    expect(categoryServiceMock.addCategory).toHaveBeenCalled();
    expect(component.successMessage).toBe('Category added successfully!');
  });

  it('should handle category loading errors', () => {
    categoryServiceMock.getCategories.mockReturnValue(
      throwError(() => new Error('API error'))
    );

    component.loadCategories();

    expect(component.errorMessage).toBe(
      'Unable to load categories. Check API connection.'
    );
  });
});
