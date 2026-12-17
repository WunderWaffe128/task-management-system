# TaskManager

TaskManager — веб-приложение для работы над проектами в команде. Руководитель назначает исполнителей и сроки, а участники обновляют статусы задач на Kanban-доске.

## Возможности

- Регистрация с указанием должности и навыков. После входа можно создать организацию или подать заявку в существующую.
- Управление участниками и ролями, проектами, задачами и подзадачами.
- Kanban-доска с перетаскиванием карточек и подсветкой просроченных задач.
- Уведомления о дедлайнах, настройки профиля и оформления.
- Подсказки Groq в формах проекта и задачи. Предложенные поля можно отредактировать перед сохранением.
- Письма о назначении задач и восстановление пароля по одноразовому коду при настроенной почте.

## Структура проекта

| Проект | Назначение |
| --- | --- |
| `TaskManager.Core` | Сущности и связи предметной области |
| `TaskManager.Infrastructure` | EF Core, SQL Server, конфигурации и миграции |
| `TaskManager.Api` | ASP.NET Core Web API, DTO, JWT и серверные сервисы |
| `TaskManager.Client` | React, TypeScript и Vite |

Первые три этапа разработки сохранены в тегах [01 — C# и Domain](https://github.com/WunderWaffe128/task-management-system/tree/stage-01-domain), [02 — EF Core и SQL Server](https://github.com/WunderWaffe128/task-management-system/tree/stage-02-ef-core) и [03 — ASP.NET Core Web API](https://github.com/WunderWaffe128/task-management-system/tree/stage-03-web-api).

## Локальный запуск

Понадобятся .NET SDK 10 или новее с ASP.NET Core Runtime 10, SQL Server или SQL Server LocalDB, Node.js 24 LTS и pnpm 11.25.0. Для запуска из Visual Studio нужна версия с поддержкой .NET 10.

Выполните из корня репозитория в PowerShell 7. Пример использует LocalDB под Windows.

```powershell
npm install -g pnpm@11.25.0
dotnet tool install --global dotnet-ef --version 10.0.15

$jwtKey = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
dotnet user-secrets set "Jwt:SigningKey" $jwtKey --project TaskManager.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=TaskManagerFullDb;Trusted_Connection=True;TrustServerCertificate=True" --project TaskManager.Api

dotnet ef database update --project TaskManager.Infrastructure --startup-project TaskManager.Api -- --environment Development
```

Для первого запуска полной версии используйте новую базу `TaskManagerFullDb`. У снимка третьего этапа была отдельная объединённая миграция. Если SQL Server запущен отдельно, укажите его адрес в строке подключения.

На Windows запустите `Start-TaskManager.cmd`. Скрипт установит зависимости клиента, запустит API и Vite и откроет сайт. Для остановки используйте `Stop-TaskManager.cmd`.

Для запуска из Visual Studio сначала выполните `pnpm --dir TaskManager.Client install --frozen-lockfile`. Затем откройте `TaskManager.slnx`, выберите профиль `http` проекта `TaskManager.Api` и нажмите F5. SPA Proxy запустит клиент.

Для ручного запуска выполните команды в разных терминалах.

```powershell
dotnet run --project TaskManager.Api --launch-profile http
```

```powershell
pnpm --dir TaskManager.Client install --frozen-lockfile
pnpm --dir TaskManager.Client dev
```

Сайт открывается на [localhost:5173](http://localhost:5173). API слушает порт 5218, а схема OpenAPI доступна по адресу [localhost:5218/openapi/v1.json](http://localhost:5218/openapi/v1.json).

## Groq и почта

Локальные настройки хранятся в .NET User Secrets. Для Groq задайте ключ на стороне API.

```powershell
dotnet user-secrets set "Groq:ApiKey" "<ключ Groq>" --project TaskManager.Api
```

Для отправки писем настройте SMTP через `Email:Host`, `Email:Username`, `Email:Password` и `Email:FromEmail`. Для Gmail укажите `smtp.gmail.com` и адрес отправителя в обоих полях с почтой. Скрипт `Configure-Gmail.cmd` сохраняет пароль приложения. Для Brevo используйте `Configure-Brevo.cmd` и подтверждённый адрес отправителя.

После настройки почты включите восстановление пароля.

```powershell
$resetPepper = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
dotnet user-secrets set "PasswordReset:Pepper" $resetPepper --project TaskManager.Api
dotnet user-secrets set "PasswordReset:Enabled" "true" --project TaskManager.Api
```

Перезапустите API после изменения настроек. Код восстановления действует десять минут.

## Проверка сборки

```powershell
dotnet build TaskManager.slnx
pnpm --dir TaskManager.Client build
```
