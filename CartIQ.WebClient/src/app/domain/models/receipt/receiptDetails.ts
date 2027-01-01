
export interface ReceiptDetails {
  id?: string;
  merchant?: string;
  currency?: string;
  items?: ReceiptItem[];
}

export interface ReceiptItem {
  id?: string;
  productName: string;
  productPrice?: number | string;
  product?: Product | null;
}
export interface Product {
  id: string;
  name: string;
  brand?: string | null;
  barcode?: string | null;
  hasNutritionData: boolean;
  nutrition: Nutrition | null;
}
export interface Nutrition {
  kcal: number | null;
  protein: number | null;
  carbs: number | null;
  fat: number | null;
  sugars: number | null;
  saturatedFat: number | null;
  salt: number | null;
}
