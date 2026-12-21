interface Product {
  id: string
}
export interface ReceiptItem {
  id?: string;
  productName: string;
  productPrice?: number | string;
  product: Product;
}

