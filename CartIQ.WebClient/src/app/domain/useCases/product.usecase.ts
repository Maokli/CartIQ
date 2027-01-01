import { Product } from '@domain/models/receipt/receiptDetails';
import { Observable } from 'rxjs';

export abstract class ProductUseCase {
  /** pageIndex is 1-based. A list shorter than pageSize means there is nothing more. */
  abstract search(productName: string, pageIndex: number, pageSize: number): Observable<Product[]>;
  abstract assignToReceiptItem(receiptItemId: string, productId: string): Observable<void>;
}
