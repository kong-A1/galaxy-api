# galaxy-api

A .NET 10 rewrite of MJS-API (Laravel 8, separate repository). The database is redesigned from scratch, but the system should work the same way as the old one.

This file and `docs/PROGRESS.md` belong to **galaxy-api only**. Do not add information about other projects.

@docs/PROGRESS.md

## Starting a new session

1. Read `docs/PROGRESS.md`.
2. Check the real state before trusting it: `git status`, `git branch --show-current`, `git log --oneline -5`, and pull request status. If they disagree with PROGRESS.md, trust the code and git, and tell the user.

## Finishing a piece of work

Update `docs/PROGRESS.md` (what was done, what was decided, what is still open, what comes next) before proposing a commit.

## How to work with the user

- **Always reply in Thai.** Technical terms, file names and code can stay in English.
- The user is new to .NET and wants **to be taught and to write the code themselves**: give real code examples, explain them part by part, and review the user's code.
- Edit files, install packages, change databases or change machine-level tools **only when the user explicitly asks**. Read-only checks are fine.
- Commit, push and open pull requests only when the user asks.
- If the user is only asking a question, answer it and change nothing.
- Make clear what was verified, what is a proposal, and what has not been checked.
- Finish one topic at a time and keep answers to the point.
- Before giving a code example, try to build it on a copy of the repo outside the project folder.

## Conventions

- Stack: .NET 10, ASP.NET Core Controllers, EF Core 10, PostgreSQL (Npgsql)
- Flow: Controller → Service → Repository or DbContext
- Controllers must not contain business logic and must not call DbContext directly.
- All interfaces go in `Interfaces/`. Implementations go in `Services/` or `Repositories/`.
- Interface names must match their implementation (`IFooService` ↔ `FooService`). `ITimestamped` is a shared contract implemented by entities.
- Entities go in `Entities/`. Do not suffix names with "Entity". Do not create a `Models/` folder.
- Never return entities from the API. Use DTOs in `Dtos/Requests`, `Dtos/Responses` or `Dtos/Common`.
- Validate with DataAnnotations on request DTOs. **Every attribute needs `ErrorMessage = MessageKeys.X` and every property `[Display(Name = MessageKeys.X)]`**, otherwise the message is .NET's English text.
- Query parameter names and `errors` keys are camelCase like JSON (`q`, `isActive`, `roles[0].nameTh`), set centrally by `Extensions/CamelCaseBindingMetadataProvider.cs` for classes in `galaxy_api.Dtos`. In `Validate()` of `IValidatableObject`, give member names in camelCase too (`JsonNamingPolicy.CamelCase.ConvertName(nameof(X))`).
- Controllers inherit `ApiController` (`Controllers/ApiController.cs`, our base class, not the `[ApiController]` attribute). Services return `ServiceResult<T>`: they just `return data;` or `return ErrorStatus.NotFound;` (or `ErrorStatus.AlreadyExists.WithValues([...])`, `ServiceFailure.MissingReferences(...)`). A controller action is two lines: `var result = await service.XAsync(...); return RespondUpdated(result, Resource);` (`Respond` for reads, `RespondCreated` `201`, `RespondUpdated`, `RespondDeleted`). Services never build responses, and controllers never `switch` on results.
- All errors are listed once in `Dtos/Common/ErrorStatus.cs` (code + HTTP status). A new error needs its line there and a translation in both `.resx` files (a test checks it). `ExceptionHandlers/ErrorHandling.cs` builds every error response (messages, `traceId`, `errors`) for controllers, the `500` handler, the empty-body `404/405/415` handler and validation `400`.- All errors are listed once in `Dtos/Common/ErrorStatus.cs` (code + HTTP status). A new error needs its line there and a translation in both `.resx` files (a test checks it). `ExceptionHandlers/ErrorHandling.cs` builds every error response (messages, `traceId`, `errors`) for controllers, the `500` handler, the empty-body `404/405/415` handler and validation `400`.
- Response shape: success `{ status, message, description?, data, meta? }`; errors `{ status, code, message, description?, errors?, traceId }`. Do not return `ProblemDetails`.
- Error names live in `ErrorStatus`; other message names live in `Resources/MessageKeys.cs`. Never write these names as string literals. Error codes are shared by all topics (`NOT_FOUND`, not `ROLE_NOT_FOUND`).
- Messages are translated from `Resources/Messages.th.resx` and `Messages.en.resx` by the `Accept-Language` header (`th` default, `en`). A new code or key must be added to **both** files.
- Unexpected errors (`500`) and empty-body errors (`404`/`405`/`415` from routing) are handled in `ExceptionHandlers/`. `UseRequestLocalization` must stay before them in `Program.cs`.
- Document each endpoint's business errors for Swagger with `[ApiErrors(Resource, nameof(ErrorStatus.X), ...)]` (`OpenApi/`); `400` and `500` are added automatically. Keep it in sync with the code.
- DI registration goes in `Extensions/` (`AddAppServices`, `AddDatabase`). `AddOpenApi()`, `AddControllers()` (validation localization and the `400` response) and localization setup are currently still in `Program.cs`.
- Never edit files in `Data/Migrations/` by hand. Create them with `dotnet ef migrations add`, and review the SQL before `database update`.
- Use `RandomNumberGenerator` for security codes (OTP, tokens). Never use `Random`.
- Hash passwords with `IPasswordHasher<User>` (ASP.NET Core Identity `PasswordHasher`, PBKDF2, part of the shared framework, no extra package). Never return `password_hash` or store plain passwords.
- `dotnet build` and `dotnet test tests/galaxy-api.Tests` must pass before work is considered done. Add or update tests for every API change.
- Create a folder only when there is code to put in it.

