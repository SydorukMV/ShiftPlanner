import { Component, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth-service';

@Component({
  imports: [RouterLink],
  selector: 'app-login-page',
  styleUrl: './login-page.css',
  templateUrl: './login-page.html',
})
export class LoginPage {
  protected readonly authService = inject(AuthService);

  readonly returnUrl = input('/shifts');

  login(): void {
    this.authService.login(this.returnUrl());
  }
}
