
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ProductRepository } from '@domain/repositories/product.repository';
import { ProductUseCase } from '@domain/useCases/product.usecase';
import { Product } from '@domain/models/receipt/receiptDetails';
import { AssignProductCommand } from '@domain/models/products/assignProductCommand';

@Injectable()
export class ProductUseCaseImpl extends ProductUseCase {
  private readonly repository = inject(ProductRepository);

  search(productName: string, pageIndex: number, pageSize: number): Observable<Product[]> {
    return this.repository.search(productName, pageIndex, pageSize);
  }

  assignToReceiptItem(receiptItemId: string, productId: string): Observable<void> {
    const command: AssignProductCommand = {receiptItemId, productId}
    return this.repository.assignToReceiptItem(command);
  }
}
