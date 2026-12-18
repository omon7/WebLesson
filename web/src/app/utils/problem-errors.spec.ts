import { HttpErrorResponse } from '@angular/common/http';
import { problemErrors } from './problem-details';

describe('problemErrors', () => {
  it('достаёт словарь ошибок из ответа 400 ProblemDetails', () => {
    const err = new HttpErrorResponse({
      status: 400,
      error: { errors: { title: ['Укажите заголовок'] } },
    });

    expect(problemErrors(err)).toEqual({ title: ['Укажите заголовок'] });
  });

  it('возвращает null для других статусов и обычных ошибок', () => {
    expect(problemErrors(new HttpErrorResponse({ status: 500 }))).toBeNull();
    expect(problemErrors(new Error('network'))).toBeNull();
  });
});
