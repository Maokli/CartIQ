import { DestroyRef, inject, Injectable, signal } from '@angular/core';
import { Subject, Subscription } from 'rxjs';
import { isFileSettled } from '@domain/models/receipt/fileState';
import { Receipt } from '@domain/models/receipt/receipt';
import { ReceiptProcessingEvent } from '@domain/models/fileUpload/receiptProcessingEvent';
import { FileUploadUseCase } from '@domain/useCases/fileUpload.usecase';

/** Owns the SSE subscriptions for receipts that are still being processed. */
@Injectable()
export class ReceiptProcessingTracker {
  private readonly fileUseCase = inject(FileUploadUseCase);
  private readonly subs = new Map<string, Subscription>();

  private readonly _events = signal<Record<string, ReceiptProcessingEvent>>({});
  /** Latest event per receipt id. */
  readonly events = this._events.asReadonly();

  /** Emits when server-side data changed and the list should reload. */
  readonly dataChanged$ = new Subject<void>();

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      this.subs.forEach((s) => s.unsubscribe());
      this.subs.clear();
      this.dataChanged$.complete();
    });
  }

  /** Make the tracked set equal to the unsettled receipts. */
  sync(receipts: Receipt[]): void {
    const pending = new Set(
      receipts.filter((r) => !isFileSettled(r.file.state)).map((r) => r.id),
    );

    for (const [id, sub] of this.subs) {
      if (!pending.has(id)) {
        sub.unsubscribe();
        this.subs.delete(id);
      }
    }

    this._events.update((events) =>
      Object.fromEntries(Object.entries(events).filter(([id]) => pending.has(id))),
    );

    pending.forEach((id) => this.track(id));
  }

  track(id: string): void {
    if (this.subs.has(id)) return;

    const sub = this.fileUseCase.trackReceiptProcessing(id).subscribe({
      next: (event) => {
        this._events.update((events) => ({ ...events, [id]: event }));
        // Data (merchant, totals, nutrients) is available once OCR is done
        if (event.status === 'OcrCompleted') this.dataChanged$.next();
      },
      // no reload here, avoids retry loops when the API is down
      error: () => this.subs.delete(id),
      complete: () => {
        this.subs.delete(id);
        this.dataChanged$.next();
      },
    });
    this.subs.set(id, sub);
  }
}
