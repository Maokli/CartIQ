import { DestroyRef, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { toast } from '@spartan-ng/brain/sonner';
import { finalize } from 'rxjs';
import { ReceiptDetails } from '@domain/models/receipt/receiptDetails'; // adjust to your details type
import { ReceiptUseCase } from '@domain/useCases/receipt.usecase';
import { buildUpdateReceiptCommand, ReceiptDraft } from '@domain/services/receipts/receipt.edit';

/** Load/save state for the edit-receipt dialog. The form itself stays in the component. */
@Injectable()
export class EditReceiptStore {
  private readonly receiptUseCase = inject(ReceiptUseCase);
  private readonly destroyRef = inject(DestroyRef);

  /** Receipt as loaded from the API; also the baseline for the save diff. */
  readonly details = signal<ReceiptDetails | null>(null);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);

  /** Object URL of the receipt image. Owned by this store, revoked on replace and on destroy. */
  readonly imageUrl = signal<string | null>(null);
  readonly imageLoading = signal(false);
  readonly imageError = signal(false);

  constructor() {
    this.destroyRef.onDestroy(() => this.revokeImageUrl());
  }

  load(receiptId: string): void {
    this.loading.set(true);

    this.receiptUseCase
      .getReceiptDetails(receiptId)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (details) => {
          if (!details) {
            this.error.set('Receipt not found.');
            return;
          }
          this.details.set(details);
        },
        error: () => this.error.set('Could not load the receipt.'),
      });
  }

  loadImage(fileName: string): void {
    this.imageLoading.set(true);
    this.imageError.set(false);

    this.receiptUseCase
      .getReceiptImage(fileName)
      .pipe(
        finalize(() => this.imageLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (blob) => {
          this.revokeImageUrl();
          this.imageUrl.set(URL.createObjectURL(blob));
        },
        error: () => {
          this.revokeImageUrl();
          this.imageError.set(true);
        },
      });
  }

  save(receiptId: string, draft: ReceiptDraft, onSaved: () => void): void {
    if (this.saving()) return;

    const command = buildUpdateReceiptCommand(receiptId, this.details()?.items ?? [], draft);

    this.saving.set(true);

    this.receiptUseCase
      .updateReceipt(command)
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          // Toasts are global, so this one stays visible after the dialog closes
          toast.success('Receipt updated', {
            description: draft.merchant.trim() || undefined,
          });
          onSaved();
        },
        error: (err) =>
          toast.error('Could not save the receipt', {
            description: err?.message ?? 'Please try again.',
          }),
      });
  }

  private revokeImageUrl(): void {
    const url = this.imageUrl();
    if (url) URL.revokeObjectURL(url);
    this.imageUrl.set(null);
  }
}
