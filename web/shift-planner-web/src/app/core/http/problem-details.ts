import { HttpErrorResponse } from '@angular/common/http';

export interface ProblemDetails {
  title?: string;
  status?: number;
  detail?: string;
  errors?: Record<string, string[]>;
}

export function problemMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return 'Сталася неочікувана помилка.';
  }
  if (error.status === 0) {
    return 'Сервер недоступний. Перевірте з’єднання та спробуйте ще раз.';
  }
  if (error.status === 403) {
    return 'Недостатньо прав для цієї дії.';
  }

  const problem = error.error as ProblemDetails | null;
  return problem?.detail ?? problem?.title ?? `Помилка ${error.status}.`;
}
