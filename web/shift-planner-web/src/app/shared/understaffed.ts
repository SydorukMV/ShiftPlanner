import { Directive, computed, input } from '@angular/core';

@Directive({
  selector: '[appUnderstaffed]',
  host: {
    '[class.understaffed]': 'missing() > 0',
    '[attr.title]': 'missing() > 0 ? "Бракує працівників: " + missing() : null'
  }
})
export class Understaffed {
  readonly assigned = input.required<number>();
  readonly required = input.required<number>();

  protected readonly missing = computed(() => this.required() - this.assigned());
}
