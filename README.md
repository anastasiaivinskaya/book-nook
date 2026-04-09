# BookNook (Задание 1, ЯЗИМЕП II)

Веб-приложение на C# для бронирования библиотечных ресурсов:
- читательские столы;
- редкие книги;
- комнаты книжного клуба.

Проект реализует требования задания:
- HTTP API;
- валидация и обработка ошибок;
- логирование;
- БД SQLite;
- архитектура `Controller -> Service -> Repository`;
- DTO;
- ООП (инкапсуляция, абстракция, наследование);
- базовые тесты.

## Стек
- ASP.NET Core Web API (.NET 8)
- EF Core + SQLite
- Swagger/OpenAPI
- xUnit

## Запуск
1. Установить .NET SDK 8:
   - [https://dotnet.microsoft.com/download/dotnet/8.0](https://dotnet.microsoft.com/download/dotnet/8.0)
2. В корне проекта выполнить:
   - `cd BookNook`
   - `dotnet restore`
   - `dotnet run`
3. Открыть в браузере:
   - `http://localhost:5000/` или `https://localhost:5001/`
   - Swagger: `/swagger`

## API
- `POST /api/auth/register` — регистрация
- `POST /api/auth/login` — вход
- `GET /api/resources` — список ресурсов
- `POST /api/resources` — создать ресурс (только `Admin`)
- `POST /api/bookings` — создать бронь
- `PUT /api/bookings/{id}` — изменить бронь
- `DELETE /api/bookings/{id}` — отменить бронь

## Аутентификация
После регистрации или входа вернется `token`.  
Для защищенных методов передавайте заголовок:
`Authorization: Bearer <token>`

## Бизнес-правила
- Проверка пересечений по времени для каждого ресурса.
- Лимит: не более 2 бронирований в день на пользователя.
- Лимит: не более 1 брони редкой книги в неделю.
- Ресурс `RareBook` требует подтвержденного читательского билета.
- Для `ClubRoom` обязателен `Purpose`.
- Поддержка повторяющихся бронирований (`RecurringWeeks`).

## Архитектура
- `BookNook/Controllers` — API-контроллеры.
- `BookNook/Services` — бизнес-логика и правила.
- `BookNook/Repositories` — доступ к данным.
- `BookNook/Domain` — доменные сущности и ООП-модель.
- `BookNook/DTOs` — контракты API.
- `BookNook/Middleware` — глобальная обработка ошибок и авторизация по токену.

## Тесты
Выполнить:
- `cd BookNook.Tests`
- `dotnet test`
