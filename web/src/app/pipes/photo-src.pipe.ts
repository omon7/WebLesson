import { Pipe, PipeTransform } from '@angular/core';
import { environment } from '../../environments/environment';

@Pipe({
  name: 'photoSrc',
  standalone: true
})
export class PhotoSrcPipe implements PipeTransform {
  transform(photoUrl: string | null | undefined): string | null {
    if (!photoUrl) {
      return null;
    }

    if (photoUrl.startsWith('http://') ||
        photoUrl.startsWith('https://')) {
      return photoUrl;
    }

    return `${environment.apiUrl}${photoUrl.startsWith('/') ? '' : '/'}${photoUrl}`;
  }
}