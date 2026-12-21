import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { ProductRepository } from '@domain/repositories/product.repository';
import { Product } from '@domain/models/receipt/receiptDetails';
import { Result } from '@domain/base/result';
import { AssignProductCommand } from '@domain/models/products/assignProductCommand';


/** Turns an RFC 7807 ProblemDetails response into a plain Error with a readable message. */
const toError = (e: HttpErrorResponse) =>
  throwError(() => new Error(e.error?.detail ?? e.error?.title ?? 'Something went wrong. Please try again.'));

@Injectable()
export class ProductRepositoryImpl extends ProductRepository {
  private readonly http = inject(HttpClient);
  private readonly url = `/Products`;

  search(productName: string, pageIndex: number, pageSize: number): Observable<Product[]> {
    const params = new HttpParams()
      .set('productName', productName)
      .set('pageIndex', pageIndex)
      .set('pageSize', pageSize);

    return this.http.get<Result<Product[]>>(`${this.url}/Search`, { params }).pipe(
      map((res) => (res.resultItem ?? [])),
      catchError(toError),
    );
  }

  assignToReceiptItem(command: AssignProductCommand): Observable<void> {
    return this.http
      .patch<void>(`${this.url}/Assign`, command)
      .pipe(catchError(toError));
  }
}
