import { Component, computed, inject } from '@angular/core';
import { httpResource } from '@angular/common/http';

import { Listing } from '../../models/listing';
import { ListingApi } from '../../services/listing-api';
import { ErrorMessagePipe } from '../../pipes/error-message.pipe';
import { ListingList } from '../../listing-list/listing-list';

@Component({
  selector: 'app-my-listings-page',
  imports: [ListingList, ErrorMessagePipe],
  templateUrl: './my-listings-page.html',
  styleUrl: './my-listings-page.css'
})
export class MyListingsPage {
  private api = inject(ListingApi);

  listings = httpResource<Listing[]>(
    () => `${this.api.listingsUrl}/mine`,
    { defaultValue: [] }
  );

  total = computed(() => this.listings.value().length);

  refresh(): void {
    this.listings.reload();
  }
}