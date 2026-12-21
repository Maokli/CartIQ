import { Product } from '@domain/models/receipt/receiptDetails';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  computed,
  inject,
  input,
  linkedSignal,
  model,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { lucideSearch, lucideX } from '@ng-icons/lucide';
import { catchError, debounceTime, delay, distinctUntilChanged, finalize, map, Observable, of, startWith, switchMap } from 'rxjs';
// Adjust these import paths to match your helm setup.
import { HlmBadgeImports } from '@spartan-ng/helm/badge';
import { HlmButtonImports } from '@spartan-ng/helm/button';
import { HlmInputImports } from '@spartan-ng/helm/input';
import { HlmSpinnerImports } from '@spartan-ng/helm/spinner';
import { NutrientBar } from '@presentation/shared/components/nutrient-bar/nutrient-bar';
import { ToNutrientsPipe } from './to-nutrients-pipe';
import { ProductUseCase } from '@domain/useCases/product.usecase';
import { ProductSearch } from '../product-search/product-search';
import { ProductUseCaseImpl } from '@data/product/useCases/product.usecase.impl';
import { ProductRepository } from '@domain/repositories/product.repository';
import { ProductRepositoryImpl } from '@data/product/repositories/product.repository.impl';

interface SearchState {
  loading: boolean;
  error: boolean;
  items: Product[];
}

const IDLE: SearchState = { loading: false, error: false, items: [] };

@Component({
  selector: 'app-product-picker',
  imports: [NgIcon, NutrientBar, HlmInputImports, HlmButtonImports, HlmBadgeImports, HlmSpinnerImports, ToNutrientsPipe, ProductSearch],
  providers: [
    provideIcons({ lucideSearch, lucideX }),
    { provide: ProductUseCase, useClass: ProductUseCaseImpl },
    { provide: ProductRepository, useClass: ProductRepositoryImpl },
  ],
  templateUrl: './product-picker.html',
})

export class ProductPicker {
  /** Text used to seed the search (usually the extracted product name). */
  readonly searchHint = input('');
  /** Currently linked product. */
  readonly product = model<Product | null>(null);

  protected readonly open = signal(false);

  protected toggle(): void {
    this.open.update((v) => !v);
  }

  protected select(selected: Product): void {
    this.product.set(selected);
    this.open.set(false);
  }
}
