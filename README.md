# Bookify

Учебный backend-проект для бронирования апартаментов, созданный для практики **DDD, CQRS, Clean Architecture и тестирования**. Не production-решение: главная цель - архитектура и демонстрация подходов. Frontend и платежи отсутствуют.

## Стек

.NET 10, ASP.NET Core, MediatR, FluentValidation, EF Core + Npgsql, Dapper, PostgreSQL 17, Redis, Keycloak, Quartz, Serilog + Seq, Docker Compose. Тесты: xUnit, FluentAssertions, NSubstitute, Testcontainers, WebApplicationFactory, NetArchTest.

## Архитектура

```text
Bookify.Api            HTTP, middleware, DI
Bookify.Application    команды, запросы, обработчики, валидаторы
Bookify.Domain         сущности, value objects, события, ошибки
Bookify.Infrastructure EF Core, Dapper, Keycloak, Redis, Quartz
```

Зависимости: `Api → Application, Infrastructure`; `Infrastructure → Application`; `Application → Domain`. Домен не зависит от остальных слоёв. Направление зависимостей проверяется архитектурными тестами.

## Доменная модель

- `Apartment` — апартаменты, цены, адрес и удобства.
- `Booking` — бронирование, период, стоимость, статус и доменные события.
- `Review` — отзыв; доступен только для завершённого бронирования.
- `User` — пользователь с ролями и правами, связанный с Keycloak через `IdentityId`.

Жизненный цикл бронирования:

```text
Reserved ──> Confirmed ──> Completed
   │              │
   └──> Rejected  └──> Cancelled
```

Стоимость рассчитывает `PricingService`: цена за период + уборка + надбавка за удобства. Для ошибок используется `Result` / `Result<T>` и тип `Error`.

## CQRS и инфраструктура

- Команды работают через EF Core-репозитории и `IUnitOfWork`.
- Запросы чтения используют Dapper; `GetBooking` кэшируется в Redis.
- MediatR pipeline: логирование, валидация FluentValidation, кэширование запросов.
- Доменные события сохраняются в `outbox_messages` в той же транзакции, а Quartz-задача `ProcessOutboxMessagesJob` публикует их через MediatR.
- Keycloak отвечает за аутентификацию; JWT валидируется в приложении, роли и права загружаются из БД и кэшируются.
- `HasPermissionAttribute` и собственный `IAuthorizationPolicyProvider` проверяют разрешения вроде `users:read`.

## API

Базовый путь — `/api/v1`.

| Метод | Маршрут | Доступ | Описание |
|---|---|---|---|
| `POST` | `/users/register` | Анонимный | Регистрация пользователя. |
| `POST` | `/users/login` | Анонимный | Получение JWT. |
| `GET` | `/users/me` | `users:read` | Текущий пользователь. |
| `GET` | `/apartments` | Авторизованный | Поиск свободных апартаментов по `startDate` и `endDate`. |
| `GET` | `/bookings/{id}` | Авторизованный | Получение бронирования. |
| `POST` | `/bookings` | Авторизованный | Резервирование. |
| `POST` | `/reviews` | Авторизованный | Добавление отзыва. |

В Development доступны Scalar UI (`/scalar/v1`), OpenAPI (`/openapi/v1.json`) и health checks (`/health`).

Команды `ConfirmBooking`, `RejectBooking`, `CompleteBooking` и `CancelBooking` реализованы, но пока не подключены к HTTP.

## Запуск

Нужны .NET SDK 10 и Docker Desktop с Docker Compose.

Создайте локальный `.env` из шаблона и при необходимости замените значения:

```bash
cp .env.example .env
```

В Windows PowerShell:

```powershell
Copy-Item .env.example .env
```

Запуск:

```bash
docker compose up -d --build
```

Сервисы: API — http://localhost:8080, PostgreSQL — `localhost:15432`, Keycloak — http://localhost:18080, Seq — http://localhost:8081.

Keycloak стартует без готового realm. Для регистрации и входа нужно один раз настроить realm `bookify` и клиентов `bookify-auth-client` и `bookify-admin-client`. Секреты клиентов из `.env` (`KEYCLOAK_AUTH_CLIENT_SECRET` и `KEYCLOAK_ADMIN_CLIENT_SECRET`) должны совпадать с секретами этих клиентов в Keycloak. Миграции в Development применяются автоматически. Наполнение через `SeedDataExtensions` по умолчанию отключено: вызов `app.SeedData()` закомментирован.

Development-конфигурация рассчитана на Docker-сеть. При запуске API на хосте переопределите строки подключения и адреса Keycloak через user-secrets или переменные окружения.

## Тесты

Тестовые проекты находятся в каталоге `tests/` и подключены к `Bookify.slnx`:

| Проект | Что проверяет |
|---|---|
| `Bookify.Domain.UnitTests` | Доменные инварианты, value objects и доменные события. |
| `Bookify.Application.UnitTests` | Обработчики команд с подстановками NSubstitute. |
| `Bookify.Application.IntegrationTests` | Команды через MediatR на реальных PostgreSQL и Redis в Testcontainers. |
| `Bookify.Api.FunctionalTests` | HTTP-сценарии регистрации, входа и получения пользователя. |
| `Bookify.ArchitectureTests` | Направление зависимостей, именование и видимость типов. |

Запуск всех тестов:

```bash
dotnet test Bookify.slnx
```

В GitHub Actions те же restore, build и test выполняются при push и pull request — см. `.github/workflows/ci.yml`.

Unit- и architecture-тесты не требуют Docker. Интеграционным и функциональным тестам нужен запущенный Docker: Testcontainers поднимает PostgreSQL, Redis и Keycloak. В тестовых проектах есть собственный `.files/bookify-realm-export.json` для Keycloak; его клиентские секреты предназначены только для временных тестовых контейнеров.

## Ограничения и безопасность

- Нет ownership-проверок: например, `UserId` для бронирования передаётся в запросе.
- `EmailService` — заглушка, письма не отправляются.
- Минимальные API-эндпоинты из `BookingsEndpoints` не подключены; используется контроллерный вариант.
- Для локального запуска Keycloak realm настраивается вручную; готового импорта для Docker Compose нет.
- Секреты не хранятся в репозитории: локальные значения записываются в `.env`, который создаётся из `.env.example` и исключён из Git. Для реального окружения используйте собственные секреты и менеджер секретов.
