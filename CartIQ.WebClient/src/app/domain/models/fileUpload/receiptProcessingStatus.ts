export type ReceiptProcessingStatus =
  | 'Pending'
  | 'Uploading'
  | 'OcrProcessing'
  | 'OcrCompleted'
  | 'Classifying'
  | 'MatchingProducts'
  | 'Completed'
  | 'Failed';

export const TERMINAL_STATUSES: readonly ReceiptProcessingStatus[] = ['Completed', 'Failed'];

export const isTerminalStatus = (s: ReceiptProcessingStatus): boolean =>
  TERMINAL_STATUSES.includes(s);
