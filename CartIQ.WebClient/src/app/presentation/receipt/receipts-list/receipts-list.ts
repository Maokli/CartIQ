import { DatePipe, DecimalPipe, SlicePipe, UpperCasePipe } from '@angular/common';
import { Component, inject, Injector } from '@angular/core';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { lucideChevronRight, lucideReceipt } from '@ng-icons/lucide';
import { HlmAvatarImports } from '@spartan-ng/helm/avatar';
import { HlmBadgeImports } from '@spartan-ng/helm/badge';
import { HlmButtonImports } from '@spartan-ng/helm/button';
import { HlmDialogService } from '@spartan-ng/helm/dialog';
import { HlmEmptyImports } from '@spartan-ng/helm/empty';
import { HlmItemImports } from '@spartan-ng/helm/item';
import { HlmNumberedPagination } from '@spartan-ng/helm/pagination';
import { HlmProgressImports } from '@spartan-ng/helm/progress';
import { HlmSeparatorImports } from '@spartan-ng/helm/separator';
import { HlmSpinnerImports } from '@spartan-ng/helm/spinner';
import { HlmTableImports } from '@spartan-ng/helm/table';
import { HlmTypographyImports } from '@spartan-ng/helm/typography';
import { take } from 'rxjs';
import { UploadedReceipt } from '@domain/models/fileUpload/uploadedReceipt';
import { NutrientBar } from '@presentation/shared/components/nutrient-bar/nutrient-bar';
import { EditReceiptDialog } from '../edit-receipt-dialog/edit-receipt-dialog';
import { READY_CLASS, categoryClass, statusLabel } from './receipt-status.presenter';
import { ReceiptProcessingTracker } from 'app/application/receipts/receipt-progress.tracker';
import { ReceiptRow, ReceiptsListStore } from 'app/application/receipts/receipt-list.store';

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
  providers: [
    ReceiptProcessingTracker,
    ReceiptsListStore,
    provideIcons({ lucideChevronRight, lucideReceipt }),
  ],
  templateUrl: './receipts-list.html',
})
export class ReceiptsList {
  protected readonly store = inject(ReceiptsListStore);
  private readonly dialogService = inject(HlmDialogService);
  private readonly injector = inject(Injector);

  protected readonly displayedColumns = [
    'merchant',
    'category',
    'items',
    'nutrients',
    'status',
    'totalAmount',
    'actions',
  ] as const;

  protected readonly readyClass = READY_CLASS;
  protected readonly categoryClass = categoryClass;
  protected readonly statusLabel = statusLabel;


  protected openDetails(row: ReceiptRow): void {
    if (row.status.kind !== 'done') return;

    const ref = this.dialogService.open(EditReceiptDialog, {
      contentClass: 'sm:max-w-3xl',
      closeOnOutsidePointerEvents: false,
      context: { receiptId: row.receipt.id, fileName: row.receipt.file.fileName }
    });

    ref.closed$.pipe(take(1)).subscribe((saved) => {
      if (saved === true) this.store.refresh(); // silent reload of the current page
    });
  }

  /** Called by the page after a successful upload. No API call. */
  addPending(upload: UploadedReceipt): void {
    this.store.addUpload(upload);
  }
}
