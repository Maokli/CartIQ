import { ReceiptProcessingEvent } from '@domain/models/fileUpload/receiptProcessingEvent';
import { Observable } from 'rxjs';

export abstract class FileUploadUseCase {
  abstract uploadReceipt(file: File): Observable<string>;

  abstract trackReceiptProcessing(receiptId: string): Observable<ReceiptProcessingEvent>;

  abstract uploadAndTrack(file: File): Observable<ReceiptProcessingEvent>;
}
