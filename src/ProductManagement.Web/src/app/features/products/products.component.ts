import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { NotificationComponent } from '../../shared/components/notification.component';
import { AuthService } from '../../core/auth/auth.service';
import { Product } from './product.models';
import { ProductService } from './product.service';

@Component({
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, NotificationComponent, CurrencyPipe],
  templateUrl: './products.component.html',
  styleUrl: './products.component.scss'
})
export class ProductsComponent implements OnInit {
  private readonly productsApi = inject(ProductService);
  private readonly auth = inject(AuthService);
  private readonly fb = inject(FormBuilder);

  readonly products = signal<Product[]>([]);
  readonly loading = signal(true);
  readonly message = signal<string | null>(null);
  readonly error = signal<string | null>(null);
  readonly editingId = signal<string | null>(null);
  readonly formOpen = signal(false);
  readonly deletingProduct = signal<Product | null>(null);
  readonly session = this.auth.session;

  readonly totalUnits = computed(() => this.products().reduce((total, product) => total + product.stock, 0));
  readonly inventoryValue = computed(() => this.products().reduce((total, product) => total + product.price * product.stock, 0));

  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    description: [''],
    price: [0, [Validators.required, Validators.min(0.01)]],
    stock: [0, [Validators.required, Validators.min(0), Validators.pattern(/^\d+$/)]]
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.productsApi.getAll().subscribe({
      next: products => this.products.set(products),
      error: () => this.error.set('Unable to load the product catalog.'),
      complete: () => this.loading.set(false)
    });
  }

  openCreate(): void {
    this.editingId.set(null);
    this.formOpen.set(true);
    this.form.reset({ name: '', description: '', price: 0, stock: 0 });
    queueMicrotask(() => {
      const form = document.getElementById('product-form');
      if (typeof form?.scrollIntoView === 'function') {
        form.scrollIntoView({ behavior: 'smooth', block: 'start' });
      }
      document.getElementById('name')?.focus();
    });
  }

  openEdit(product: Product): void {
    this.editingId.set(product.id);
    this.formOpen.set(true);
    this.form.reset({
      name: product.name,
      description: product.description ?? '',
      price: product.price,
      stock: product.stock
    });
    queueMicrotask(() => {
      const form = document.getElementById('product-form');
      if (typeof form?.scrollIntoView === 'function') {
        form.scrollIntoView({ behavior: 'smooth', block: 'start' });
      }
      document.getElementById('name')?.focus();
    });
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    const request = {
      name: raw.name.trim(),
      description: raw.description.trim() || null,
      price: Number(raw.price),
      stock: Number(raw.stock)
    };

    const id = this.editingId();
    const operation = id
      ? this.productsApi.update(id, request)
      : this.productsApi.create(request);

    operation.subscribe({
      next: () => {
        this.message.set(id ? 'Product updated successfully.' : 'Product created successfully.');
        this.closeForm();
        this.load();
      },
      error: error => this.error.set(error.status === 400
        ? 'Please review the product information.'
        : 'The product could not be saved.')
    });
  }

  confirmDelete(product: Product): void {
    this.deletingProduct.set(product);
  }

  cancelDelete(): void {
    this.deletingProduct.set(null);
  }

  deleteConfirmed(): void {
    const product = this.deletingProduct();
    if (!product) return;

    this.productsApi.delete(product.id).subscribe({
      next: () => {
        this.deletingProduct.set(null);
        this.message.set('Product deleted successfully.');
        this.load();
      },
      error: () => {
        this.deletingProduct.set(null);
        this.error.set('The product could not be deleted.');
      }
    });
  }

  closeForm(): void {
    this.formOpen.set(false);
    this.editingId.set(null);
  }

  logout(): void {
    this.auth.logout();
  }
}
