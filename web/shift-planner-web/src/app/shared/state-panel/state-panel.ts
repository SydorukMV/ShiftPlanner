import { Component, input, output } from '@angular/core';

export type PanelState = 'loading' | 'empty' | 'error';

@Component({
  imports: [],
  selector: 'app-state-panel',
  styleUrl: './state-panel.css',
  templateUrl: './state-panel.html',
})
export class StatePanel {
  readonly state = input.required<PanelState>();
  readonly message = input('');
  readonly retry = output<void>();
}
