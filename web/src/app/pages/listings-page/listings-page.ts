import { Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { httpResource } from '@angular/common/http';
import { Router } from '@angular/router';

import {
  District,
  Listing,
  ListingFilter as FilterValue,
  PagedResponse
} from '../../models/listing';

import { ListingApi } from '../../services/listing-api';
import { RealtimeService } from '../../services/realtime.service';
import { ErrorMessagePipe } from '../../pipes/error-message.pipe';
import { ListingFilter } from '../../listing-filter/listing-filter';
import { ListingList } from '../../listing-list/listing-list';

type ListingSort = 'new' | 'price_asc' | 'price_desc';

@Component({
  selector: 'app-listings-page',
  imports: [
    ListingFilter,
    ListingList,
    ErrorMessagePipe
  ],
  templateUrl: './listings-page.html',
  styleUrl: './listings-page.css'
})
export class ListingsPage {
  private api = inject(ListingApi);
  private router = inject(Router);
  private realtime = inject(RealtimeService);

  pageParam = input<string | undefined>(undefined, { alias: 'page' });
  sortParam = input<string | undefined>(undefined, { alias: 'sort' });

  filter = signal<FilterValue>({
    districtId: null,
    maxPrice: null
  });

  page = signal(1);
  pageSize = signal(6);
  sort = signal<ListingSort>('new');

  // Счётчик новых объявлений и всплывающий тост при удалении
  fresh = signal(0);
  toast = signal<string | null>(null);
  private toastTimer?: ReturnType<typeof setTimeout>;

  constructor() {
    effect(() => {
      const rawPage = Number(this.pageParam());
      const parsedPage = Number.isInteger(rawPage) && rawPage > 0 ? rawPage : 1;
      if (this.page() !== parsedPage) {
        this.page.set(parsedPage);
      }

      const rawSort = this.sortParam();
      const parsedSort: ListingSort =
        rawSort === 'price_asc' || rawSort === 'price_desc' || rawSort === 'new'
          ? rawSort
          : 'new';
      if (this.sort() !== parsedSort) {
        this.sort.set(parsedSort);
      }
    });

    // 1. Новое объявление -> увеличиваем счётчик плашки
    effect(() => {
      const l = this.realtime.created();
      if (!l) return;
      untracked(() => this.fresh.update(n => n + 1));
    });

    // 2. Удалённое объявление -> показываем тост на 4 секунды и обновляем страницу, если оно на экране
    effect(() => {
      const d = this.realtime.deleted();
      if (!d) return;
      untracked(() => {
        this.showToast(`Объявление «${d.title}» снято с публикации`);
        const onScreen = this.listings.value()?.items.some(x => x.id === d.id) ?? false;
        if (onScreen) {
          this.listings.reload();
        }
      });
    });

    // 3. Переподключение -> перезагружаем список
    effect(() => {
      if (this.realtime.reconnected() > 0) {
        untracked(() => this.listings.reload());
      }
    });
  }

  listings = httpResource<PagedResponse<Listing>>(() => ({
    url: this.api.listingsUrl,
    params: {
      ...this.api.toParams(this.filter()),
      page: this.page(),
      pageSize: this.pageSize(),
      sort: this.sort()
    }
  }));

  districts = httpResource<District[]>(
    () => this.api.districtsUrl,
    { defaultValue: [] }
  );

  totalPages = computed(() => {
    if (!this.listings.hasValue()) {
      return 1;
    }

    return Math.max(
      1,
      Math.ceil(this.listings.value().total / this.pageSize())
    );
  });

  total = computed(() =>
    this.listings.hasValue()
      ? this.listings.value().total
      : 0
  );

  private showToast(message: string) {
    this.toast.set(message);
    if (this.toastTimer) {
      clearTimeout(this.toastTimer);
    }
    this.toastTimer = setTimeout(() => {
      this.toast.set(null);
    }, 4000);
  }

  showFresh(): void {
    this.fresh.set(0);
    this.page.set(1);
    this.sort.set('new');
    this.updateUrl(1, 'new');
    this.listings.reload();
  }

  private updateUrl(page: number, sort: ListingSort) {
    this.router.navigate([], {
      queryParams: { page, sort },
      queryParamsHandling: 'merge'
    });
  }

  onFilter(value: FilterValue) {
    this.filter.set(value);
    this.page.set(1);
    this.fresh.set(0);
    this.updateUrl(1, this.sort());
    this.realtime.setDistrictFilter(value.districtId);
  }

  onSort(value: string) {
    if (
      value === 'new' ||
      value === 'price_asc' ||
      value === 'price_desc'
    ) {
      this.sort.set(value);
      this.page.set(1);
      this.updateUrl(1, value);
    }
  }

  onPageSizeChange(value: string) {
    const size = Number(value);

    if ([6, 12, 24].includes(size)) {
      this.pageSize.set(size);
      this.page.set(1);
      this.updateUrl(1, this.sort());
    }
  }

  previousPage() {
    if (this.page() > 1) {
      const next = this.page() - 1;
      this.page.set(next);
      this.updateUrl(next, this.sort());
    }
  }

  nextPage() {
    if (this.page() < this.totalPages()) {
      const next = this.page() + 1;
      this.page.set(next);
      this.updateUrl(next, this.sort());
    }
  }

  refresh() {
    this.listings.reload();
    this.districts.reload();
  }
}
