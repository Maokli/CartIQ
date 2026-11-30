import { FileState, isFileSettled } from '@domain/models/receipt/fileState';
import { Receipt } from '@domain/models/receipt/receipt';
import { ReceiptProcessingEvent } from '@domain/models/fileUpload/receiptProcessingEvent';
import { ReceiptProcessingStatus } from '@domain/models/fileUpload/receiptProcessingStatus';

export type ReceiptStatus =
  | {
      kind: 'processing';
      stage: ReceiptProcessingStatus | FileState;
      progress: number | null;
      message?: string;
    }
  | { kind: 'error' }
  | { kind: 'done' };

/**
 * Business rule: failed beats settled, settled beats live progress,
 * live progress beats the persisted file state.
 */
export function resolveReceiptStatus(
  receipt: Receipt,
  live?: ReceiptProcessingEvent,
): ReceiptStatus {
  const state = receipt.file.state;

  if (state === 'OcrError' || live?.status === 'Failed') return { kind: 'error' };
  if (isFileSettled(state)) return { kind: 'done' };
  if (live) {
    return {
      kind: 'processing',
      stage: live.status,
      progress: live.progress,
      message: live.message ?? undefined,
    };
  }
  return { kind: 'processing', stage: state, progress: null };
}
