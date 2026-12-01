# HelpDesk — Информационная система «Учёт заявок на ремонт оборудования»

Лабораторная работа: **«Разработка, отладка и тестирование клиент-серверного приложения на C# (Visual Studio 2022) с СУБД PostgreSQL»**.

## Структура решения (`HelpDesk.sln`)

- **`HelpDesk.Core`** — доменные модели (`Ticket`, `Employee`, `Equipment`, `StatusHistory`, `TicketComment`), доменные исключения (`DomainException`, `NotFoundException`), интерфейсы репозиториев и `IClock`, бизнес-сервисы (`TicketService`, `SlaCalculator`, `StatusTransitionValidator`).
- **`HelpDesk.Data`** — слой доступа к данным на базе `Npgsql` + `Dapper` (параметризованные SQL-запросы, транзакции, фильтрация `is_deleted = FALSE`).
- **`HelpDesk.App`** — веб-приложение ASP.NET Core MVC (.NET 8) с формами списка заявок и фильтрами, создания/редактирования, смены статуса, комментариев, справочников оборудования и сотрудников и экраном отчётов SLA.
- **`HelpDesk.Tests.Unit`** — модульные тесты на базе `xUnit` + `FluentAssertions` (50 тестов, паттерн AAA, `[Fact]` / `[Theory]` / `[InlineData]` / `[MemberData]`, ручные `Fake`-репозитории, детерминированный `FixedClock`).
- **`db/`** — скрипты `schema.sql` и `seed.sql` для развёртывания БД PostgreSQL 15+.
- **`docs/`** — ER-диаграмма (`er-diagram.png`) и схема архитектуры (`architecture.png`).

## Быстрый старт

1. Развернуть БД `helpdesk` в PostgreSQL:
   ```bash
   psql -U postgres -c "CREATE DATABASE helpdesk;"
   psql -U postgres -d helpdesk -f db/schema.sql
   psql -U postgres -d helpdesk -f db/seed.sql
   ```
2. Настроить строку подключения через `dotnet user-secrets` (пароли не хранятся в Git):
   ```bash
   dotnet user-secrets init --project HelpDesk.App
   dotnet user-secrets set "ConnectionStrings:HelpDesk" "Host=localhost;Port=5432;Database=helpdesk;Username=postgres;Password=postgres" --project HelpDesk.App
   ```
3. Запустить модульные тесты:
   ```bash
   dotnet test
   ```
4. Запустить приложение:
   ```bash
   dotnet run --project HelpDesk.App
   ```