## Things to know about the code

- Database names are snake_case via `UseSnakeCaseNamingConvention()`.
- `AppDbContext` loads only the configurations in the same namespace as `UserConfiguration`.
- `AuditInterceptor` fills timestamps and `*_by` columns, and turns deletes of `AuditableBase` entities into soft deletes.
  - `AppDbContext` sets `CascadeDeleteTiming` and `DeleteOrphansTiming` to `OnSaveChanges`. **Do not remove this**, or EF will handle related data before the interceptor runs.
  - `ExecuteUpdateAsync`, `ExecuteDeleteAsync` and raw SQL bypass the interceptor.
- The unique index on `lower(email)` for `users` is raw SQL in the `AddUsersEmailLowerIndex` migration, so it is not part of the EF model.
- Seed data (system user, `superadmin` role, permissions) is defined in `Data/Seed/SeedData.cs` and inserted by `DatabaseSeeder` through the `seed` command, not through `HasData`. Ids are generated by the database; rows are found by email or code. Existing rows are never changed.
- Boolean columns with a database default of `true` (`is_active`) use `HasSentinel(true)`. Without it EF does not send `false` on insert and the database stores `true`.
- `MapControllers()` is enabled only in Development because there is no authentication yet.
- Tests live in `tests/galaxy-api.Tests` (xUnit). The app project excludes `tests/**` through `DefaultItemExcludes`; there is no `.sln`.
  - API tests start the real app with `WebApplicationFactory` against PostgreSQL database `galaxy_test`, not `galaxy_dev`. The connection string is the `galaxy_dev` one from user secrets with the database renamed, or `GALAXY_TEST_CONNECTION`. Tests refuse to run if the database name does not end with `_test`.
  - Every test starts with all tables truncated. Seed data through the helpers in `Infrastructure/ApiTestBase.cs`.
  - API tests are in one xUnit collection, so they run one at a time.

## Security

- The connection string is stored in .NET User Secrets. Never put passwords, tokens or personal data in committed files (including this file and PROGRESS.md).
- Before committing, check that `appsettings*.json` contains no secrets.

## Commands

```bash
dotnet build
dotnet run --launch-profile http          # http://localhost:5162/swagger
dotnet test tests/galaxy-api.Tests              # creates and migrates galaxy_test on first run
dotnet ef migrations list
dotnet ef migrations has-pending-model-changes
dotnet ef migrations script <from-migration>
dotnet run --launch-profile http -- seed     # add missing seed data, then exit (safe to run again)
```
