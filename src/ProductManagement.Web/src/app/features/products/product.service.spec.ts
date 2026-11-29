import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { apiConfig } from '../../core/config/api.config';
import { ProductService } from './product.service';

describe('ProductService', () => {
  let service: ProductService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), ProductService] });
    service = TestBed.inject(ProductService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('creates a product against the trusted Products API', () => {
    const request = { name: 'Keyboard', description: null, price: 25, stock: 3 };

    service.create(request).subscribe();

    const call = http.expectOne(`${apiConfig.productsBaseUrl}/api/products`);
    expect(call.request.method).toBe('POST');
    call.flush({ id: 'id', ...request, createdAt: new Date().toISOString() });
  });
});
