<p align="center">
  <img src="TaskManager.Client/public/brand/taskmanager-favicon.svg" width="72" height="72" alt="Логотип TaskManager">
</p>

<h1 align="center">TaskManager</h1>

<p align="center">Проекты, задачи и дедлайны команды на одной доске</p>
<p align="center"><code>.NET 10</code> · <code>SQL Server</code> · <code>React</code> · <code>TypeScript</code></p>

<p align="center">
  <a href="#возможности">Возможности</a> ·
  <a href="#этапы-разработки">Этапы разработки</a> ·
  <a href="#запуск">Запуск</a> ·
  <a href="#структура">Структура</a>
</p>

![Kanban-доска TaskManager с шестью задачами демонстрационного проекта](docs/screenshots/kanban.jpg)

## Возможности

| Раздел | Что можно делать |
| --- | --- |
| **Команда** | Создавать организации, подавать и рассматривать заявки на вступление, назначать роли. |
| **Проекты и задачи** | Назначать исполнителей, ставить сроки и приоритеты, разбивать работу на подзадачи. |
| **Kanban-доска** | Перетаскивать карточки между колонками, видеть просроченные задачи и получать уведомления о дедлайнах. |
| **Подсказки Groq** | Заполнять черновик проекта или задачи по описанию и проверять предложенные поля перед сохранением. |
| **Профиль и оформление** | Загружать аватар, выбирать тему, цвет интерфейса и размер шрифта. |

## Этапы разработки

### 01 — C# и Domain

Доменная модель описывает предметную область на C#. `Organization` объединяет участников и проекты, `Project` содержит задачи, а `TaskItem` — подзадачи. В основе модели лежат классы, свойства и коллекции связанных сущностей.

[Тег этапа 01](https://github.com/WunderWaffe128/task-management-system/tree/stage-01-domain) · [Сущности в текущей версии](TaskManager.Core/Entities)

### 02 — EF Core и SQL Server

`TaskManagerDbContext` и наборы `DbSet` связывают доменную модель с SQL Server. Fluent API задаёт таблицы, ключи, связи и индексы. Миграции создают и обновляют схему базы данных.

[Тег этапа 02](https://github.com/WunderWaffe128/task-management-system/tree/stage-02-ef-core) · [Конфигурации и миграции](TaskManager.Infrastructure/Data)

### 03 — ASP.NET Core Web API

REST-контроллеры принимают DTO и используют серверные сервисы. После входа клиент получает JWT для обращения к защищённым маршрутам. API проверяет роли и принадлежность к организации при создании, просмотре, изменении и удалении проектов, задач и подзадач. Через API также обрабатываются заявки на вступление и изменения в составе команды.

[Тег этапа 03](https://github.com/WunderWaffe128/task-management-system/tree/stage-03-web-api) · [Контроллеры](TaskManager.Api/Controllers)

### 04 — React, TypeScript и Kanban

Интерфейс работает на React и TypeScript со сборкой Vite. После входа пользователь выбирает проект, видит карточки в колонках «Нужно сделать», «В работе» и «Готово» и может менять статус перетаскиванием. На карточках видны приоритет, срок, исполнитель и прогресс подзадач. Просроченные задачи подсвечиваются.

В интерфейсе также есть экраны регистрации и команды, настройки профиля и оформления.

[Код клиента](TaskManager.Client)

<details>
<summary>Экран входа</summary>

![Экран входа TaskManager](docs/screenshots/login.jpg)

</details>

### 05 — Интеграция Groq

В формах создания проекта и задачи есть блок «Заполнить с Groq». Пользователь вводит тему, сервер запрашивает черновик у Groq, а клиент подставляет результат в поля формы. Перед сохранением поля можно изменить.

- **Для проекта** предлагаются название, описание и даты.
- **Для задачи** предлагаются описание, срок, приоритет, оценка времени, подзадачи и исполнитель из участников организации. При подборе учитываются навыки и число открытых задач.

[Контроллер подсказок](TaskManager.Api/Controllers/AiController.cs) · [Сервис Groq](TaskManager.Api/Services/GroqService.cs)

![Форма новой задачи с введённой темой для Groq](docs/screenshots/groq-task.jpg)

## Запуск

### 1. Установите зависимости

Понадобятся .NET SDK 10 или новее с ASP.NET Core Runtime 10, SQL Server или LocalDB, Node.js 24 LTS и PowerShell 7. Выполните команды из корня репозитория.

```powershell
npm install -g pnpm@11.25.0
dotnet tool install --global dotnet-ef --version 10.0.15
```

### 2. Настройте API и базу

Пример создаёт новую базу `TaskManagerFullDb` в LocalDB. Для отдельного экземпляра SQL Server замените строку подключения.

```powershell
$jwtKey = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
dotnet user-secrets set "Jwt:SigningKey" $jwtKey --project TaskManager.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=TaskManagerFullDb;Trusted_Connection=True;TrustServerCertificate=True" --project TaskManager.Api

dotnet ef database update --project TaskManager.Infrastructure --startup-project TaskManager.Api -- --environment Development
```

У версии из тега `stage-03-web-api` отдельная объединённая миграция. Для полной версии используйте новую базу.

### 3. Откройте приложение

В Windows запустите [Start-TaskManager.cmd](scripts/Start-TaskManager.cmd). Он установит зависимости клиента, запустит API и Vite и откроет сайт. Для остановки используйте [Stop-TaskManager.cmd](scripts/Stop-TaskManager.cmd).

| Адрес | Назначение |
| --- | --- |
| [localhost:5173](http://localhost:5173) | Веб-приложение |
| [localhost:5218/openapi/v1.json](http://localhost:5218/openapi/v1.json) | Схема API в режиме Development |

<details>
<summary>Запуск из Visual Studio</summary>

Выполните `pnpm --dir TaskManager.Client install --frozen-lockfile`. Откройте `TaskManager.slnx` в Visual Studio с поддержкой .NET 10, выберите профиль `http` проекта `TaskManager.Api` и нажмите F5. Клиент запустится через SPA Proxy.

</details>

<details>
<summary>Запуск вручную</summary>

В первом терминале запустите API.

```powershell
dotnet run --project TaskManager.Api --launch-profile http
```

Во втором терминале запустите клиент.

```powershell
pnpm --dir TaskManager.Client install --frozen-lockfile
pnpm --dir TaskManager.Client dev
```

</details>

### Подключение Groq

Для подсказок в формах сохраните ключ Groq в локальных .NET User Secrets и перезапустите API.

```powershell
dotnet user-secrets set "Groq:ApiKey" "<ключ Groq>" --project TaskManager.Api
```

## Структура

| Путь | Содержимое |
| --- | --- |
| [TaskManager.Api](TaskManager.Api) | REST-контроллеры, DTO, JWT и серверные сервисы |
| [TaskManager.Client](TaskManager.Client) | Интерфейс на React и TypeScript, сборка Vite |
| [TaskManager.Core](TaskManager.Core) | Сущности и связи предметной области |
| [TaskManager.Infrastructure](TaskManager.Infrastructure) | EF Core, конфигурации SQL Server и миграции |
| [scripts](scripts) | Команды запуска и остановки для Windows |
| [docs](docs) | Описание проекта |
| [TaskManager.slnx](TaskManager.slnx) | Решение Visual Studio |

Для проверки сборки выполните команды из корня репозитория.

```powershell
dotnet build TaskManager.slnx
pnpm --dir TaskManager.Client install --frozen-lockfile
pnpm --dir TaskManager.Client build
```
