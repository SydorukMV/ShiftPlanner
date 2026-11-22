import { Pipe, PipeTransform } from '@angular/core';

const labels: Record<string, string> = {
  Draft: 'Чернетка',
  Published: 'Опубліковано',
  Cancelled: 'Скасовано'
};

@Pipe({
  name: 'shiftStatus',
})
export class ShiftStatusPipe implements PipeTransform {
  transform(value: string | null | undefined): string {
    return value ? labels[value] ?? value : '—';
  }
}
