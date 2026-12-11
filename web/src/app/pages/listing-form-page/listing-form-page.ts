
import {
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
  ElementRef,
  viewChild
} from '@angular/core';

import { httpResource } from '@angular/common/http';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import {
  form,
  FormField,
  required,
  min,
  max,
  minLength,
  maxLength,
  submit,
  FieldTree,
  ValidationError
} from '@angular/forms/signals';

import {
  District,
  Listing,
  ListingRequest
} from '../../models/listing';

import { ListingApi } from '../../services/listing-api';
import { errorMessage } from '../../pipes/error-message.pipe';
import { problemErrors } from '../../utils/problem-details';

interface ListingFormModel {
  title: string;
  price: number;
  rooms: number;
  districtId: string;
  address: string;
}

const EMPTY: ListingFormModel = {
  title: '',
  price: 0,
  rooms: 1,
  districtId: '',
  address: ''
};

@Component({
  selector: 'app-listing-form-page',
  imports: [FormField, RouterLink],
  templateUrl: './listing-form-page.html',
  styleUrl: './listing-form-page.css'
})
export class ListingFormPage {
  private api = inject(ListingApi);
  private router = inject(Router);

  id = input<string>();

  isEdit = computed(() => !!this.id());

  saved = signal(false);

  districts = httpResource<District[]>(
    () => this.api.districtsUrl,
    { defaultValue: [] }
  );

  listing = httpResource<Listing>(() =>
    this.id() ? this.api.listingUrl(this.id()!) : undefined
  );

  model = signal<ListingFormModel>(EMPTY);

  titleLength = computed(() => this.model().title.length);

  // Ссылки на поля для автоматического фокуса
  private titleInput =
    viewChild<ElementRef<HTMLInputElement>>('titleInput');

  private priceInput =
    viewChild<ElementRef<HTMLInputElement>>('priceInput');

  private roomsInput =
    viewChild<ElementRef<HTMLInputElement>>('roomsInput');

  private districtSelect =
    viewChild<ElementRef<HTMLSelectElement>>('districtSelect');

  private addressInput =
    viewChild<ElementRef<HTMLInputElement>>('addressInput');

  listingForm = form(this.model, (s) => {
    required(s.title, {
      message: 'Укажите заголовок'
    });

    minLength(s.title, 5, {
      message: 'Не короче 5 символов'
    });

    maxLength(s.title, 200, {
      message: 'Не длиннее 200 символов'
    });

    min(s.price, 1, {
      message: 'Цена больше 0'
    });

    max(s.price, 1_000_000_000, {
      message: 'Слишком большая цена'
    });

    min(s.rooms, 1, {
      message: 'Комнат — от 1 до 10'
    });

    max(s.rooms, 10, {
      message: 'Комнат — от 1 до 10'
    });

    required(s.districtId, {
      message: 'Выберите район'
    });

    maxLength(s.address, 300, {
      message: 'Не длиннее 300 символов'
    });
  });

  generalError = signal<string | null>(null);

  constructor() {
    effect(() => {
      const listing = this.listing.value();

      if (listing) {
        this.model.set({
          title: listing.title,
          price: listing.price,
          rooms: listing.rooms,
          districtId: String(listing.districtId),
          address: listing.address ?? ''
        });
      }
    });
  }

  async save(event: Event) {
    event.preventDefault();

    await submit(this.listingForm, async () => {
      this.generalError.set(null);

      try {
        const id = await this.persist(this.toRequest());

        this.saved.set(true);
        this.router.navigate(['/listings', id]);

        return undefined;
      } catch (error) {
        const errors = problemErrors(error);

        if (errors) {
          return this.toFormErrors(errors);
        }

        this.generalError.set(errorMessage(error));

        return undefined;
      }
    });

    this.focusFirstInvalidField();
  }

  private focusFirstInvalidField(): void {
    const fields = [
      {
        hasErrors: this.listingForm.title().errors().length > 0,
        element: this.titleInput()
      },
      {
        hasErrors: this.listingForm.price().errors().length > 0,
        element: this.priceInput()
      },
      {
        hasErrors: this.listingForm.rooms().errors().length > 0,
        element: this.roomsInput()
      },
      {
        hasErrors: this.listingForm.districtId().errors().length > 0,
        element: this.districtSelect()
      },
      {
        hasErrors: this.listingForm.address().errors().length > 0,
        element: this.addressInput()
      }
    ];

    const firstInvalid = fields.find(
      field => field.hasErrors && field.element
    );

    firstInvalid?.element?.nativeElement.focus();
  }

  private toRequest(): ListingRequest {
    const value = this.model();

    return {
      title: value.title.trim(),
      price: value.price,
      rooms: value.rooms,
      districtId: Number(value.districtId),
      address: value.address.trim() || null
    };
  }

  private async persist(request: ListingRequest): Promise<number> {
    if (this.isEdit()) {
      const id = Number(this.id());

      await firstValueFrom(this.api.update(id, request));

      return id;
    }

    const created = await firstValueFrom(
      this.api.create(request)
    );

    return created.id;
  }

  formatError(error: unknown): string {
    return errorMessage(error);
  }

  private toFormErrors(
    errors: Record<string, string[]>
  ): ValidationError.WithOptionalFieldTree[] {
    const fields: Record<string, FieldTree<unknown>> = {
      title: this.listingForm.title,
      price: this.listingForm.price,
      rooms: this.listingForm.rooms,
      districtId: this.listingForm.districtId,
      address: this.listingForm.address
    };

    return Object.entries(errors).flatMap(([key, messages]) =>
      messages.map((message) => ({
        kind: 'server',
        message,
        fieldTree: fields[key]
      }))
    );
  }
}
