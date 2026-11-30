import { Receipt } from '@domain/models/receipt/receipt';
import { UploadedReceipt } from '@domain/models/fileUpload/uploadedReceipt';

/** Placeholder shown right after upload, before the API returns the receipt. */
export function createPendingReceipt(upload: UploadedReceipt): Receipt {
  return {
    id: upload.id,
    created: new Date(), // adjust if Receipt.created is a string
    merchant: { name: '', color: '', backgroundColor: '' },
    currency: '',
    totalAmount: 0,
    nutrients: { protein: 0, carbs: 0, fat: 0, kcal: 0 },
    category: '',
    topItems: [],
    itemsCount: 0,
    file: {
      contentType: upload.contentType,
      fileName: upload.fileName,
      state: 'Uploaded',
    },
  };
}
