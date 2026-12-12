
import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

import {
  Category,
  CategoryService
} from '../services/category';

import {
  Product,
  ProductCreate,
  ProductService,
  ProductUpdate
} from '../services/product';

@Component({
  selector: 'app-products',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './products.html',
  styleUrl: './products.css'
})
export class Products implements OnInit {

  private productService = inject(ProductService);
  private categoryService = inject(CategoryService);
  private cdr = inject(ChangeDetectorRef);

  products: Product[] = [];
  categories: Category[] = [];

  editingId: number | null = null;

  errorMessage = '';
  successMessage = '';

  product: ProductCreate = {
    productName: '',
    description: '',
    price: 0,
    stockQuantity: 0,
    categoryId: 0
  };

  ngOnInit(): void {
    console.log('Products component initialized');

    this.loadProducts();
    this.loadCategories();
  }

  loadProducts(): void {
    console.log('Fetching products from API...');

    this.productService.getProducts().subscribe({
      next: (data) => {
        console.log('Products received:', data);

        this.products = data;
        this.errorMessage = '';
        this.cdr.markForCheck();
      },
      error: (error) => {
        console.error('Initial product loading failed:', error);

        this.errorMessage =
          'Unable to load products. Check API connection.';
        this.cdr.markForCheck();
      }
    });
  }

  loadCategories(): void {
    console.log('Fetching categories from API...');

    this.categoryService.getCategories().subscribe({
      next: (data) => {
        console.log('Categories received:', data);

        this.categories = data.filter(c => c.isActive);
        this.cdr.markForCheck();
      },
      error: (error) => {
        console.error('Category loading failed:', error);

        this.errorMessage = 'Unable to load categories.';
        this.cdr.markForCheck();
      }
    });
  }

  saveProduct(): void {
    this.errorMessage = '';
    this.successMessage = '';

    if (this.editingId === null) {

      this.productService.addProduct(this.product).subscribe({
        next: () => {
          this.successMessage = 'Product added successfully!';
          this.resetForm();
          this.loadProducts();
        },
        error: (error) => {
          console.error('Product creation failed:', error);

          this.errorMessage =
            error.error?.message || 'Unable to add product.';
        }
      });

    } else {

      const updateData: ProductUpdate = {
        productName: this.product.productName,
        description: this.product.description,
        price: this.product.price,
        stockQuantity: this.product.stockQuantity,
        categoryId: this.product.categoryId,
        isActive: true
      };

      this.productService.updateProduct(
        this.editingId,
        updateData
      ).subscribe({
        next: () => {
          this.successMessage = 'Product updated successfully!';
          this.resetForm();
          this.loadProducts();
        },
        error: (error) => {
          console.error('Product update failed:', error);

          this.errorMessage =
            error.error?.message || 'Unable to update product.';
        }
      });
    }
  }

  editProduct(product: Product): void {
    this.editingId = product.productId;

    this.product = {
      productName: product.productName,
      description: product.description,
      price: product.price,
      stockQuantity: product.stockQuantity,
      categoryId: product.categoryId
    };

    this.successMessage = '';
    this.errorMessage = '';
  }

  deleteProduct(id: number): void {
    if (!confirm('Are you sure you want to delete this product?')) {
      return;
    }

    this.productService.deleteProduct(id).subscribe({
      next: () => {
        this.successMessage = 'Product deleted successfully!';
        this.loadProducts();

        if (this.editingId === id) {
          this.resetForm();
        }
      },
      error: (error) => {
        console.error('Product deletion failed:', error);

        this.errorMessage =
          error.error?.message || 'Unable to delete product.';
      }
    });
  }

  compareCategory(a: number, b: number): boolean {
    return a === b;
  }

  resetForm(): void {
    this.editingId = null;

    this.product = {
      productName: '',
      description: '',
      price: 0,
      stockQuantity: 0,
      categoryId: 0
    };
  }
}