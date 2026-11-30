import { ReceiptProcessingEvent } from '@domain/models/fileUpload/receiptProcessingEvent';
import { UploadFileResult } from '@domain/models/fileUpload/types';
import { Observable } from 'rxjs';

export abstract class FileUploadRepository {
  abstract uploadReceipt(file: File): Observable<UploadFileResult>;

  abstract subscribeToReceiptEvents(receiptId: string): Observable<ReceiptProcessingEvent>;
}
