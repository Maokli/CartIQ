import { Injectable } from '@angular/core';
import { ReceiptProcessingEvent } from '@domain/models/fileUpload/receiptProcessingEvent';
import { isTerminalStatus } from '@domain/models/fileUpload/receiptProcessingStatus';
import { FileUploadRepository } from '@domain/repositories/fileUpload.repository';
import { FileUploadUseCase } from '@domain/useCases/fileUpload.usecase';
import { Observable } from 'rxjs';
import { map, switchMap, takeWhile } from 'rxjs/operators';

@Injectable()
export class FileUploadUseCaseImpl extends FileUploadUseCase {
  constructor(private repo: FileUploadRepository) {
    super();
  }

  uploadReceipt(file: File): Observable<string> {
    return this.repo.uploadReceipt(file).pipe(
      map(res => {
        if (!res.resultItem) {
          throw new Error('Failed to upload receipt');
        }
        return res.resultItem;
      })
    );
  }

  trackReceiptProcessing(receiptId: string): Observable<ReceiptProcessingEvent> {
    return this.repo.subscribeToReceiptEvents(receiptId).pipe(
      takeWhile(event => !isTerminalStatus(event.status), true)
    );
  }

  uploadAndTrack(file: File): Observable<ReceiptProcessingEvent> {
    return this.uploadReceipt(file).pipe(
      switchMap(receiptId => this.trackReceiptProcessing(receiptId))
    );
  }
}
