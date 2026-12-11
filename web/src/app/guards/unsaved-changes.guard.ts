import { CanDeactivateFn } from '@angular/router';
import { ListingFormPage } from '../pages/listing-form-page/listing-form-page';

export const unsavedChangesGuard: CanDeactivateFn<ListingFormPage> = (
  component
) => {
  if (component.saved()) {
    return true;
  }

  if (!component.listingForm().dirty()) {
    return true;
  }

  return confirm('Уйти без сохранения?');
};