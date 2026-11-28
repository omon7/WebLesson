import { Component, computed, inject, signal } from '@angular/core';
import { httpResource } from '@angular/common/http';

import {
  District,
  Listing,
  ListingFilter as FilterValue,
  PagedResponse
} from '../../models/listing';

import { ListingApi } from '../../services/listing-api';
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

  filter = signal<FilterValue>({
    districtId: null,
    maxPrice: null
  });

  // Настройки пагинации
  page = signal(1);
  pageSize = signal(6);
  sort = signal<ListingSort>('new');

  // Загрузка объявлений с сервера
  listings = httpResource<PagedResponse<Listing>>(() => ({
    url: this.api.listingsUrl,
    params: {
      ...this.api.toParams(this.filter()),
      page: this.page(),
      pageSize: this.pageSize(),
      sort: this.sort()
    }
  }));

  // Районы
  districts = httpResource<District[]>(
    () => this.api.districtsUrl,
    { defaultValue: [] }
  );

  // Общее количество страниц
  totalPages = computed(() => {
    if (!this.listings.hasValue()) {
      return 1;
    }

    return Math.max(
      1,
      Math.ceil(this.listings.value().total / this.pageSize())
    );
  });

  // Общее количество объявлений
  total = computed(() =>
    this.listings.hasValue()
      ? this.listings.value().total
      : 0
  );

  onFilter(value: FilterValue) {
    this.filter.set(value);
    this.page.set(1);
  }

  onSort(value: string) {
    if (
      value === 'new' ||
      value === 'price_asc' ||
      value === 'price_desc'
    ) {
      this.sort.set(value);
      this.page.set(1);
    }
  }

  onPageSizeChange(value: string) {
    const size = Number(value);

    if ([6, 12, 24].includes(size)) {
      this.pageSize.set(size);
      this.page.set(1);
    }
  }

  previousPage() {
    if (this.page() > 1) {
      this.page.update(value => value - 1);
    }
  }

  nextPage() {
    if (this.page() < this.totalPages()) {
      this.page.update(value => value + 1);
    }
  }

  refresh() {
    this.listings.reload();
    this.districts.reload();
  }
}