
import { Component, inject, signal } from '@angular/core';
import { httpResource } from '@angular/common/http';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import { District, ListingRequest } from '../../models/listing';
import { ListingApi } from '../../services/listing-api';
import { errorMessage } from '../../pipes/error-message.pipe';
import { problemErrors } from '../../utils/problem-details';

@Component({
  selector: 'app-reactive-listing-form-page',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './reactive-listing-form-page.html',
  styleUrl: './reactive-listing-form-page.css'
})
export class ReactiveListingFormPage {
  private fb = inject(FormBuilder).nonNullable;
  private api = inject(ListingApi);
  private router = inject(Router);

  districts = httpResource<District[]>(
    () => this.api.districtsUrl,
    { defaultValue: [] }
  );

  saving = signal(false);
  generalError = signal<string | null>(null);

  listingForm = this.fb.group({
    title: ['', [
      Validators.required,
      Validators.minLength(5),
      Validators.maxLength(200)
    ]],
    price: [0, [
      Validators.min(1),
      Validators.max(1_000_000_000)
    ]],
    rooms: [1, [
      Validators.min(1),
      Validators.max(10)
    ]],
    districtId: ['', Validators.required],
    address: ['', Validators.maxLength(300)]
  });

  getError(field: string): string | null {
    const control = this.listingForm.get(field);

    if (!control || !control.touched || !control.errors) {
      return null;
    }

    const errors = control.errors;

    if (errors['server']) {
      return errors['server'] as string;
    }

    if (errors['required']) {
      return field === 'districtId'
        ? 'Выберите район'
        : 'Укажите заголовок';
    }

    if (errors['minlength']) {
      return 'Не короче 5 символов';
    }

    if (errors['maxlength']) {
      return field === 'address'
        ? 'Не длиннее 300 символов'
        : 'Не длиннее 200 символов';
    }

    if (errors['min']) {
      return field === 'price'
        ? 'Цена больше 0'
        : 'Комнат — от 1 до 10';
    }

    if (errors['max']) {
      return field === 'price'
        ? 'Слишком большая цена'
        : 'Комнат — от 1 до 10';
    }

    return 'Проверьте введённые данные';
  }

  async save(): Promise<void> {
    this.listingForm.markAllAsTouched();

    if (this.listingForm.invalid || this.saving()) {
      return;
    }

    this.saving.set(true);
    this.generalError.set(null);

    const value = this.listingForm.getRawValue();

    const request: ListingRequest = {
      title: value.title.trim(),
      price: value.price,
      rooms: value.rooms,
      districtId: Number(value.districtId),
      address: value.address.trim() || null
    };

    try {
      const created = await firstValueFrom(
        this.api.create(request)
      );

      await this.router.navigate(['/listings', created.id]);
    } catch (error) {
      const errors = problemErrors(error);

      if (errors) {
        for (const [field, messages] of Object.entries(errors)) {
          const control = this.listingForm.get(field);

          if (control) {
            control.setErrors({
              ...control.errors,
              server: messages[0] ?? 'Ошибка проверки'
            });

            control.markAsTouched();
          }
        }
      } else {
        this.generalError.set(errorMessage(error));
      }
    } finally {
      this.saving.set(false);
    }
  }
}
