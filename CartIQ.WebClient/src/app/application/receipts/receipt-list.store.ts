import { computed, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { catchError, map, merge, of, Subject, switchMap, tap } from 'rxjs';
import { DEFAULT_PAGE_SIZE } from '@domain/base/constants';
import { PaginationResult } from '@domain/base/paginationResult';
import { Receipt } from '@domain/models/receipt/receipt';
import { UploadedReceipt } from '@domain/models/fileUpload/uploadedReceipt';
import { ReceiptUseCase } from '@domain/useCases/receipt.usecase';
import { ReceiptStatus, resolveReceiptStatus } from '@domain/services/receipts/receipt-status';
import { ReceiptProcessingTracker } from './receipt-progress.tracker';
import { createPendingReceipt } from '@domain/services/receipts/pending-receipt';

export interface ReceiptRow {
  receipt: Receipt;
  status: ReceiptStatus;
}

/** View state for the receipts list: paging, loading, placeholders and live status. */
@Injectable()
export class ReceiptsListStore {
  private readonly receiptUseCase = inject(ReceiptUseCase);
  private readonly tracker = inject(ReceiptProcessingTracker);

  readonly page = signal(1);
  readonly pageSize = signal(DEFAULT_PAGE_SIZE);
  readonly loading = signal(false);

  private readonly apiResult = signal<PaginationResult<Receipt> | null>(null);
  /** Placeholders created by uploads in this session. */
  private readonly uploads = signal<Receipt[]>([]);
  /** Manual reloads. Always silent. */
  private readonly reload$ = new Subject<void>();

  /** Uploads the API doesn't return yet; they stay on top of page 1. */
  private readonly placeholders = computed(() => {
    if (this.page() !== 1) return [];
    const known = new Set((this.apiResult()?.items ?? []).map((r) => r.id));
    return this.uploads().filter((r) => !known.has(r.id));
  });

  readonly receipts = computed(() =>
    [...this.placeholders(), ...(this.apiResult()?.items ?? [])].slice(0, this.pageSize()),
  );

  readonly itemsCount = computed(
    () => (this.apiResult()?.itemsCount ?? 0) + this.placeholders().length,
  );

  readonly rows = computed<ReceiptRow[]>(() => {
    const events = this.tracker.events();
    return this.receipts().map((receipt) => ({
      receipt,
      status: resolveReceiptStatus(receipt, events[receipt.id]),
    }));
  });

  private readonly query = computed(() => ({ page: this.page(), pageSize: this.pageSize() }));

  constructor() {
    merge(
      // page / size change: visible loading state
      toObservable(this.query).pipe(map(() => false)),
      // manual or SSE-driven reload: silent
      this.reload$.pipe(map(() => true)),
      this.tracker.dataChanged$.pipe(map(() => true)),
    )
      .pipe(
        tap((silent) => {
          if (!silent) this.loading.set(true);
        }),
        // switchMap drops stale responses
        switchMap((silent) =>
          this.receiptUseCase.getReceipts(this.page() - 1, this.pageSize()).pipe(
            catchError(() => of(null)),
            map((res) => ({ res, silent })),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe(({ res, silent }) => this.applyResult(res, silent));
  }

  refresh(): void {
    this.reload$.next();
  }

  addUpload(upload: UploadedReceipt): void {
    const placeholder = createPendingReceipt(upload);
    this.uploads.update((list) => [placeholder, ...list.filter((r) => r.id !== upload.id)]);

    if (this.page() !== 1) {
      // page change triggers a reload; placeholders are merged in once page 1 is shown
      this.page.set(1);
      return;
    }
    this.tracker.track(upload.id);
  }

  private applyResult(res: PaginationResult<Receipt> | null, silent: boolean): void {
    this.loading.set(false);

    if (res) {
      this.apiResult.set(res);
      // once the API returns a receipt, it is the source of truth
      const known = new Set((res.items ?? []).map((r) => r.id));
      this.uploads.update((list) => list.filter((r) => !known.has(r.id)));
    } else if (!silent) {
      this.apiResult.set(null);
    }
    // a failed background refresh keeps what's on screen

    this.tracker.sync(this.receipts());
  }
}
