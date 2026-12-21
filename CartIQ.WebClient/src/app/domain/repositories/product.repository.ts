import { AssignProductCommand } from '@domain/models/products/assignProductCommand';
import { Product } from '@domain/models/receipt/receiptDetails';
import { Observable } from 'rxjs';

export abstract class ProductRepository {
  abstract search(productName: string, pageIndex: number, pageSize: number): Observable<Product[]>;
  abstract assignToReceiptItem(command: AssignProductCommand): Observable<void>;
}
