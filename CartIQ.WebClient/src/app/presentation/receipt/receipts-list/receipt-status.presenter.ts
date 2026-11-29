import { ReceiptStatus } from "@domain/services/receipts/receipt-status";

const CATEGORY_CLASSES: Record<string, string> = {
  groceries: 'bg-status-success text-status-success-foreground',
  health: 'bg-status-warning text-status-warning-foreground',
  mixed: 'bg-status-info text-status-info-foreground',
};

const DEFAULT_CATEGORY_CLASS = 'bg-secondary text-secondary-foreground';

/** Labels for both persisted file states and live processing stages. */
const STAGE_LABELS: Record<string, string> = {
  // FileState
  Uploaded: 'Uploaded',
  ReceiptCreated: 'Queued',
  OcrStarted: 'Reading receipt…',
  OcrCompleted: 'Text extracted',
  OcrError: 'Processing failed',
  Finished: 'Ready',
  // ReceiptProcessingStatus
  Pending: 'Queued',
  Uploading: 'Uploading…',
  OcrProcessing: 'Reading receipt…',
  Classifying: 'Categorizing items…',
  MatchingProducts: 'Matching products…',
  Completed: 'Ready',
  Failed: 'Processing failed',
};

export const READY_CLASS = CATEGORY_CLASSES['groceries'];

export function categoryClass(category: string): string {
  return CATEGORY_CLASSES[category?.toLowerCase()] ?? DEFAULT_CATEGORY_CLASS;
}

export function statusLabel(status: ReceiptStatus): string {
  switch (status.kind) {
    case 'error':
      return 'Processing failed';
    case 'done':
      return 'Ready';
    case 'processing':
      return status.message ?? STAGE_LABELS[status.stage] ?? 'Processing…';
  }
}
