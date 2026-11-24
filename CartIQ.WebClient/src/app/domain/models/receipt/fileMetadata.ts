import { FileState } from "./fileState";

export interface FileMetadata {
  contentType: string;
  fileName: string;
  state: FileState;
}
