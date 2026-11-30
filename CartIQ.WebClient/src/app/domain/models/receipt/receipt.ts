import { UploadedReceipt } from "../fileUpload/uploadedReceipt";
import { Nutrients } from "../shared/nutrients";
import { FileMetadata } from "./fileMetadata";

export interface Receipt {
  id: string;
  created: Date;
  merchant?: Merchant;
  currency?: string;
  totalAmount?: number;
  itemsCount: number;
  nutrients: Nutrients;
  category: string;
  topItems: string[];
  file: FileMetadata;
}

interface Merchant {
  name: string,
  backgroundColor: string,
  color: string
}
