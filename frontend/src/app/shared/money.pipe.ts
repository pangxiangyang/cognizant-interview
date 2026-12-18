import { Pipe, PipeTransform } from '@angular/core';

const format = new Intl.NumberFormat('en', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

/** Always shows the currency code: with several markets, a bare "$" is ambiguous. */
@Pipe({ name: 'money' })
export class MoneyPipe implements PipeTransform {
  transform(amount: number, currency: string): string {
    return `${currency} ${format.format(amount)}`;
  }
}
