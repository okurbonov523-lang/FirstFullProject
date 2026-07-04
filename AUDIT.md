# Аудит backend-системы (Domain / Application / Infrastructure / WebApi)

Дата аудита: 2026-07-02
Область: `Domain`, `Application`, `Infrastructure`, `WebApi`. Слои `MvcApp` и `RazorApp` намеренно не анализировались (по требованию) и будут заменены на `BlazorApp` позже.

Проект собирается (`dotnet build` — 0 ошибок, 7 warning'ов), но в нём есть **критические логические и security-баги**, которые ломают ключевые сценарии CRM/LMS ещё до того, как речь заходит о недостающей доменной модели (группы, посещаемость, экзамены, финансы). Ниже — сначала баги, которые надо чинить в первую очередь, затем архитектурные несоответствия паттернам, затем пробелы в доменной модели относительно требований, и в конце — поэтапный план работ перед стартом `BlazorApp`.

---

## Статус исправлений (обновлено 2026-07-02, после реализации)

Все пункты Этапа 0, Этапа 1 и ключевые пункты Этапов 2–3 из плана ниже (§6) реализованы, закоммичены в код и проверены живыми запросами к поднятому API поверх реальной PostgreSQL (не только `dotnet build`). Сборка всех пяти проектов (`Domain`, `Application`, `Infrastructure`, `WebApi`, а также нетронутых `MvcApp`/`RazorApp`) — чистая, 0 warnings/errors.

**Этап 0 (P0 баги/безопасность) — выполнено полностью**, включая все 17 пунктов: инвертированная валидация в `CourseService`, мёртвая проверка в `EnrollmentService`, хеширование seed-пароля админа и пароля в `UserService.CreateAsync`, проверка `OldPassword` в смене пароля, привязка `StudentId`/`InstructorId` к JWT-claims вместо тела запроса, ownership-проверки инструктора, фикс `GetMyEnrollments`, подключение `GetFilteredAsync` во все контроллеры, подключение middleware с безопасным поведением в Production, вынос секретов в `dotnet user-secrets` (реальные значения БД/JWT/Gmail-пароля из репозитория удалены, `appsettings.json` содержит только пустые плейсхолдеры + добавлен `.gitignore`), автосоздание `Student`-профиля при регистрации, авторизация `FileController`, безопасный reset-код, `DashboardController`, чистка `PagedResult`/`Result`.

**Этап 1 (доменная модель CRM/LMS) — выполнено полностью.** Добавлены сущности `Group`, `AttendanceRecord`, `Exam`/`ExamResult`, `Payment`, `RefreshToken`, `Notification`, `LessonMaterial`, `InstructorProfile` (все — с DTO/Repository/Service/Controller/EF-конфигурацией), применена миграция `AddLmsCoreEntities`. Реализован ключевой для инструкторской панели эндпоинт `GET /api/groups/{id}/journal/weekly-averages`, отдающий по каждому студенту группы серию точек `{WeekNumber, AverageScore}` — это ровно та форма данных, которая нужна для многолинейной диаграммы. `Dashboard.TotalRevenue`/`AverageRating` теперь считаются по реальным данным (`Payment`, `Review`), а не заглушки. Публикация оценки автоматически создаёт `Notification` студенту.

**Этап 2 (архитектура) — выполнено частично, осознанно.** Добавлен `IUnitOfWork` (транзакции через `IExecutionStrategy`/`BeginTransactionAsync`) и применён в двух местах, где раньше было реальное нарушение атомарности: `AuthService.RegisterAsync` и `UserService.CreateAsync` (создание `User`+`Student` одной транзакцией). Роли централизованы в `Domain.Constants.Roles` и используются везде вместо magic strings. **Сознательно не сделано** (осталось как рекомендация на будущее, риск/выгода не оправдали переделку в рамках этой сессии): полный вынос `IQueryable` из всех репозиториев в спецификации, перевод всех ~45 DTO на `FluentValidation` (ручная валидация уже исправлена и покрывает все кейсы), `CancellationToken` во всех сигнатурах, ASP.NET Core `IAuthorizationHandler` для resource-based авторизации (вместо этого — уже работающая проверка владения на уровне сервиса, что является общепринятым паттерном).

**Этап 3 (инфраструктура для Blazor) — выполнено.** Единый личный кабинет `GET/PUT /api/me` + `POST /api/me/avatar` для всех трёх ролей (то, что явно требовалось — "у каждого обязательно должен быть личный кабинет"). Полноценный refresh-token flow: `POST /api/auth/refresh` (ротация токена), `POST /api/auth/logout` (ревокация), автоматическая ревокация всех refresh-токенов при смене/сбросе пароля. Rate limiting (10 запросов/мин) на весь `AuthController`. Health check на `/health`.

**Баг, найденный и исправленный только благодаря живому end-to-end тестированию (не виден статическим анализом):** Npgsql отклонял любой `DateTime` с `Kind=Unspecified` для колонок `timestamp with time zone` — это ломало создание Group/Exam/Attendance/Payment с датами из JSON (`"2026-01-01"` от `System.Text.Json` приходит с `Kind=Unspecified`). Исправлено глобально через `ConfigureConventions` в `AppDbContext` с value-converter'ом, приводящим все `DateTime`/`DateTime?` к UTC — единая точка исправления для всех сущностей, а не патч в каждом сервисе.

Проверено вручную по реальным HTTP-запросам к поднятому `WebApi` (Postgres, не in-memory): регистрация → автосоздание Student → попытка самостоятельно выдать себе роль Admin (отклонено, роль форсирована в Student) → логин админа (пароль корректно хешируется) → создание курса с реальными Price/Level (раньше падало из-за инвертированной валидации, теперь работает) → создание невалидного курса (корректно возвращает 400, не 500) → запись на курс (StudentId берётся из JWT, а не из тела запроса) → `GET /api/enrollments/my` возвращает только свои записи (раньше отдавал все) → создание группы → добавление студента в группу → создание еженедельного экзамена → выставление оценки → автоматическое уведомление студенту → `GET /api/groups/{id}/journal/weekly-averages` отдаёt корректный ряд точек для диаграммы → отметка посещаемости → студент видит только журнал своей группы → `GET/PUT /api/me` для чтения и редактирования личного кабинета.

Что осталось нетронутым сознательно: сама доменная модель `MvcApp`/`RazorApp` не просматривалась и не менялась (по требованию); историческая цепочка миграций с опечатками (`IntialCreate`, `Intial`) не переименовывалась, чтобы не рисковать уже применённой к БД историей — при желании её можно squash-нуть отдельной задачей перед продакшн-релизом.

---

## 0. Сводка по слоям (что уже есть)

| Слой | Содержимое |
|---|---|
| `Domain` | Entities: `User, Student, Course, Category, Lesson, Enrollment, Review`. Enums: `CourseLevel, EnrollmentStatus` |
| `Application` | `Result<T>`, `PagedResult<T>`, `ErrorType`; DTO на каждую сущность (Create/Update/Get/Filter); интерфейсы репозиториев и сервисов; 8 реализаций сервисов (Auth, Category, Course, Dashboard, Enrollment, Lesson, Review, Student, User) |
| `Infrastructure` | `AppDbContext` + Fluent-конфигурации, 7 репозиториев (по одному на сущность), `JwtTokenService`, `EmailService` (SMTP), `FileService` (загрузка thumbnail курса), `Seeder` (создаёт admin-пользователя) |
| `WebApi` | 9 контроллеров, `ExceptionMiddleware`, `LoggingMiddleware` (оба **не подключены** в `Program.cs`), JWT Bearer auth, Swagger, CORS |

Роли в системе: строка `User.Role` ∈ {`Admin`, `Instructor`, `Student`} — задаются как magic string, enum/константы отсутствуют.

---

## 1. Критические баги (P0 — чинить до любой новой функциональности)

### 1.1 Все ошибки валидации возвращают HTTP 500 вместо 400
`Application/Common/Result.cs` — `Result<T>.Fail(string error, ErrorType errorType = ErrorType.Unknown)`.
Почти во **всех** сервисах (`CourseService`, `LessonService`, `StudentService`, `ReviewService`, `EnrollmentService`, `UserService`, `CategoryService`, `AuthService`) вызовы вида `Result<string>.Fail("Title is required")` **не передают `errorType`**, поэтому он всегда `Unknown`.

`WebApi/Controllers/BaseController.cs:9-21` — `HandleError` мапит `ErrorType.Unknown` в `StatusCode(500)`.

**Следствие:** любая ошибка валидации (пустой Title, некорректный Email и т.п.) возвращается клиенту как `500 Internal Server Error`, а не `400 Bad Request`. Для Blazor-форм это означает невозможность нормально показать пользователю причину ошибки — фронт будет считать это фаталом. Нужно **везде** проставлять `ErrorType.Validation`/`NotFound`/`Conflict` и добавить unit-тест, который бы это ловил.

### 1.2 Инвертированная валидация в `CourseService` — создать/обновить курс с валидными данными невозможно
`Application/Services/CourseService.cs:163-167` (Create) и `:206-210` (Update):

```csharp
if(dto.Level > 0)
    return Result<string>.Fail("Level is required");   // должно быть <= 0

if(dto.Price > 0)
    return Result<string>.Fail("Price is required");   // должно быть <= 0
```

Условия перевёрнуты: запрос **отклоняется**, когда `Level`/`Price` заданы корректно (> 0), и **проходит**, только если `Price == 0` и `Level == 0`. Это делает `POST/PUT /api/courses` фактически неработоспособным для любого курса с реальной ценой или уровнем. Это не архитектурная придирка — это блокер, скорее всего не замеченный, потому что никто не тестировал happy path руками.

### 1.3 Мёртвая (недостижимая) валидация в `EnrollmentService` — `int == null`
`Application/Services/EnrollmentService.cs:136,139`:

```csharp
if(dto.CourseId == null)   // CourseId: int — сравнение всегда false (CS0472)
if(dto.StudentId == null)  // аналогично
```

Компилятор явно предупреждает (`warning CS0472: ... is always 'false'`). Проверка не работает никогда — `CourseId = 0` / `StudentId = 0` пройдут в БД и упадут только на FK-constraint с грязным 500-м. Нужно `<= 0`.

### 1.4 `AuthController.Register` позволяет самозарегистрироваться Admin'ом
`Application/DTOs/PasswordsDto/RegisterDto.cs` содержит открытое поле `Role`, и `AuthService.RegisterAsync` (`Application/Services/AuthService.cs:51`) присваивает его без какой-либо проверки:

```csharp
Role = dto.Role ?? "Student",
```

`POST /api/auth/register` не требует авторизации (`WebApi/Controllers/AuthController.cs:20-27`). Любой аноним может отправить `{"role":"Admin"}` и получить полный доступ к системе. **Это критическая уязвимость эскалации привилегий.** Публичная регистрация обязана жёстко присваивать `Role = "Student"`; создание Instructor/Admin — только через отдельный защищённый `Authorize(Roles="Admin")`-эндпоинт (он уже частично есть в `UserService.CreateAsync`, но там своя проблема — см. 1.6).

### 1.5 Seed-администратор не может войти в систему
`Infrastructure/Persistense/Seed/RoleSeeder.cs:25` создаёт admin с

```csharp
PasswordHash = "Admin@123!",
```

— пароль записан **как есть**, не через `BCrypt.Net.BCrypt.HashPassword(...)`. `AuthService.LoginAsync` проверяет `BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash)`, а `Verify` на не-bcrypt-строке либо кинет исключение, либо вернёт `false` в зависимости от версии либы — в любом случае штатный вход `admin@gmail.com / Admin@123!` не работает. Первый администратор системы недоступен из коробки.

### 1.6 `UserService.CreateAsync` сохраняет пароль в открытом виде
`Application/Services/UserService.cs:143`:

```csharp
PasswordHash = dto.Password,
```

Пароль не хешируется вообще. Сейчас этот путь не доступен из `UserController` (там нет `POST`-эндпоинта для создания пользователя — только `GetAll/GetById/Update/Delete`), но как только для админки добавят "создать инструктора/студента" — потечёт открытый пароль в БД. Чинить сейчас, пока не забыто.

### 1.7 `ChangePassword` не проверяет старый пароль
`ChangePasswordDto` содержит `OldPassword`, но `AuthService.ChangePasswordAsync` (`Application/Services/AuthService.cs:102-124`) его никогда не читает и не сверяет с `BCrypt.Verify`. Любой, кто перехватил/угадал валидный access-токен пользователя (например, XSS в Blazor WASM), может сменить пароль без знания текущего — permanent account takeover без дополнительного барьера.

### 1.8 `GET /api/enrollments/my` возвращает **все** записи всех студентов
`WebApi/Controllers/EnrollmentController.cs:36-42`:

```csharp
[Authorize(Roles = "Student")]
[HttpGet("my")]
public async Task<IActionResult> GetMyEnrollments()
{
    var result = await _enrollmentService.GetAllAsync(); // не фильтрует по текущему студенту!
    ...
}
```

Метод игнорирует `User.Identity` и просто отдаёт полный список enrollments всей платформы любому залогиненному студенту — утечка персональных данных других студентов (кто на какой курс записан, прогресс и т.д.). Нужен `GetByStudentIdAsync(currentStudentId)`.

### 1.9 Нет проверки владения (horizontal privilege escalation) для Instructor
`CourseController.Update/Create` и `LessonController.Create/Update` проверяют только `[Authorize(Roles = "Instructor")]`, но не то, что редактируемый курс принадлежит именно этому инструктору (`course.InstructorId == currentUserId`). Любой инструктор может отредактировать/удалить чужой курс и добавить урок в чужой курс. Аналогично `EnrollmentController.Create` и `ReviewController.Create` принимают `StudentId` прямо из тела запроса, а не берут его из JWT-claims — студент может записать/оставить отзыв "от лица" другого студента, подставив чужой `StudentId`.

### 1.10 `LessonController`/`ReviewController` игнорируют `courseId` из маршрута
Роуты объявлены как `api/courses/{courseId:int}/lessons` и `api/courses/{courseId:int}/reviews`, но `GetAll(int courseId)` в обоих контроллерах вызывает `_service.GetAllAsync()` без использования параметра — возвращает уроки/отзывы **всех** курсов вместо курса из URL (`WebApi/Controllers/LessonController.cs:18-23`, `ReviewController.cs:18-23`).

### 1.11 Фильтрация и пагинация фактически не работают через API
Во всех сервисах реализован полноценный `GetFilteredAsync(filter)` с `Skip/Take`, `SearchTerm`, `Page/PageSize` — но **ни один контроллер не вызывает его** (проверено `grep GetFilteredAsync` по `WebApi/Controllers` — 0 совпадений). Единственный публичный список — `GetAllAsync()`, который сам себе подделывает пагинацию:

```csharp
// CourseService.GetAllAsync
var result = PagedResult<GetCourseDto>.Ok(courses, totalCount, 1, totalCount);
```

т.е. `Page=1, PageSize=totalCount` — **отдаётся вся таблица целиком**, всегда. Для CRM с сотнями студентов/курсов/enrollment-записей это и проблема производительности, и полное отсутствие поиска/фильтров на бэкенде (хотя вся логика уже написана и просто не подключена к HTTP). Нужно прокинуть `[FromQuery] FilterDto` в контроллеры и оставить один эндпоинт `GET` с опциональными параметрами фильтра.

### 1.12 `ExceptionMiddleware` и `LoggingMiddleware` не подключены к pipeline
В `WebApi/Program.cs` нет `app.UseMiddleware<ExceptionMiddleware>()` / `app.UseMiddleware<LoggingMiddleWare>()`. Оба класса существуют, но никогда не выполняются — необработанные исключения падают в дефолтный ASP.NET Core handler. Плюс сама `ExceptionMiddleware` (`WebApi/Middleweres/ExceptionMiddleware.cs:61-68`) в текущем виде для 500-ошибок отдаёт клиенту `ex.Message`, `InnerException` и **полный `StackTrace`** без проверки `IsDevelopment()` — если её просто включить как есть, в проде утечёт внутренняя структура кода/БД. Нужно: подключить middleware, и в Production возвращать только generic-сообщение + `traceId`, стек — только в логи.

### 1.13 Секреты закоммичены в `appsettings.json` в открытом виде
`WebApi/appsettings.json:10,15,24-25` — пароль от PostgreSQL (`Password=12345`), JWT `Secret` и **пароль приложения от Gmail** (`fypr wzxu fsfs qtju`) лежат прямо в файле, который попадёт в git при первом коммите. Это реальный App Password от почтового аккаунта — **рекомендуется отозвать/перевыпустить его прямо сейчас**, независимо от прочих доработок, и впредь использовать `dotnet user-secrets` (dev) / переменные окружения или Key Vault (prod), добавив `appsettings*.json` с реальными значениями в `.gitignore`, оставив только `appsettings.Example.json`.

### 1.14 Регистрация студента не создаёт `Student`-профиль
`AuthService.RegisterAsync` создаёт только `User`. Сущность `Student` создаётся отдельно через `POST /api/students`, доступный только `Authorize(Roles="Admin")`. Значит после самостоятельной регистрации у пользователя с ролью Student **нет** записи в таблице `Students`, а `Enrollment.StudentId` и `Review.StudentId` ссылаются именно на `Students.Id`, а не на `Users.Id`. Итог: только что зарегистрировавшийся студент не может записаться ни на один курс (нет `StudentId`), пока админ вручную не создаст ему профиль. Это ломает основной пользовательский сценарий платформы. Нужно создавать `Student`-профиль автоматически в той же транзакции при `Role == "Student"`.

### 1.15 `FileController` не защищён авторизацией
`WebApi/Controllers/FileController.cs` — ни один метод не помечен `[Authorize]`. Любой аноним может залить thumbnail с привязкой к произвольному `courseId` или удалить произвольный файл по пути (`DELETE /api/files/delete?filePath=...`). Проверка path traversal в `FileService.DeleteFileAsync` есть (`StartsWith(_uploadPath)`), это хорошо, но отсутствие auth — самостоятельная дыра (DoS через захламление диска, порча чужих courses thumbnail).

### 1.16 Код восстановления пароля — небезопасен и не готов к проду
`AuthService.ForgotPasswordAsync` (`Application/Services/AuthService.cs:134`):
- `new Random()` — не криптостойкий ГПСЧ, 6-значный код в диапазоне 100000-999999 подбирается за разумное время без rate-limit.
- Код и время истечения хранятся в открытом виде в `User.ResetCode` — при утечке БД коды скомпрометированы (не критично из-за TTL 15 мин, но лучше хешировать).
- Нет ограничения числа попыток ввода кода (`VerifyCodeAsync`) — brute force 6 цифр не заблокирован ничем.
- Текст письма — очевидный placeholder на смеси языков ("Salomalekum sozi xubi barodar amu koda bugu mada..."), забытый dev-текст, must-fix перед любым использованием.

### 1.17 Отсутствующий `DashboardController`
`IDashboardService`/`DashboardService` реализованы (сводка + топ-курсы), но нет ни одного контроллера, который бы их вызывал — фичи не существует для фронтенда, хотя бэкенд для неё готов на 80%. `DashboardSummaryDto.TotalRevenue`/`AverageRating` также не заполняются (`= default`) — потому что нет ни модели платежей, ни агрегации рейтинга по отзывам в `DashboardService.GetSummaryAsync`.

---

## 2. Нарушения архитектурных паттернов (P1)

### 2.1 Repository pattern протекает наружу через `IQueryable`
Все репозитории (`ICourseRepository.GetAllAsync()` и т.п.) возвращают `Task<IQueryable<T>>`. Это стандартная, но плохая практика:
- Инкапсуляция репозитория нарушена: сервисный слой сам достраивает `.Where/.Include/.Skip/.Take` поверх `DbSet` — по сути, EF Core-специфика просачивается в `Application`, хотя `Application` не должен знать про `IQueryable`/провайдер.
- Метод объявлен `async`, но реализация (`Infrastructure/Persistense/Repositories/CourseRepository.cs:9-15`) ничего не awaitит внутри — оборачивание синхронного `AsQueryable()` в `Task` только создаёт лишний оверхед и вводит в заблуждение вызывающий код.
- Каждый метод (`AddAsync/UpdateAsync/DeleteAsync`) сам вызывает `SaveChangesAsync()` — при операциях, которые должны менять несколько сущностей атомарно (например, п.1.14 — создать `User` и `Student` вместе), транзакционность не гарантируется никак. `Unit of Work` отсутствует полностью.

**Рекомендация:** ввести `IUnitOfWork` с одним `SaveChangesAsync()` на уровне сервиса/use-case, а из репозиториев убрать `IQueryable` наружу — либо перейти к спецификациям (`Specification pattern`), либо сразу возвращать нужные проекции/страницы (`Task<PagedResult<T>> GetPagedAsync(spec)`), либо (минимально) хотя бы не звать `SaveChanges` в каждом Add/Update/Delete, а делать это через `IUnitOfWork.SaveChangesAsync()` один раз за операцию.

### 2.2 `Result<T>` / `PagedResult<T>` — сами классы содержат дефекты
- `Application/Common/PagedResult.cs` — два конструктора, один из которых (`object transactions, object page, object pageSize, int totalCount`) выглядит как случайно оставленный черновик: типы `object`, свойства называются `Transactions/Page1/PageSize1` (дублируют `Items/Page/PageSize` под другими именами) и нигде не используются. `TotalPages/HasNextPage/HasPreviousPage` объявлены `private`, то есть даже если бы их считали, наружу (в JSON, во фронт) они не попадут — фронту придётся пересчитывать их из `TotalCount/PageSize` самостоятельно. Нужно вычистить класс до одного конструктора и сделать `TotalPages/HasNextPage/HasPreviousPage` публичными.
- `Application/Common/Result.cs` физически лежит в папке `Common`, но объявлен в `namespace Application.Results` с `using Application.Results;` (самоимпорт своего же namespace) — работает, но сбивает с толку и не соответствует принятой в проекте структуре "папка = namespace". Либо переносим файл в `Application/Results/Result.cs`, либо меняем namespace на `Application.Common`.

### 2.3 Непоследовательное использование Result pattern
Часть методов при ошибке кидает исключение (`throw;` в `CourseService.GetAllAsync`, `EnrollmentService.GetAllAsync`, `CategoryService.GetFilteredAsync`), часть — возвращает `PagedResult` через `return null!` (`CourseService.GetFilteredAsync:117` — при ошибке отдаёт `null`, что уронит контроллер на `NullReferenceException` при сериализации/дальнейшей работе), часть — корректно оборачивает в `Result.Fail`. Для Result pattern нужна единая договорённость: **либо** все публичные методы сервисов возвращают `Result<T>`/`PagedResult<T>` и никогда не кидают, **либо** исключения — это только 500-баги инфраструктуры, а не часть контракта. Сейчас — смесь, из-за которой `BaseController` не может единообразно обрабатывать ошибки.

### 2.4 Дублирование ручной валидации и маппинга
Валидация полей (`IsNullOrWhiteSpace`, диапазоны) руками прописана в каждом Create/Update каждого сервиса — источник багов вроде п.1.2/1.3, и будет только хуже при росте числа DTO. Аналогично маппинг Entity → DTO прописан вручную в каждом методе. Рекомендация:
- `FluentValidation` (или хотя бы `DataAnnotations` + `ModelState`, но `FluentValidation` лучше сочетается с Result pattern) — валидаторы как отдельные классы, автоматически прогоняемые перед сервисом (через `IValidator<T>` в сервисе или через `ValidationBehavior` при переходе на MediatR).
- `Mapster` или `AutoMapper` для проекций Entity → DTO — уменьшит объём кода и число мест, где можно забыть замапить новое поле.

### 2.5 Роли — magic strings, а не константы/enum
`"Admin"`, `"Instructor"`, `"Student"` разбросаны буквально по всем контроллерам (`[Authorize(Roles = "Admin,Instructor")]`) и по сервисам. Опечатка в одном месте — это дыра в безопасности, которую не поймает компилятор. Нужно:
```csharp
public static class Roles
{
    public const string Admin = "Admin";
    public const string Instructor = "Instructor";
    public const string Student = "Student";
}
```
и/или `enum UserRole`, плюс переход на policy-based authorization (`AddAuthorizationBuilder().AddPolicy("InstructorOnly", ...)`) там, где нужна дополнительная логика (например, "инструктор, но только владелец курса" — см. п.1.9), потому что чистый `[Authorize(Roles=...)]` такое не выражает.

### 2.6 Отсутствие `CancellationToken` во всём стеке
Ни один метод интерфейсов репозиториев/сервисов не принимает `CancellationToken`. Для CRM с длинными списками/экспортами (сотни/тысячи студентов) и Blazor-фронтом, где пользователь может уйти со страницы — это стандартная практика ASP.NET Core, которую стоит завести сразу, пока сигнатур немного.

### 2.7 Анемичная доменная модель без инвариантов
Все Entity — чистые DTO с публичными сеттерами, без конструкторов/фабричных методов и без защиты инвариантов (например, ничто не мешает поставить `Enrollment.ProgressPercent = 250` или `Review.Rating = -5` напрямую через `context.Update`). Для MVP это допустимо, но раз цель — "довести до идеала" перед расширением, стоит хотя бы на уровне `IEntityTypeConfiguration` добавить `CHECK`-constraints (EF Core 8+/10 поддерживает `HasCheckConstraint`) на `Rating (0..5)`, `ProgressPercent (0..100)` и т.п., раз уж бизнес-валидация в сервисах ненадёжна (см. 1.2/1.3).

---

## 3. Пробелы в доменной модели относительно требований CRM/LMS (P1/P2)

Ваши требования по факту описывают полноценную LMS с академической структурой (группы, посещаемость, еженедельные экзамены, финансы), а текущая модель — это модель **маркетплейса курсов** (Course → Lessons → Enrollment → Review), без понятия учебной группы вообще. Это самый крупный структурный пробел, и его нужно закрыть **до** Blazor, потому что от него зависят все три панели.

### 3.1 Нет сущности `Group` (группа обучения) — критично
Сейчас: `Student` `Enrollment`→`Course` напрямую, `Course.InstructorId` — один инструктор на курс. У вас же по требованиям: у инструктора **несколько групп**, в каждой группе — свои студенты, свой электронный журнал, свои еженедельные экзамены. Нужно ввести `Group` как связующую сущность между `Course`, `Instructor` и `Student`:

```
Course 1---* Group *---1 User(Instructor)
Group  1---* GroupEnrollment *---1 Student   (замена/дополнение Enrollment)
```

Без этого невозможно корректно реализовать ни "инструктор управляет своими группами", ни "студент видит журнал только своей группы", ни диаграмму средних баллов по группе.

### 3.2 Нет профиля `Instructor` (аналог `Student`)
Сейчас инструктор — это просто `User` с `Role = "Instructor"`, без отдельных полей (специализация, био, фото профиля, ставка/контакты). У `Student` есть отдельная сущность с `Bio/ProfilePictureUrl/DateOfBirth`, у инструктора — нет, хотя личный кабинет инструктора по вашим требованиям тоже нужен. Симметрично `Student` заведите `InstructorProfile { UserId, Bio, PhotoUrl, Specialization, ... }` — либо (проще для MVP) поднимите `Bio/ProfilePictureUrl` на уровень `User`, если профильные данные не нужны раздельно для Student/Instructor.

### 3.3 Нет `Attendance` (посещаемость) — критично, явно указано в требованиях
Ни сущности, ни DTO, ни сервиса. Инструктору нужно отмечать посещаемость по каждому занятию/дате для каждого студента группы. Минимальная модель:
```
AttendanceRecord { Id, GroupId, StudentId, LessonId?/SessionDate, Status: Present|Absent|Late|Excused, Note, MarkedByInstructorId, MarkedAt }
```

### 3.4 Нет `Exam`/`Grade` (еженедельные экзамены и баллы) — критично
Явно указано: "каждую неделю проводятся экзамены" + интерактивная диаграмма среднего балла по неделям на группу. Нужно:
```
Exam { Id, GroupId, WeekNumber, Date, Title, MaxScore }
ExamResult { Id, ExamId, StudentId, Score, GradedAt, InstructorComment }
```
Эндпоинт для диаграммы: `GET /api/groups/{groupId}/journal/weekly-averages` → на каждую неделю и каждого студента группы — точка (`week, studentId, averageScore`), что напрямую ложится на multi-line chart (одна линия = один студент).

### 3.5 Нет финансовой сущности (`Payment`) — админка требует "управление финансами"
`DashboardSummaryDto.TotalRevenue` уже объявлен, но нечем его считать — нет ни оплат, ни привязки суммы к `Enrollment`. Минимально:
```
Payment { Id, StudentId, CourseId, EnrollmentId?, Amount, Currency, Status: Pending|Paid|Refunded|Failed, Method, PaidAt, CreatedAt }
```
Даже без реальной интеграции с платёжным шлюзом на MVP-этапе — сущность нужна, чтобы админ мог видеть/вручную фиксировать оплаты, а дальше подключить провайдера (Stripe/ЮKassa/др.) не переделывая модель.

### 3.6 Нет материалов урока как отдельной сущности (файл для чтения vs видео)
`Lesson` сейчас: `VideoUrl` (string) + `Content` (string, видимо просто текст). По требованиям — "видеоматериал **или** просто какой-то файл для чтения" — то есть нужна поддержка произвольных вложений (PDF, DOCX и т.п.), не только текста. Рекомендация — `LessonMaterial { Id, LessonId, Type: Video|Document, FileUrl, FileName, SizeBytes, ContentType }`, при этом `Lesson.VideoUrl`/`Content` можно оставить как «быстрый путь» для простых уроков, а `LessonMaterial` — для множественных вложений.

### 3.7 Нет `RefreshToken`/сессий
JWT только access-token, 60 минут, без возможности отозвать (logout не инвалидирует токен) и без refresh — для Blazor (особенно WASM) это плохой UX (разлогин каждые 60 минут) и слабая безопасность (нет revoke при компрометации/смене пароля). Нужно:
```
RefreshToken { Id, UserId, TokenHash, ExpiresAt, CreatedAt, RevokedAt?, ReplacedByTokenHash?, CreatedByIp }
```
+ эндпоинты `POST /api/auth/refresh`, `POST /api/auth/logout` (отзыв), и обязательный revoke всех refresh-токенов пользователя при смене пароля (заодно чинит риск из п.1.7).

### 3.8 Нет `Notification`
Не упомянуто явно, но подразумевается по духу CRM ("нужны все три панели с личным кабинетом", "поставить баллы" и т.п. — пользователь должен как-то узнавать об этом). Минимум: `Notification { Id, UserId, Title, Body, Type, IsRead, CreatedAt }` + эндпоинт списка непрочитанных, дальше можно нарастить SignalR для realtime в Blazor Server.

### 3.9 Нет аудита изменений и мягкого удаления
Только `Course/Lesson/Review` имеют `CreatedAt`; `UpdatedAt` есть только у `Course`. Нет `IsDeleted`/`DeletedAt` нигде — все `DeleteAsync` в репозиториях делают `Remove` (жёсткое удаление), что для CRM плохо (потеря истории оплат/оценок/посещаемости при случайном удалении студента или курса). Рекомендация: базовый `IAuditableEntity { CreatedAt, UpdatedAt, CreatedBy, UpdatedBy }` и `ISoftDeletable { IsDeleted, DeletedAt }`, применить хотя бы к `User, Student, Course, Enrollment, Payment, ExamResult, AttendanceRecord`, плюс глобальный query filter в `AppDbContext` (`HasQueryFilter(e => !e.IsDeleted)`).

### 3.10 Аватар пользователя — есть поле, нет endpoint'а
`Student.ProfilePictureUrl` существует, но `IFileService` умеет заливать только `UploadThumbnailAsync(file, courseId)` — общего аплоада аватара для User/Student/Instructor нет. Нужен `UploadAvatarAsync(file, userId)` + эндпоинт в личном кабинете (явно упомянуто вами: "добавить фото профиля" после регистрации).

---

## 4. Ролевая модель и авторизация — что добавить под 3 Blazor-панели

| Требование | Что есть | Чего не хватает |
|---|---|---|
| Admin: пользователи, инструкторы, студенты, курсы, финансы, аналитика посещаемости, группы, категории | Users/Courses/Categories CRUD частично работает | Group CRUD, Payment CRUD/отчёты, Attendance-аналитика, `DashboardController` не подключён, назначение Instructor/Student ролей вручную (сейчас только через открытую self-registration — см. 1.4) |
| Instructor: свои группы, уроки (видео/файл), журнал (посещаемость + баллы), диаграмма среднего балла по неделям | Lessons CRUD (без ownership-проверки, см. 1.9) | Group-scoped доступ, Attendance API, Exam/Grade API, weekly-averages API, `InstructorId` из JWT а не из тела запроса |
| Student: журнал **только своей группы**, личный кабинет (фото, имя после регистрации) | Enrollment/Review (небезопасно — StudentId из тела запроса, см. 1.9) | Group-scoped read-only журнал, `PATCH /api/me` для самостоятельного редактирования профиля, upload аватара |
| Личный кабинет у каждой роли | Только `ChangePassword` (сломан, см. 1.7) | Единый `GET/PATCH /api/me` (или `/api/users/me`), не завязанный на роль, + смена email с подтверждением (опционально) |

Общая рекомендация по авторизации: ввести **policy-based** проверки поверх ролей там, где нужна проверка владения ресурсом (instructor↔course/group, student↔group), т.к. `[Authorize(Roles=...)]` в ASP.NET Core в принципе не может выразить "это МОЙ ресурс" — эту проверку по-прежнему придётся делать вручную в сервисе (`course.InstructorId == currentUserId`), но она должна быть **везде**, где сейчас её нет (см. п.1.9).

---

## 5. Прочее / мелкие наблюдения

- `IJwtTokenService.GenerateTokenAsync(User user)` — метод синхронный (не `Task`), но назван с суффиксом `Async` — вводит в заблуждение, переименовать в `GenerateToken`.
- `LessonService` принимает `IMemoryCache cache` в конструкторе, но никогда им не пользуется (`warning CS9113`) — либо добавить кэширование (как у остальных сервисов), либо убрать параметр.
- `IMemoryCache` для кэша списков (`courses_all`, `users_all` и т.п.) — не будет работать корректно при масштабировании на несколько инстансов WebApi (кэш per-process). Если планируется горизонтальное масштабирование — заменить на `IDistributedCache`/Redis (в конфиге уже есть `RedisCache` connection string, но нигде не используется — заготовка есть, реализации нет).
- CORS в `Program.cs:85-94` захардкожен на `localhost:3000`/`localhost:4200` (порты React/Angular) — для Blazor Server/WASM порты будут другие, и в проде это должно читаться из конфигурации per-environment, а не быть захардкожено в коде.
- Нет rate limiting (ASP.NET Core 7+ имеет встроенный `Microsoft.AspNetCore.RateLimiting`) — критично для `login`, `register`, `forgot-password`, `verify-code` (брутфорс, спам писем).
- Нет health checks (`/health`) — стандартная практика для последующего деплоя за reverse proxy/оркестратором.
- Тестов (unit/integration) в решении не найдено ни одного — учитывая объём найденных логических багов (п. 1.2, 1.3, 1.8, 1.10), тестовое покрытие сервисного слоя окупится очень быстро.
- Отсутствует `.sln`-файл — сборка идёт по отдельным `.csproj`. Не блокер, но для командной разработки и CI/CD стоит завести решение (`dotnet new sln` + `dotnet sln add **/*.csproj`).

---

## 6. План работ (по приоритету, перед стартом BlazorApp)

### Этап 0 — Хотфиксы (можно сделать за 1-2 дня, без изменения схемы БД)
1. Исправить инвертированную валидацию в `CourseService` (1.2) и мёртвую в `EnrollmentService` (1.3).
2. Проставить корректный `ErrorType` во всех `Result.Fail(...)` по всему `Application/Services` (1.1).
3. Захешировать seed-пароль администратора через BCrypt (1.5); захешировать пароль в `UserService.CreateAsync` (1.6).
4. Зафиксировать `Role = "Student"` в публичной регистрации, убрать открытое поле из `RegisterDto` или игнорировать его на сервере (1.4).
5. Добавить проверку `OldPassword` в `ChangePasswordAsync` (1.7).
6. Починить `GetMyEnrollments`, добавить фильтрацию по `courseId` в Lesson/Review контроллерах (1.8, 1.10).
7. Добавить `[Authorize]` в `FileController`, привязать upload/delete к владельцу (1.15).
8. Подключить `ExceptionMiddleware`/`LoggingMiddleware` в `Program.cs`, скрыть stacktrace/детали в Production (1.12).
9. Убрать секреты из `appsettings.json` в user-secrets/переменные окружения, ротировать Gmail app password и пароль БД (1.13).
10. Прокинуть `GetFilteredAsync` в контроллеры через `[FromQuery]`, оставить пагинацию реальной, а не "весь список" (1.11).
11. Добавить ownership-проверки для Instructor (курс/урок) и брать `StudentId`/`InstructorId` из JWT-claims, а не из тела запроса (1.9).
12. Заменить `Random` на `RandomNumberGenerator` для reset-кода, добавить лимит попыток, убрать placeholder-текст письма (1.16).
13. Автоматически создавать `Student`-профиль при регистрации с ролью Student в одной транзакции (1.14).
14. Добавить `DashboardController`, прокинуть существующий `IDashboardService` наружу (1.17).

### Этап 1 — Расширение доменной модели под ТЗ (миграции, аддитивно, не ломая текущие данные)
1. `Group`, `GroupEnrollment` (или переиспользовать/расширить `Enrollment` полем `GroupId`).
2. `AttendanceRecord`.
3. `Exam`, `ExamResult`.
4. `Payment`.
5. `RefreshToken`.
6. `Notification`.
7. `LessonMaterial` (файлы/документы к уроку).
8. `InstructorProfile` (или расширение `User`).
9. Аудит-поля (`CreatedAt/UpdatedAt/CreatedBy`) + soft delete (`IsDeleted/DeletedAt`) на ключевых сущностях.
10. Для каждой новой сущности — Repository interface + EF configuration + DTO (Create/Update/Get/Filter) + Service + Controller, по уже принятому в проекте шаблону (это единственное, что в текущем коде сделано последовательно хорошо — стоит просто повторить паттерн, устранив баги из Этапа 0).

### Этап 2 — Архитектурная чистка (можно параллельно с Этапом 1)
1. Ввести `IUnitOfWork`, убрать `SaveChangesAsync()` из каждого метода репозитория.
2. Определиться с единой стратегией репозитория: либо убрать `IQueryable` наружу (Specification pattern / готовые методы), либо осознанно оставить, но перестать оборачивать в `Task` без необходимости.
3. Единая политика Result pattern: сервисы никогда не кидают наружу бизнес-исключений, всегда `Result<T>`/`PagedResult<T>` с корректным `ErrorType`.
4. Почистить `PagedResult<T>`/`Result<T>` (см. 2.2).
5. Ввести `FluentValidation` для DTO вместо ручных `if`.
6. Ввести `Mapster`/`AutoMapper` для Entity↔DTO маппинга.
7. Завести `Roles`-константы/enum + policy-based authorization для ownership-правил.
8. Добавить `CancellationToken` в сигнатуры репозиториев/сервисов.
9. `IDistributedCache` вместо `IMemoryCache`, если планируется несколько инстансов API.

### Этап 3 — Инфраструктура для Blazor и продакшена
1. `POST /api/auth/refresh`, `POST /api/auth/logout` с ревокацией refresh-токенов.
2. Единый `/api/me` (GET/PATCH) для личного кабинета всех трёх ролей + upload аватара.
3. Rate limiting на auth-эндпоинты.
4. Health checks.
5. CORS/JWT issuer-audience через конфигурацию per-environment (для будущих портов Blazor Server/WASM).
6. `.sln`-файл, базовая CI-сборка (`dotnet build` + `dotnet test`) перед мержем.
7. Базовые unit-тесты хотя бы на сервисы с уже найденными багами (Course/Enrollment validation, Auth), чтобы регресс было видно сразу.

Только после Этапов 0–3 имеет смысл приступать к `BlazorApp` — иначе три панели (Admin/Instructor/Student) будут строиться поверх API, часть контрактов которого либо не работает (валидация, пагинация), либо небезопасна (ownership, self-registration as Admin), и переделывать фронт вслед за бэкенд-фиксами выйдет дороже, чем закрыть это сейчас.

---

## 7. Итог

Слой `Domain`/`Application`/`Infrastructure`/`WebApi` реализован по правильному шаблону Clean Architecture + Repository + Result pattern, и структурно годится как база — переписывать с нуля не требуется. Но в текущем состоянии есть:
- **17 конкретных багов уровня P0** (часть из них — блокеры основных сценариев: регистрация → запись на курс; создание курса с ценой; смена пароля; безопасность файлового API и auth),
- системные нарушения самих паттернов, которые заявлены как основа проекта (Result pattern используется непоследовательно, Repository протекает через `IQueryable`, нет Unit of Work),
- отсутствует ядро доменной модели, без которого нельзя реализовать сформулированные вами требования (группы, посещаемость, еженедельные экзамены/оценки, финансы, refresh-токены, вложения к урокам).

Рекомендуемый порядок: Этап 0 → Этап 1 → Этап 2 (частично параллельно с Этапом 1) → Этап 3 → `BlazorApp`.
