import { DatePipe, DecimalPipe, SlicePipe, UpperCasePipe } from '@angular/common';
import { Component, DestroyRef, effect, signal } from '@angular/core';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { lucideChevronRight, lucideReceipt } from '@ng-icons/lucide';
import { HlmAvatarImports } from '@spartan-ng/helm/avatar';
import { HlmBadgeImports } from '@spartan-ng/helm/badge';
import { HlmButtonImports } from '@spartan-ng/helm/button';
import { HlmEmptyImports } from '@spartan-ng/helm/empty';
import { HlmItemImports } from '@spartan-ng/helm/item';
import { HlmNumberedPagination } from '@spartan-ng/helm/pagination';
import { HlmProgressImports } from '@spartan-ng/helm/progress';
import { HlmSeparatorImports } from '@spartan-ng/helm/separator';
import { HlmSpinnerImports } from '@spartan-ng/helm/spinner';
import { HlmTableImports } from '@spartan-ng/helm/table';
import { HlmTypographyImports } from '@spartan-ng/helm/typography';
import { catchError, finalize, of, Subscription } from 'rxjs';
import { DEFAULT_PAGE_SIZE } from '@domain/base/constants';
import { PaginationResult } from '@domain/base/paginationResult';
import { FileState, isFileSettled } from '@domain/models/receipt/fileState';
import { ReceiptProcessingEvent } from '@domain/models/fileUpload/receiptProcessingEvent';
import { ReceiptProcessingStatus } from '@domain/models/fileUpload/receiptProcessingStatus';
import { Receipt } from '@domain/models/receipt/receipt';
import { FileUploadUseCase } from '@domain/useCases/fileUpload.usecase';
import { ReceiptUseCase } from '@domain/useCases/receipt.usecase';
import { NutrientBar } from '@presentation/shared/components/nutrient-bar/nutrient-bar';
import { UploadedReceipt } from '@domain/models/fileUpload/uploadedReceipt';

const CATEGORY_CLASSES: Record<string, string> = {
  groceries: 'bg-status-success text-status-success-foreground',
  health: 'bg-status-warning text-status-warning-foreground',
  mixed: 'bg-status-info text-status-info-foreground',
};

const FILE_STATE_LABELS: Record<FileState, string> = {
  Uploaded: 'Uploaded',
  ReceiptCreated: 'Queued',
  OcrStarted: 'Reading receipt…',
  OcrCompleted: 'Text extracted',
  OcrError: 'Processing failed',
  Finished: 'Ready',
};

const EVENT_LABELS: Record<ReceiptProcessingStatus, string> = {
  Pending: 'Queued',
  Uploading: 'Uploading…',
  OcrProcessing: 'Reading receipt…',
  OcrCompleted: 'Text extracted',
  Classifying: 'Categorizing items…',
  MatchingProducts: 'Matching products…',
  Completed: 'Ready',
  Failed: 'Processing failed',
};

interface RowStatus {
  kind: 'processing' | 'error' | 'done';
  label: string;
  progress: number | null;
}

@Component({
  selector: 'app-receipts-list',
  imports: [
    DatePipe,
    DecimalPipe,
    SlicePipe,
    UpperCasePipe,
    NgIcon,
    ...HlmTableImports,
    ...HlmBadgeImports,
    ...HlmButtonImports,
    ...HlmSpinnerImports,
    ...HlmEmptyImports,
    ...HlmAvatarImports,
    ...HlmItemImports,
    ...HlmProgressImports,
    ...HlmSeparatorImports,
    ...HlmTypographyImports,
    HlmNumberedPagination,
    NutrientBar,
  ],
  providers: [provideIcons({ lucideChevronRight, lucideReceipt })],
  templateUrl: './receipts-list.html',
})
export class ReceiptsList {
  displayedColumns = ['merchant', 'category', 'items', 'nutrients', 'status', 'totalAmount', 'actions'];

  receipts = signal<Receipt[]>([]);
  itemsCount = signal(0);
  loading = signal(false);

  currentPage = signal(1);
  itemsPerPage = signal(DEFAULT_PAGE_SIZE);

  /** Latest SSE event per receipt id. */
  private liveEvents = signal<Record<string, ReceiptProcessingEvent>>({});
  /** Active SSE subscriptions per receipt id. */
  private tracking = new Map<string, Subscription>();
  private requestId = 0;

  /** Receipts added locally after upload that the API may not return yet. */
  private localPending = new Map<string, Receipt>();

  constructor(
    private receiptUseCase: ReceiptUseCase,
    private fileUseCase: FileUploadUseCase,
    destroyRef: DestroyRef,
  ) {
    effect(() => {
      const pageIndex = this.currentPage() - 1;
      const pageSize = this.itemsPerPage();
      this.loadReceipts(pageIndex, pageSize);
    });

    destroyRef.onDestroy(() => this.tracking.forEach((s) => s.unsubscribe()));
  }

