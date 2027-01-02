import { CurrencyPipe } from '@angular/common';
import { Pipe, PipeTransform } from '@angular/core';

@Pipe({ name: 'inrPaise', standalone: true })
export class InrPaisePipe implements PipeTransform {
  private readonly currency = new CurrencyPipe('en-IN');

  transform(paise: number | null | undefined): string | null {
    if (paise === null || paise === undefined || !Number.isSafeInteger(paise)) return null;
    return this.currency.transform(paise / 100, 'INR', 'symbol', '1.2-2', 'en-IN');
  }
}
