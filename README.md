# TaskManager

Учебная система управления проектами и задачами на **.NET 10**, **ASP.NET Core Web API**, **Entity Framework Core** и **SQL Server**.

В этой ветке опубликованы только этапы 01–03 серверной части. React-интерфейс, Kanban-доска и интеграция с ИИ намеренно пока не включены.

## Этапы разработки

### 01 — C# и Domain

- сущности предметной области;
- классы, свойства и связи между объектами;
- принципы ООП;
- коллекции и навигационные свойства;
- модели пользователей, ролей, организаций, проектов, задач, подзадач и комментариев.

### 02 — EF Core и SQL Server

- `DbContext` и наборы `DbSet`;
- Fluent API-конфигурации сущностей;
- первичные и внешние ключи, индексы и ограничения;
- миграции EF Core;
- подключение к SQL Server.

### 03 — ASP.NET Core Web API

- REST-контроллеры и DTO;
- регистрация и вход пользователей;
- JWT-аутентификация и проверка ролей;
- CRUD для проектов, задач и подзадач;
- организации, заявки на вступление и управление командой;
- профили, уведомления и валидация входных данных;
- сервисы хеширования паролей и формирования JWT.

## Структура решения

```text
TaskManager.Api             ASP.NET Core Web API, контроллеры, DTO и сервисы
TaskManager.Core            доменные сущности
TaskManager.Infrastructure  EF Core, DbContext, конфигурации и миграции
docs                        описание проекта
```

Зависимости направлены от API и Infrastructure к Core. Доменный проект не зависит от Web API и базы данных.

## Запуск

Требования: .NET 10 SDK и SQL Server.

1. Клонировать репозиторий.
2. Настроить локальные секреты:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=TaskManagerDb;Trusted_Connection=True;TrustServerCertificate=True" --project TaskManager.Api
dotnet user-secrets set "Jwt:SigningKey" "BASE64_KEY" --project TaskManager.Api
```

3. Применить миграции и запустить API:

```powershell
dotnet ef database update --project TaskManager.Infrastructure --startup-project TaskManager.Api
dotnet run --project TaskManager.Api
```

OpenAPI-документ доступен в режиме разработки. Секреты и реальные строки подключения в репозиторий не добавляются.

## Следующие этапы

- 04 — React + TypeScript и Kanban-доска;
- 05 — интеграция ИИ для генерации проектов и задач.
