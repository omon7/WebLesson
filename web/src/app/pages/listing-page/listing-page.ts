import {
  Component,
  computed,
  inject,
  input,
  signal
} from '@angular/core';

import {
  httpResource,
  HttpErrorResponse
} from '@angular/common/http';

import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import { Listing } from '../../models/listing';
import { ListingApi } from '../../services/listing-api';
import { AuthService } from '../../services/auth.service';

import {
  ErrorMessagePipe,
  errorMessage
} from '../../pipes/error-message.pipe';

import { ListingDetails } from '../../listing-details/listing-details';

@Component({
  selector: 'app-listing-page',
  imports: [
    ListingDetails,
    ErrorMessagePipe,
    RouterLink
  ],
  templateUrl: './listing-page.html',
  styleUrl: './listing-page.css'
})
export class ListingPage {
  private api = inject(ListingApi);
  private router = inject(Router);
  private auth = inject(AuthService);

  id = input.required<string>();

  listing = httpResource<Listing>(
    () => this.api.listingUrl(this.id())
  );

  // Показываем кнопки только владельцу объявления
  canEdit = computed(() =>
    this.listing.hasValue() &&
    this.listing.value().ownerId === this.auth.userId()
  );

  deleting = signal(false);
  deleteError = signal<string | null>(null);

  // Состояние загрузки фотографии
  uploading = signal(false);
  uploadError = signal<string | null>(null);

  isNotFoundError(err: unknown): boolean {
    return err instanceof HttpErrorResponse &&
      err.status === 404;
  }

  // Загрузка фотографии
  async onPhoto(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];

    if (!file) {
      return;
    }

    this.uploadError.set(null);

    // Проверяем размер — максимум 5 МБ
    if (file.size > 5 * 1024 * 1024) {
      this.uploadError.set('Файл больше 5 МБ');
      input.value = '';
      return;
    }

    this.uploading.set(true);

    try {
      await firstValueFrom(
        this.api.uploadPhoto(Number(this.id()), file)
      );

      // Обновляем объявление после загрузки
      this.listing.reload();

    } catch (e) {
      // Показываем ошибку проверки файла от сервера
      if (e instanceof HttpErrorResponse) {
        const errors = e.error?.errors?.['file'];

        if (Array.isArray(errors) && errors.length > 0) {
          this.uploadError.set(errors[0]);
        } else {
          this.uploadError.set(errorMessage(e));
        }
      } else {
        this.uploadError.set(errorMessage(e));
      }
    } finally {
      this.uploading.set(false);
      input.value = '';
    }
  }

  async remove() {
    if (!confirm('Удалить объявление?')) {
      return;
    }

    this.deleting.set(true);
    this.deleteError.set(null);

    try {
      await firstValueFrom(
        this.api.delete(Number(this.id()))
      );

      await this.router.navigate(['/']);
    } catch (e) {
      this.deleteError.set(errorMessage(e));
    } finally {
      this.deleting.set(false);
    }
  }
}