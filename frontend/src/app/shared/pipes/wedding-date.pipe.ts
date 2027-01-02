import { Pipe, PipeTransform } from '@angular/core';

@Pipe({ name: 'weddingDate', standalone: true })
export class WeddingDatePipe implements PipeTransform {
  transform(dateOnly: string | null | undefined, timeZone = 'Asia/Kolkata'): string | null {
    if (!dateOnly || !/^\d{4}-\d{2}-\d{2}$/.test(dateOnly)) return null;
    const [year, month, day] = dateOnly.split('-').map(Number);
    const date = new Date(Date.UTC(year, month - 1, day, 12));
    if (date.getUTCFullYear() !== year || date.getUTCMonth() !== month - 1 || date.getUTCDate() !== day) return null;
    try {
      return new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeZone }).format(date);
    } catch {
      return null;
    }
  }
}
