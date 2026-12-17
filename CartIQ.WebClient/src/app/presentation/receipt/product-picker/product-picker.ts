import { Product } from '@domain/models/receipt/receiptDetails';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  afterNextRender,
  inject,
  input,
  linkedSignal,
  output,
  viewChild,
} from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { lucideSearch, lucideX } from '@ng-icons/lucide';
import { catchError, debounceTime, delay, distinctUntilChanged, map, Observable, of, startWith, switchMap } from 'rxjs';
// Adjust these import paths to match your helm setup.
import { HlmBadgeImports } from '@spartan-ng/helm/badge';
import { HlmButtonImports } from '@spartan-ng/helm/button';
import { HlmInputImports } from '@spartan-ng/helm/input';
import { HlmSpinnerImports } from '@spartan-ng/helm/spinner';
import { NutrientBar } from '@presentation/shared/components/nutrient-bar/nutrient-bar';
import { ToNutrientsPipe } from './to-nutrients-pipe';

interface SearchState {
  loading: boolean;
  error: boolean;
  items: Product[];
}

const IDLE: SearchState = { loading: false, error: false, items: [] };

/**
 * Assumes: ProductUseCase.search(query: string): Observable<Product[]>
 */

@Component({
  selector: 'app-product-picker',
  imports: [NgIcon, NutrientBar, HlmInputImports, HlmButtonImports, HlmBadgeImports, HlmSpinnerImports, ToNutrientsPipe],
  providers: [provideIcons({ lucideSearch, lucideX })],
  templateUrl: './product-picker.html',
})
export class ProductPicker {
  // TODO: call a real search endpoint
  private readonly mockProducts: Product[] = [
    { id: '1', name: 'Reindeer Gulasch' },
    { id: '2', name: 'Reindeer Gulasch Edeka' },
    { id: '3', name: 'Chicken Breast' },
    { id: '4', name: 'Chicken Breast REWE' },
    { id: '5', name: 'Ground Turkey' },
    { id: '6', name: 'Basmati Rice' },
  ] as Product[];

  private readonly api = {
    search: (query: string): Observable<Product[]> =>
      of(
        this.mockProducts.filter((product) =>
          product.name.toLowerCase().includes(query.toLowerCase()),
        ),
      ).pipe(delay(400)),
  };
  private readonly input = viewChild.required<ElementRef<HTMLInputElement>>('search');

  /** Seed the search with the receipt text so the first results are already useful. */
  readonly initialQuery = input('');
  readonly currentId = input<string | null>(null);

  readonly picked = output<Product>();
  readonly closed = output<void>();

  protected readonly query = linkedSignal(() => this.initialQuery());

  protected readonly state = toSignal(
    toObservable(this.query).pipe(
      map((q) => q.trim()),
      debounceTime(250),
      distinctUntilChanged(),
      switchMap((q) =>
        q.length < 2
          ? of(IDLE)
          : this.api.search(q).pipe(
              map((items): SearchState => ({ loading: false, error: false, items })),
              startWith<SearchState>({ ...IDLE, loading: true }),
              catchError(() => of<SearchState>({ ...IDLE, error: true })),
            ),
      ),
    ),
    { initialValue: IDLE },
  );

  constructor() {
    afterNextRender(() => {
      const el = this.input().nativeElement;
      el.focus();
      el.select();
    });
  }
}
