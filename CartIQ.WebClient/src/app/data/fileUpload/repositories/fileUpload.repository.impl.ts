import { Inject, Injectable, NgZone } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '@data/config/api-base-url.token';
import { ReceiptProcessingEvent } from '@domain/models/fileUpload/receiptProcessingEvent';
import { UploadFileResult } from '@domain/models/fileUpload/types';
import { FileUploadRepository } from '@domain/repositories/fileUpload.repository';

interface ReceiptProcessingEventDto extends Omit<ReceiptProcessingEvent, 'occurredAt'> {
  occurredAt: string;
}

@Injectable()
export class FileUploadRepositoryImpl extends FileUploadRepository {
  private readonly filesEndpoint = '/Files';
  private readonly sseEvent = 'receipt-processing';

  constructor(
    private http: HttpClient,
    private zone: NgZone,
    @Inject(API_BASE_URL) private apiBaseUrl: string
  ) {
    super();
  }

  uploadReceipt(file: File): Observable<UploadFileResult> {
    const formData = new FormData();
    formData.append('file', file, file.name);

    return this.http.post<UploadFileResult>(`${this.filesEndpoint}/Upload`, formData);
  }

  subscribeToReceiptEvents(receiptId: string): Observable<ReceiptProcessingEvent> {
    const url = `${this.apiBaseUrl}/realtime/receipts/${receiptId}`;

    return new Observable<ReceiptProcessingEvent>(subscriber => {
      const source = new EventSource(url);
      const onEvent = (e: MessageEvent<string>) => {
        this.zone.run(() => {
          try {
            const dto = JSON.parse(e.data) as ReceiptProcessingEventDto;
            subscriber.next({ ...dto, occurredAt: new Date(dto.occurredAt) });
          } catch (err) {
            subscriber.error(err);
          }
        });
      };

      const onError = () => {
        if (source.readyState === EventSource.CLOSED) {
          this.zone.run(() => subscriber.error(new Error('Receipt event stream closed')));
        }
      };

      source.addEventListener(this.sseEvent, onEvent as EventListener);
      source.addEventListener('error', onError);

      return () => {
        source.removeEventListener(this.sseEvent, onEvent as EventListener);
        source.removeEventListener('error', onError);
        source.close();
      };
    });
  }
}
