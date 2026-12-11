# Web

This project was generated using [Angular CLI](https://github.com/angular/angular-cli) version 22.1.8.

## Development server

To start a local development server, run:

```bash
ng serve
```

Once the server is running, open your browser and navigate to `http://localhost:4200/`. The application will automatically reload whenever you modify any of the source files.

## Code scaffolding

Angular CLI includes powerful code scaffolding tools. To generate a new component, run:

```bash
ng generate component component-name
```

For a complete list of available schematics (such as `components`, `directives`, or `pipes`), run:

```bash
ng generate --help
```

## Building

To build the project run:

```bash
ng build
```

This will compile your project and store the build artifacts in the `dist/` directory. By default, the production build optimizes your application for performance and speed.

## Running unit tests

To execute unit tests with the [Vitest](https://vitest.dev/) test runner, use the following command:

```bash
ng test
```

## Running end-to-end tests

For end-to-end (e2e) testing, run:

```bash
ng e2e
```

Angular CLI does not come with an end-to-end testing framework by default. You can choose one that suits your needs.

## Additional Resources

For more information on using the Angular CLI, including detailed command references, visit the [Angular CLI Overview and Command Reference](https://angular.dev/tools/cli) page.
## Lesson 5 — Angular + API

### Запуск проекта

1. Запустите backend из папки api:

   dotnet run --urls http://localhost:5165

2. Запустите frontend из папки web:

   ng serve

3. Откройте http://localhost:4200/

### Настройка API

Адрес API задаётся в src/environments/environment.ts
и src/environments/environment.development.ts
через свойство apiUrl.

Backend должен разрешать CORS для
http://localhost:4200.
## Формы объявлений

Реализованы:
- Создание объявления.
- Редактирование объявления.
- Клиентская валидация полей.
- Проверка заголовка от 5 до 200 символов.
- Обработка ошибок API в формате ProblemDetails.
- Отображение ошибок сервера возле полей формы.
### Маршруты

| Назначение | Адрес |
|---|---|
| Создание объявления | `/listings/new` |
| Редактирование объявления | `/listings/:id/edit` |
## Signal Forms и Reactive Forms

В проекте реализованы два подхода к созданию форм.

### Signal Forms
- Состояние через signal.
- Валидация через form().
- Серверные ошибки через fieldTree.

### Reactive Forms
- Состояние через FormGroup и FormControl.
- Валидация через Validators.
- Серверные ошибки через setErrors().

Демонстрационная страница:
/listings/reactive-form