
import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

import {
  Category,
  CategoryCreate,
  CategoryService,
  CategoryUpdate
} from '../services/category';

@Component({
  selector: 'app-categories',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './categories.html',
  styleUrl: './categories.css'
})
export class Categories implements OnInit {

  private categoryService = inject(CategoryService);
  private cdr = inject(ChangeDetectorRef);

  categories: Category[] = [];

  editingId: number | null = null;

  errorMessage = '';
  successMessage = '';

  category: CategoryCreate = {
    categoryName: '',
    description: ''
  };

  ngOnInit(): void {
    console.log('Categories component initialized');
    this.loadCategories();
  }

  loadCategories(): void {
    console.log('Fetching categories from API...');

    this.categoryService.getCategories().subscribe({
      next: (data) => {
        console.log('Categories received:', data);

        this.categories = data;
        this.errorMessage = '';
        this.cdr.markForCheck();
      },
      error: (error) => {
        console.error('Initial category loading failed:', error);

        this.errorMessage =
          'Unable to load categories. Check API connection.';
        this.cdr.markForCheck();
      }
    });
  }

  saveCategory(): void {
    this.errorMessage = '';
    this.successMessage = '';

    if (this.editingId === null) {

      this.categoryService.addCategory(this.category).subscribe({
        next: () => {
          this.successMessage = 'Category added successfully!';
          this.resetForm();
          this.loadCategories();
        },
        error: (error) => {
          console.error('Category creation failed:', error);

          this.errorMessage =
            error.error?.message || 'Unable to add category.';
        }
      });

    } else {

      const updateData: CategoryUpdate = {
        categoryName: this.category.categoryName,
        description: this.category.description,
        isActive: true
      };

      this.categoryService.updateCategory(
        this.editingId,
        updateData
      ).subscribe({
        next: () => {
          this.successMessage = 'Category updated successfully!';
          this.resetForm();
          this.loadCategories();
        },
        error: (error) => {
          console.error('Category update failed:', error);

          this.errorMessage =
            error.error?.message || 'Unable to update category.';
        }
      });
    }
  }

  editCategory(category: Category): void {
    this.editingId = category.categoryId;

    this.category = {
      categoryName: category.categoryName,
      description: category.description
    };

    this.successMessage = '';
    this.errorMessage = '';
  }

  deleteCategory(id: number): void {
    if (!confirm('Are you sure you want to delete this category?')) {
      return;
    }

    this.categoryService.deleteCategory(id).subscribe({
      next: () => {
        this.successMessage = 'Category deleted successfully!';
        this.loadCategories();

        if (this.editingId === id) {
          this.resetForm();
        }
      },
      error: (error) => {
        console.error('Category deletion failed:', error);

        this.errorMessage =
          error.error?.message ||
          'Unable to delete category. Products may be associated with it.';
      }
    });
  }

  resetForm(): void {
    this.editingId = null;

    this.category = {
      categoryName: '',
      description: ''
    };
  }
}