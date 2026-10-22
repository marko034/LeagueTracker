import { Pipe, PipeTransform } from '@angular/core';
import { environment } from '../../environments/environment';

export type MediaSize = 'sm';

const SMALL_SUFFIX = '_sm';

@Pipe({ name: 'mediaUrl' })
export class MediaUrlPipe implements PipeTransform {
  transform(path: string | null | undefined, size?: MediaSize): string | null {
    if (!path) {
      return null;
    }

    if (/^https?:\/\//i.test(path)) {
      return path;
    }

    const resolved = size === 'sm' && /\.webp$/i.test(path)
      ? path.replace(/\.webp$/i, `${SMALL_SUFFIX}.webp`)
      : path;

    return `${environment.mediaBaseUrl}${resolved}`;
  }
}