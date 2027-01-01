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
  output,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { lucideSearch, lucideX } from '@ng-icons/lucide';
import { EMPTY, catchError, debounceTime, distinctUntilChanged, map, switchMap } from 'rxjs';
import { HlmBadgeImports } from '@spartan-ng/helm/badge';
import { HlmButtonImports } from '@spartan-ng/helm/button';
import { HlmInputImports } from '@spartan-ng/helm/input';
import { HlmSpinnerImports } from '@spartan-ng/helm/spinner';
import { ProductUseCase } from '@domain/useCases/product.usecase';
import { NutrientBar } from '@presentation/shared/components/nutrient-bar/nutrient-bar';
import { ToNutrientsPipe } from '../product-picker/to-nutrients-pipe';
import { Product } from '@domain/models/receipt/receiptDetails';

const PAGE_SIZE = 10;
const MIN_QUERY = 2;

type Status = 'idle' | 'loading' | 'loadingMore' | 'ready' | 'error';

/**
 * Presentational search box + paged results. Knows nothing about receipts:
 * it just emits the product the user picked. Expects ProductUseCase to be provided above it.
 */

@Component({
  selector: 'app-product-search',
  imports: [
    NgIcon,
    NutrientBar,
    ToNutrientsPipe,
    ...HlmInputImports,
    ...HlmButtonImports,
    ...HlmBadgeImports,
    ...HlmSpinnerImports,
  ],
  providers: [provideIcons({ lucideSearch, lucideX })],
  templateUrl: './product-search.html'
})

export class ProductSearch {
  private readonly useCase = inject(ProductUseCase);
  private readonly destroyRef = inject(DestroyRef);
  private readonly searchInput = viewChild.required<ElementRef<HTMLInputElement>>('search');

  /** Seeds the box (e.g. with the receipt text) so the first results are already useful. */
  readonly initialQuery = input('');
  readonly currentId = input<string | null>(null);
  /** Disables selection while the parent is persisting a choice. */
  readonly busy = input(false);

  readonly picked = output<Product>();
  readonly closed = output<void>();

  protected readonly query = linkedSignal(() => this.initialQuery());
  protected readonly results = signal<Product[]>([]);
  protected readonly status = signal<Status>('idle');
  protected readonly hasMore = signal(false);

  /** True while loading, and during the debounce before a seeded query has run. */
  protected readonly searching = computed(
    () =>
      this.status() === 'loading' ||
      (this.status() === 'idle' && this.query().trim().length >= MIN_QUERY),
  );

  private activeQuery = '';
  private page = 1;

  constructor() {
    toObservable(this.query)
      .pipe(
        map((q) => q.trim()),
        debounceTime(250),
        distinctUntilChanged(),
        switchMap((q) => {
          this.activeQuery = q;
          this.page = 1;
          if (q.length < MIN_QUERY) {
            this.results.set([]);
            this.hasMore.set(false);
            this.status.set('idle');
            return EMPTY;
          }
          this.status.set('loading');
          return this.useCase.search(q, 1, PAGE_SIZE).pipe(
            catchError(() => {
              this.status.set('error');
              return EMPTY;
            }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((items) => {
        this.results.set(items);
        this.hasMore.set(items.length >= PAGE_SIZE);
        this.status.set('ready');
      });

    afterNextRender(() => {
      const el = this.searchInput().nativeElement;
      el.focus();
      el.select();
    });
  }

  protected loadMore(): void {
    if (this.status() !== 'ready') return;
    const q = this.activeQuery;
    const next = this.page + 1;
    this.status.set('loadingMore');

    this.useCase
      .search(q, next, PAGE_SIZE)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (items) => {
          if (q !== this.activeQuery) return; // the query changed meanwhile; ignore stale page
          this.page = next;
          this.results.update((cur) => [...cur, ...items.filter((i) => !cur.some((c) => c.id === i.id))]);
          this.hasMore.set(items.length >= PAGE_SIZE);
          this.status.set('ready');
        },
        error: () => {
          if (q === this.activeQuery) this.status.set('ready'); // keep the list, allow retry
        },
      });
  }
}
