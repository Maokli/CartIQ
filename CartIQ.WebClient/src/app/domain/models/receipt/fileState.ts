// domain/models/file/fileState.ts
export type FileState =
  | 'Uploaded'
  | 'ReceiptCreated'
  | 'OcrStarted'
  | 'OcrCompleted'
  | 'OcrError'
  | 'Finished';

// States where there is nothing left to listen for. Adjust here if you want to
// keep tracking after OcrCompleted (e.g. until Finished).
export const SETTLED_FILE_STATES: readonly FileState[] = ['OcrCompleted', 'OcrError', 'Finished'];

export const isFileSettled = (state: FileState): boolean => SETTLED_FILE_STATES.includes(state);
