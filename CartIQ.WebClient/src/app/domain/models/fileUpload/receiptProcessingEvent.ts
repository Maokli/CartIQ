import { ReceiptProcessingStatus } from './receiptProcessingStatus';

export interface ReceiptProcessingEvent {
  eventId: string;
  receiptId: string;
  userId: string;
  status: ReceiptProcessingStatus;
  message: string | null;
  progress: number; // 0-100
  version: number;
  occurredAt: Date;
}
