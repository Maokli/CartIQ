import { Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule } from '@angular/forms';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { lucideCircleAlert, lucideImage, lucidePlus, lucideSearch, lucideTrash2 } from '@ng-icons/lucide';
import { BrnDialogRef, injectBrnDialogContext } from '@spartan-ng/brain/dialog';
import { HlmAlertImports } from '@spartan-ng/helm/alert';
import { HlmBadgeImports } from '@spartan-ng/helm/badge';
import { HlmButtonImports } from '@spartan-ng/helm/button';
import { HlmDialogImports } from '@spartan-ng/helm/dialog';
import { HlmEmptyImports } from '@spartan-ng/helm/empty';
import { HlmInputImports } from '@spartan-ng/helm/input';
import { HlmLabelImports } from '@spartan-ng/helm/label';
import { HlmSeparatorImports } from '@spartan-ng/helm/separator';
import { HlmSpinnerImports } from '@spartan-ng/helm/spinner';
import { HlmTypographyImports } from '@spartan-ng/helm/typography';
import { map } from 'rxjs';
import { createEditReceiptForm, createItemGroup, populateForm } from './edit-receipt.form';
import { EditReceiptStore } from 'app/application/receipts/edit-receipt.store';
import { calculateTotal } from '@domain/services/receipts/receipt.edit';
import { ReceiptUseCaseImpl } from '@data/receipt/useCases/receiptImplementation.usecase';
import { ReceiptUseCase } from '@domain/useCases/receipt.usecase';
import { ReceiptRepository } from '@domain/repositories/receipt.repository';
import { ReceiptRepositoryImpl } from '@data/receipt/repositories/receiptImplementation.repository';
import { HlmAspectRatioImports } from '@spartan-ng/helm/aspect-ratio';
import { NutrientBar } from '@presentation/shared/components/nutrient-bar/nutrient-bar';
import { ToNutrientsPipe } from '../product-picker/to-nutrients-pipe';
import { ProductPicker } from '../product-picker/product-picker';
import { Product } from '@domain/models/receipt/receiptDetails';

@Component({
  selector: 'app-edit-receipt-dialog',
  imports: [
    ReactiveFormsModule,
    NgIcon,
    ...HlmDialogImports,
    ...HlmButtonImports,
    ...HlmInputImports,
    ...HlmLabelImports,
    ...HlmAlertImports,
    ...HlmAspectRatioImports,
    ...HlmSpinnerImports,
    ...HlmSeparatorImports,
    ...HlmEmptyImports,
    ...HlmTypographyImports,
    ...HlmBadgeImports, // NEW
    NutrientBar, // NEW
    ToNutrientsPipe, // NEW
    ProductPicker,
],
  providers: [
    EditReceiptStore,
    { provide: ReceiptRepository, useClass: ReceiptRepositoryImpl },
    { provide: ReceiptUseCase, useClass: ReceiptUseCaseImpl },
    provideIcons({ lucideCircleAlert, lucideImage, lucidePlus, lucideSearch, lucideTrash2 }),
  ],
  templateUrl: './edit-receipt-dialog.html',
})
export class EditReceiptDialog {
  private readonly dialogRef = inject<BrnDialogRef<boolean>>(BrnDialogRef);
  private readonly context = injectBrnDialogContext<{ receiptId: string; fileName: string }>();

  protected readonly store = inject(EditReceiptStore);
  protected readonly form = createEditReceiptForm();

  /** Index of the row whose inline product search is open (one at a time). */
  protected readonly pickerIndex = signal<number | null>(null);

  private readonly draft = toSignal(
    this.form.valueChanges.pipe(map(() => this.form.getRawValue())),
    { initialValue: this.form.getRawValue() },
  );

  protected readonly total = computed(() => calculateTotal(this.draft().items));

  protected readonly unlinkedCount = computed(
    () => this.draft().items.filter((item) => !item.product).length,
  );

  protected get items() {
    return this.form.controls.items;
  }

  constructor() {
    // Fill the form once the receipt has loaded
    effect(() => {
      const details = this.store.details();
      if (details) {
        untracked(() => {
          populateForm(this.form, details);
          this.pickerIndex.set(null);
        });
      }
    });

    this.store.load(this.context.receiptId);
    this.store.loadImage(this.context.fileName);
  }

  protected addItem(): void {
    this.items.push(createItemGroup());
    this.pickerIndex.set(this.items.length - 1); // open the search straight away
  }

  protected removeItem(index: number): void {
    this.items.removeAt(index);
    this.pickerIndex.set(null); // indexes shift after removal
  }

  protected togglePicker(index: number): void {
    this.pickerIndex.update((current) => (current === index ? null : index));
  }

  protected assignProduct(index: number, product: Product): void {
    const control = this.items.at(index).controls.product;
    control.setValue(product);
    control.markAsDirty();
    this.pickerIndex.set(null);
  }

  protected save(): void {
    if (this.form.invalid || this.store.saving()) {
      this.form.markAllAsTouched();
      return;
    }

    // The list refreshes when the dialog closes with true
    this.store.save(this.context.receiptId, this.form.getRawValue(), () => this.dialogRef.close(true));
  }

  protected cancel(): void {
    this.dialogRef.close(false);
  }
}
