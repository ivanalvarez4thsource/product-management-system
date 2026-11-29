export interface Product {
  id: string;
  name: string;
  description: string | null;
  price: number;
  stock: number;
  createdAt: string;
}

export interface ProductRequest {
  name: string;
  description: string | null;
  price: number;
  stock: number;
}
