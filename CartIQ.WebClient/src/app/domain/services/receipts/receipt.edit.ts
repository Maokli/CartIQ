import { ReceiptItem } from '@domain/models/receipt/receiptItem';
import { UpdateReceiptCommand } from '@domain/models/receipt/updateReceiptCommand';

/** What the user edited, independent of any form library. */
export interface ReceiptDraftItem {
  id: string | null;
  productName: string;
  productPrice: number | string | null | undefined;
}

export interface ReceiptDraft {
  merchant: string;
  currency: string;
  items: ReceiptDraftItem[];
}

export function parsePrice(value: number | string | null | undefined): number | undefined {
  if (value === null || value === undefined || value === '') return undefined;
  const n = Number(value);
  return Number.isNaN(n) ? undefined : n;
}

export function calculateTotal(items: Pick<ReceiptDraftItem, 'productPrice'>[]): number {
  return items.reduce((sum, i) => sum + (parsePrice(i?.productPrice) ?? 0), 0);
}

function hasChanged(original: ReceiptItem, next: ReceiptItem): boolean {
  return (
    original.productName !== next.productName ||
    parsePrice(original.productPrice) !== next.productPrice
  );
}

/**
 * Diffs the edited draft against the persisted items.
 * A changed item is expressed as delete + add; removed rows are deleted; new rows are added.
 */
export function buildUpdateReceiptCommand(
  receiptId: string,
  original: ReceiptItem[],
  draft: ReceiptDraft,
): UpdateReceiptCommand {
  const originalById = new Map(original.filter((i) => i.id).map((i) => [i.id!, i]));
  const keptIds = new Set<string>();
  const itemsToAdd: ReceiptItem[] = [];
  const itemsToDelete: ReceiptItem[] = [];

  for (const item of draft.items) {
    const next: ReceiptItem = {
      productName: item.productName.trim(),
      productPrice: parsePrice(item.productPrice),
    };

    if (!item.id) {
      itemsToAdd.push(next);
      continue;
    }

    keptIds.add(item.id);
    const orig = originalById.get(item.id);
    if (orig && hasChanged(orig, next)) {
      itemsToDelete.push(orig);
      itemsToAdd.push(next);
    }
  }

  for (const orig of original) {
    if (orig.id && !keptIds.has(orig.id)) itemsToDelete.push(orig);
  }

  return {
    id: receiptId,
    merchant: draft.merchant.trim(),
    currency: draft.currency.trim().toUpperCase(),
    ...(itemsToAdd.length && { itemsToAdd }),
    ...(itemsToDelete.length && { itemsToDelete }),
  };
}
