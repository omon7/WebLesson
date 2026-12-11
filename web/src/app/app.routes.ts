import { Routes } from '@angular/router';

import { ListingsPage } from './pages/listings-page/listings-page';
import { ListingPage } from './pages/listing-page/listing-page';
import { ListingFormPage } from './pages/listing-form-page/listing-form-page';
import { ReactiveListingFormPage } from './pages/reactive-listing-form-page/reactive-listing-form-page';
import { NotFoundPage } from './pages/not-found-page/not-found-page';

import { unsavedChangesGuard } from './guards/unsaved-changes.guard';

export const routes: Routes = [
  {
    path: '',
    component: ListingsPage,
    title: 'Объявления'
  },
  {
    path: 'listings/new',
    component: ListingFormPage,
    canDeactivate: [unsavedChangesGuard],
    title: 'Новое объявление'
  },
  {
    path: 'listings/:id/edit',
    component: ListingFormPage,
    canDeactivate: [unsavedChangesGuard],
    title: 'Редактирование'
  },
  {
    path: 'listings/reactive-form',
    component: ReactiveListingFormPage,
    title: 'Reactive Forms'
  },
  {
    path: 'listings/:id',
    component: ListingPage,
    title: 'Объявление'
  },
  {
    path: '**',
    component: NotFoundPage,
    title: 'Страница не найдена'
  }
];