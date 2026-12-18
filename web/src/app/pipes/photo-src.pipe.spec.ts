import { PhotoSrcPipe } from './photo-src.pipe';
import { environment } from '../../environments/environment';

describe('PhotoSrcPipe', () => {
  const pipe = new PhotoSrcPipe();

  it('возвращает null для пустого или null адреса', () => {
    expect(pipe.transform(null)).toBeNull();
    expect(pipe.transform('')).toBeNull();
  });

  it('добавляет адрес API к относительному пути', () => {
    expect(pipe.transform('/uploads/a.jpg')).toBe(`${environment.apiUrl}/uploads/a.jpg`);
  });

  it('не трогает полный http/https адрес', () => {
    expect(pipe.transform('https://example.com')).toBe('https://example.com');
  });
});
