import { Routes } from '@angular/router';
import { ReceiptRepository } from '@domain/repositories/receipt.repository';
import { ReceiptUseCase } from '@domain/useCases/receipt.usecase';
import { ReceiptRepositoryImpl } from '@data/receipt/repositories/receiptImplementation.repository';
import { ReceiptUseCaseImpl } from '@data/receipt/useCases/receiptImplementation.usecase';
import { ReceiptsPage } from './receipts-page/receipts-page';
import { API_BASE_URL } from '@data/config/api-base-url.token';
import { FileUploadRepositoryImpl } from '@data/fileUpload/repositories/fileUpload.repository.impl';
import { FileUploadUseCaseImpl } from '@data/fileUpload/useCases/fileUpload.usecase.impl';
import { FileUploadRepository } from '@domain/repositories/fileUpload.repository';
import { FileUploadUseCase } from '@domain/useCases/fileUpload.usecase';
import { environment } from 'environments/environment';

export const receiptRoutes: Routes = [
  {
    path: '',
    component: ReceiptsPage,
    providers: [
      { provide: ReceiptRepository, useClass: ReceiptRepositoryImpl },
      { provide: ReceiptUseCase, useClass: ReceiptUseCaseImpl },
      { provide: API_BASE_URL, useValue: environment.apiUrl },
      { provide: FileUploadRepository, useClass: FileUploadRepositoryImpl },
      { provide: FileUploadUseCase, useClass: FileUploadUseCaseImpl },
    ],
  },
];
