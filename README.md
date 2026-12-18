# Locus — платформа объявлений (ASP.NET Core + Angular)

Полнофункциональное веб-приложение для публикации и поиска объявлений о недвижимости с авторизацией (JWT и роли), загрузкой галереи фотографий, уведомлениями в реальном времени (SignalR), кэшированием, фоновыми службами, тестами и production-деплоем.

## Стек технологий
- **Backend:** .NET 10 (Minimal APIs), Entity Framework Core, SQLite, FluentValidation, JWT Bearer, SignalR, Serilog, OutputCache, IMemoryCache.
- **Frontend:** Angular 21 (Standalone Components, Signals, `httpResource`, Reactive Forms), `@microsoft/signalr`.
- **Тесты и CI/CD:** xUnit, `WebApplicationFactory`, Vitest, GitHub Actions, Docker / Docker Compose, Nginx, `systemd`.

## Замеры производительности (100 000 записей в БД)

| Что измерялось | До оптимизации | После оптимизации | За счёт чего |
| :--- | :---: | :---: | :--- |
| Список `page=3&sort=new` | ~27 мс (`SCAN` + `TEMP B-TREE`) | ~0.4 мс (`USING INDEX IX_Listings_CreatedAt`) | Индекс по `CreatedAt` |
| Фильтр по району и цене + сортировка | ~32 мс (`SCAN` + `TEMP B-TREE`) | ~0.5 мс (`USING INDEX IX_Listings_DistrictId_Price`) | Составной индекс `(DistrictId, Price)` |
| Справочник районов `GET /api/districts` | Запрос в SQLite каждый раз | < 0.1 мс (из памяти) | `IMemoryCache` на 10 минут |
| Повторный `GET /api/listings` | Запрос в SQLite каждый раз | < 1 мс (из кэша) | `OutputCache` на 15 сек с тегами |
| Первая загрузка Angular (`Initial total`) | 458.19 kB (116.19 kB transfer) | Снижен за счёт выноса 6 lazy-чанков | Ленивые маршруты `loadComponent` и динамический `import('@microsoft/signalr')` |

## Быстрый запуск локально

### 1. Backend (`api`)
```bash
cd api
dotnet user-secrets set "Jwt:Key" "SuperSecretKeyForWebLessonJwtAuth2026LongEnough!"
dotnet ef database update
dotnet run
```

### 2. Frontend (`web`)
```bash
cd web
npm install
npm start
```
Приложение откроется по адресу `http://localhost:4200`.
