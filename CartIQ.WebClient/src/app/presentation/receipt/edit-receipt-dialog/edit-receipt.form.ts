import { FormArray, FormControl, FormGroup, Validators } from '@angular/forms';

import { Product, ReceiptDetails } from '@domain/models/receipt/receiptDetails'; // adjust to your details type
import { ReceiptItem } from '@domain/models/receipt/receiptDetails';

export type ItemGroup = ReturnType<typeof createItemGroup>

export function createItemGroup(item?: ReceiptItem) {
  return new FormGroup({
    id: new FormControl<string | null>(item?.id ?? null),
    productName: new FormControl(item?.productName ?? '', { nonNullable: true, validators: [Validators.required] }),
    productPrice: new FormControl<number | string>(item?.productPrice ?? '', { nonNullable: true }),
    // Required: the form is invalid until every item has a product.
    product: new FormControl<Product | null>(item?.product ?? null, { validators: [Validators.required] }),
  });
}

export function createEditReceiptForm() {
  return new FormGroup({
    merchant: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    currency: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(3)],
    }),
    items: new FormArray<ItemGroup>([]),
  });
}

export type EditReceiptForm = ReturnType<typeof createEditReceiptForm>;

export function populateForm(form: EditReceiptForm, details: ReceiptDetails): void {
  form.patchValue({
    merchant: details.merchant ?? '',
    currency: details.currency ?? '',
  });
  form.controls.items.clear();
  (details.items ?? []).forEach((item) => form.controls.items.push(createItemGroup(item)));
}
