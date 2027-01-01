import { Pipe, PipeTransform } from '@angular/core';
import { Nutrition } from '@domain/models/receipt/receiptDetails';
import { Nutrients } from '@domain/models/shared/nutrients';

/**
 * Maps the API's Nutrition (every field nullable) to what <app-nutrient-bar>
 * accepts (Nutrients: protein, carbs, fat, kcal all required numbers).
 * Returns null when any of the four is missing, so the caller can show a fallback
 * instead of a bar that misrepresents the product.
 */
export function toNutrients(n: Nutrition | null | undefined): Nutrients | null {
  if (!n) return null;
  const { protein, carbs, fat, kcal } = n;
  if (protein == null || carbs == null || fat == null || kcal == null) return null;
  return { protein, carbs, fat, kcal };
}

@Pipe({ name: 'toNutrients' })
export class ToNutrientsPipe implements PipeTransform {
  transform(value: Nutrition | null | undefined): Nutrients | null {
    return toNutrients(value);
  }
}
