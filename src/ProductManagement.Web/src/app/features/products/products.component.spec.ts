import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { beforeEach, describe, expect, it } from 'vitest';
import { ProductsComponent } from './products.component';

describe('ProductsComponent catalog controls', () => {
  let fixture: ComponentFixture<ProductsComponent>;
  let component: ProductsComponent;

  beforeEach(async () => {
    localStorage.clear();
    localStorage.setItem('product-management.session', JSON.stringify({
      accessToken: 'test-token',
      expiresAt: new Date(Date.now() + 60_000).toISOString(),
      userId: '00000000-0000-0000-0000-000000000001',
      name: 'Test User',
      email: 'test@example.com'
    }));

    await TestBed.configureTestingModule({
      imports: [ProductsComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])]
    }).compileComponents();

    fixture = TestBed.createComponent(ProductsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('opens the create form when New product is activated', () => {
    const button = fixture.nativeElement.querySelector('.page-heading button') as HTMLButtonElement;

    expect(component.formOpen()).toBe(false);
    button.click();
    fixture.detectChanges();

    expect(component.formOpen()).toBe(true);
    expect(component.editingId()).toBeNull();
    expect(fixture.nativeElement.querySelector('#product-form')).not.toBeNull();
  });

  it('does not render a Create product button in the empty state', () => {
    component.loading.set(false);
    component.products.set([]);
    fixture.detectChanges();

    const emptyState = fixture.nativeElement.querySelector('.empty-state') as HTMLElement;
    expect(emptyState.querySelector('button')).toBeNull();
    expect(emptyState.querySelector('.empty-icon svg')).not.toBeNull();
  });

  it('closes the form after closeForm is requested', () => {
    component.openCreate();
    expect(component.formOpen()).toBe(true);

    component.closeForm();

    expect(component.formOpen()).toBe(false);
    expect(component.editingId()).toBeNull();
  });

  it('opens Edit on the first click and loads the selected product', () => {
    const product = {
      id: '00000000-0000-0000-0000-000000000123',
      name: 'Keyboard',
      description: 'Mechanical',
      price: 25,
      stock: 4,
      createdAt: new Date().toISOString()
    };

    component.loading.set(false);
    component.products.set([product]);
    fixture.detectChanges();

    const editButton = Array.from(fixture.nativeElement.querySelectorAll('button') as HTMLButtonElement[])
      .find(button => button.textContent?.trim() === 'Edit');
    expect(editButton).toBeDefined();
    editButton?.click();
    fixture.detectChanges();

    expect(component.formOpen()).toBe(true);
    expect(component.editingId()).toBe(product.id);
    expect(component.form.controls.name.value).toBe(product.name);
    expect(fixture.nativeElement.querySelector('#product-form')).not.toBeNull();
  });
});
