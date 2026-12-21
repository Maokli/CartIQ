import { ReceiptItem } from "@domain/models/receipt/receiptItem";
import { UpdateReceiptCommand } from "@domain/models/receipt/updateReceiptCommand";

interface DraftItem {
  id: string | null;
  productName: string;
  productPrice: number | string;
  product: { id: string } | null;
}

export interface ReceiptDraft {
  merchant: string;
  currency: string;
  items: DraftItem[];
}

/** Minimal shape needed from the loaded receipt's items. */
interface LoadedItem {
  id?: string;
  productName: string;
  productPrice?: number | string;
  product?: { id: string } | null;
}

export function calculateTotal(items: { productPrice: number | string }[]): number {
  return items.reduce((sum, i) => sum + (Number(i.productPrice) || 0), 0);
}

const price = (v: number | string | undefined) => Number(v) || 0;

function toCommandItem(d: DraftItem): ReceiptItem {
  if (!d.product) throw new Error('Every item needs a product before saving.');
  return {
    id: d.id ?? undefined,
    productName: d.productName.trim(),
    productPrice: price(d.productPrice),
    product: { id: d.product.id },
  };
}

export function buildUpdateReceiptCommand(
  receiptId: string,
  original: LoadedItem[],
  draft: ReceiptDraft,
): UpdateReceiptCommand {
  const originalById = new Map(original.filter((o) => o.id).map((o) => [o.id!, o]));
  const draftIds = new Set(draft.items.map((d) => d.id).filter((id): id is string => !!id));

  const itemsToAdd = draft.items.filter((d) => !d.id).map(toCommandItem);

  const itemsToUpdate = draft.items
    .filter((d) => {
      const o = d.id ? originalById.get(d.id) : undefined;
      return (
        !!o &&
        (o.productName !== d.productName.trim() ||
          price(o.productPrice) !== price(d.productPrice) ||
          (o.product?.id ?? null) !== (d.product?.id ?? null)) // reassignment = update
      );
    })
    .map(toCommandItem);

  const itemsToDelete = original
    .filter((o) => o.id && !draftIds.has(o.id))
    .map((o) => ({ id: o.id, productName: o.productName, productPrice: o.productPrice, product: { id: o.product!.id } }) as ReceiptItem);

  return {
    id: receiptId,
    merchant: draft.merchant.trim(),
    currency: draft.currency.trim().toUpperCase(),
    itemsToAdd,
    itemsToUpdate,
    itemsToDelete,
  };
}