  categoryClass(category: string): string {
    return CATEGORY_CLASSES[category?.toLowerCase()] ?? 'bg-secondary text-secondary-foreground';
  }

  readyClass = CATEGORY_CLASSES['groceries'];

  status(row: Receipt): RowStatus {
    const state = row.file.state;
    const live = this.liveEvents()[row.id];

    if (state === 'OcrError' || live?.status === 'Failed') {
      return { kind: 'error', label: FILE_STATE_LABELS.OcrError, progress: null };
    }
    if (isFileSettled(state)) {
      return { kind: 'done', label: 'Ready', progress: null };
    }
    if (live) {
      return {
        kind: 'processing',
        label: live.message ?? EVENT_LABELS[live.status],
        progress: live.progress,
      };
    }
    return { kind: 'processing', label: FILE_STATE_LABELS[state], progress: null };
  }

  private loadReceipts(pageIndex: number, pageSize: number, silent = false) {
    const requestId = ++this.requestId;
    if (!silent) this.loading.set(true);

    this.receiptUseCase
      .getReceipts(pageIndex, pageSize)
      .pipe(
        catchError(() => of(null)),
        finalize(() => {
          if (!silent && requestId === this.requestId) this.loading.set(false);
        }),
      )
      .subscribe((res: PaginationResult<Receipt> | null) => {
        if (requestId !== this.requestId) return; // stale response

        if (!res) {
          if (!silent) {
            this.receipts.set([]);
            this.itemsCount.set(0);
            this.syncTracking([]);
          }
          return; // a failed background refresh keeps what's on screen
        }

        const apiRows = res.items ?? [];

        // Once the API returns a receipt, it is the source of truth: drop the local placeholder.
        for (const row of apiRows) this.localPending.delete(row.id);

        // Placeholders the API doesn't have yet stay on top of page 1.
        const placeholders = pageIndex === 0 ? [...this.localPending.values()] : [];
        const rows = [...placeholders, ...apiRows].slice(0, pageSize);

        this.receipts.set(rows);
        this.itemsCount.set((res.itemsCount ?? 0) + placeholders.length);
        this.syncTracking(rows);
      });
  }

  /** Subscribe for unsettled rows, drop subscriptions for rows that settled or left the page. */
  private syncTracking(rows: Receipt[]) {
    const pending = new Set(rows.filter((r) => !isFileSettled(r.file.state)).map((r) => r.id));

    for (const [id, sub] of this.tracking) {
      if (!pending.has(id)) {
        sub.unsubscribe();
        this.tracking.delete(id);
      }
    }

    this.liveEvents.update((events) =>
      Object.fromEntries(Object.entries(events).filter(([id]) => pending.has(id))),
    );

    for (const id of pending) {
      if (!this.tracking.has(id)) this.track(id);
    }
  }

  private track(id: string) {
    const sub = this.fileUseCase.trackReceiptProcessing(id).subscribe({
      next: (event) => {
        this.liveEvents.update((events) => ({ ...events, [id]: event }));
        // Data (merchant, totals, nutrients) is available once OCR is done
        console.log(event);
        if (event.status === 'OcrCompleted') this.refresh();
      },
      error: () => this.tracking.delete(id), // no refresh here, avoids retry loops when the API is down
      complete: () => {
        this.tracking.delete(id);
        this.refresh();
      },
    });
    this.tracking.set(id, sub);
  }

  private refresh() {
    this.loadReceipts(this.currentPage() - 1, this.itemsPerPage(), true);
  }

  /** Called by the page after a successful upload. No API call. */
  addPending(upload: UploadedReceipt) {
    const placeholder: Receipt = {
      id: upload.id,
      created: new Date().toISOString() as any, // match your Receipt.created type (Date or string)
      merchant: {
        backgroundColor: "",
        color: "",
        name: ""
      },
      currency: '',
      totalAmount: 0,
      nutrients: {
        protein: 0,
        carbs: 0,
        fat: 0,
        kcal: 0
      },
      category: '',
      topItems: [],
      itemsCount: 0,
      file: { contentType: upload.contentType, fileName: upload.fileName, state: 'Uploaded' },
    };

    this.localPending.set(upload.id, placeholder);

    if (this.currentPage() !== 1) {
      // The page effect reloads page 1, and loadReceipts merges the placeholder in.
      this.currentPage.set(1);
      return;
    }

    this.receipts.update((rows) =>
      [placeholder, ...rows.filter((r) => r.id !== upload.id)].slice(0, this.itemsPerPage()),
    );
    this.itemsCount.update((n) => n + 1);
    this.track(upload.id);
  }
}
