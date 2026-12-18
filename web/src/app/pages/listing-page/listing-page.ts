import {
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked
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
import { RealtimeService } from '../../services/realtime.service';

import {
  ErrorMessagePipe,
  errorMessage
} from '../../pipes/error-message.pipe';

import { PhotoSrcPipe } from '../../pipes/photo-src.pipe';
import { ListingDetails } from '../../listing-details/listing-details';

@Component({
  selector: 'app-listing-page',
  imports: [
    ListingDetails,
    ErrorMessagePipe,
    PhotoSrcPipe,
    RouterLink
  ],
  templateUrl: './listing-page.html',
  styleUrl: './listing-page.css'
})
export class ListingPage {
  private api = inject(ListingApi);
  private router = inject(Router);
  private auth = inject(AuthService);
  private realtime = inject(RealtimeService);

  id = input.required<string>();

  listing = httpResource<Listing>(
    () => this.api.listingUrl(this.id())
  );

  constructor() {
    // Обязательное задание: если открытое объявление изменили в другом окне -> перезагружаем карточку
    effect(() => {
      const evt = this.realtime.updated();
      if (!evt) return;
      untracked(() => {
        if (evt.listing.id === Number(this.id())) {
          this.listing.reload();
        }
      });
    });
  }

  canEdit = computed(() =>
    this.listing.hasValue() &&
    this.listing.value().ownerId === this.auth.userId()
  );

  photos = computed(() =>
    this.listing.hasValue() ? (this.listing.value().photos ?? []) : []
  );

  canUploadMore = computed(() => this.photos().length < 5);

  deleting = signal(false);
  deleteError = signal<string | null>(null);

  uploading = signal(false);
  deletingPhoto = signal(false);
  uploadError = signal<string | null>(null);

  isNotFoundError(err: unknown): boolean {
    return err instanceof HttpErrorResponse &&
      err.status === 404;
  }

  async onPhoto(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];

    if (!file) {
      return;
    }

    this.uploadError.set(null);

    if (!this.canUploadMore()) {
      this.uploadError.set('Максимум 5 фотографий на объявление');
      input.value = '';
      return;
    }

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

      this.listing.reload();
    } catch (e) {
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

  async removePhoto(photoId: number) {
    if (!confirm('Удалить эту фотографию?')) {
      return;
    }

    this.deletingPhoto.set(true);
    this.uploadError.set(null);

    try {
      if (photoId > 0) {
        await firstValueFrom(
          this.api.deletePhoto(Number(this.id()), photoId)
        );
      } else {
        await firstValueFrom(
          this.api.deleteAllPhotos(Number(this.id()))
        );
      }

      this.listing.reload();
    } catch (e) {
      this.uploadError.set(errorMessage(e));
    } finally {
      this.deletingPhoto.set(false);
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
