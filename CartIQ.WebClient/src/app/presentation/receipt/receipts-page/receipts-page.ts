import { Component, inject, viewChild } from '@angular/core';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { lucidePlus } from '@ng-icons/lucide';
import { HlmButtonImports } from '@spartan-ng/helm/button';
import { HlmCardImports } from '@spartan-ng/helm/card';
import { HlmDialogService } from '@spartan-ng/helm/dialog';
import { HlmSeparatorImports } from '@spartan-ng/helm/separator';
import { HlmTypographyImports } from '@spartan-ng/helm/typography';
import { take } from 'rxjs';
import { ReceiptsList } from '../receipts-list/receipts-list';
import { AddReceiptDialog } from '../add-receipt-dialog/add-receipt-dialog';
import { UploadedReceipt } from '@domain/models/fileUpload/uploadedReceipt';

@Component({
  selector: 'app-receipts-page',
  imports: [
    NgIcon,
    ...HlmButtonImports,
    ...HlmCardImports,
    ...HlmSeparatorImports,
    ...HlmTypographyImports,
    ReceiptsList,
  ],
  providers: [provideIcons({ lucidePlus })],
  templateUrl: './receipts-page.html',
})
export class ReceiptsPage {
  private readonly dialogService = inject(HlmDialogService);
  private readonly list = viewChild.required(ReceiptsList);

  openAddReceiptModal() {
    const ref = this.dialogService.open(AddReceiptDialog, {
      contentClass: 'sm:max-w-md',
      closeOnOutsidePointerEvents: false, // avoid dismissing mid-upload
    });

    ref.closed$.pipe(take(1)).subscribe((result) => {
      const uploaded = result as UploadedReceipt | null | undefined;
      if (uploaded) this.list().addPending(uploaded);
    });
  }
}
