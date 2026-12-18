import { Routes } from '@angular/router';
import { authGuard } from './guards/auth.guard';
import { ListingsPage } from './pages/listings-page/listings-page';

export const routes: Routes = [
  { path: '', component: ListingsPage },
  {
    path: 'listings/new',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./pages/listing-form-page/listing-form-page').then(m => m.ListingFormPage),
  },
  {
    path: 'listings/:id',
    loadComponent: () =>
      import('./pages/listing-page/listing-page').then(m => m.ListingPage),
  },
  {
    path: 'listings/:id/edit',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./pages/listing-form-page/listing-form-page').then(m => m.ListingFormPage),
  },
  {
    path: 'login',
    loadComponent: () =>
      import('./pages/login-page/login-page').then(m => m.LoginPage),
  },
  {
    path: 'register',
    loadComponent: () =>
      import('./pages/register-page/register-page').then(m => m.RegisterPage),
  },
  { path: '**', redirectTo: '' },
];
