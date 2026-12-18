export interface ListingPhoto {
  id: number;
  url: string;
}

export interface Listing {
  id: number;
  title: string;
  price: number;
  rooms: number;
  districtId: number;
  districtName: string;
  address?: string | null;
  createdAt: string;
  ownerId: number | null;
  photoUrl: string | null;
  photos: ListingPhoto[];
}

export interface ListingFilter {
  districtId: number | null;
  maxPrice: number | null;
}

export interface District {
  id: number;
  name: string;
  listingsCount: number;
}

export interface PagedResponse<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}

export interface ListingRequest {
  title: string;
  price: number;
  rooms: number;
  districtId: number;
  address: string | null;
}
