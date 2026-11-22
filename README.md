# ShiftPlanner — система планування робочих змін (варіант 31)

Лабораторні роботи 2–5 з дисципліни «Конструювання програмного забезпечення».

| Проєкт | Лабораторна | Призначення |
|---|---|---|
| `src/ShiftPlanner.Data` | 2 | Entity-класи, `ShiftPlannerDbContext`, конфігурації, міграції, початкові дані |
| `src/ShiftPlanner.Lab2` | 2 | Консольна демонстрація ADO.NET та EF Core |
| `src/ShiftPlanner.Scaffolded` | 2 | Результат `dotnet ef dbcontext scaffold` |
| `src/ShiftPlanner.Api` | 3 | REST API на ASP.NET Core, Keycloak (OIDC), OpenAPI/Scalar |
| `tests/load` | 3 | Сценарій k6, отримання токена (Authorization Code + PKCE) |
| `docs/lab3` | 3 | `openapi.json`, колекція Postman |
| `web/shift-planner-web` | 4 | Клієнт Angular 22 |
| `src/ShiftPlanner.Desktop` | 5 | Настільний застосунок Avalonia (MVVM, Mapperly) |
| `tests/ShiftPlanner.Desktop.Tests` | 5 | Юніт-тести ViewModel (xUnit) |

## Вимоги

- .NET SDK 10.0.401 (`net10.0`, C# 14)
- SQL Server Express LocalDB (`(localdb)\MSSQLLocalDB`)
- Node.js 26, npm 11, Angular CLI 22.3
- JDK 21 і Keycloak 26.8.2 (розпаковуються в `tools/`, каталог не зберігається в Git)
- k6 (для навантажувального тестування)

## Пакети NuGet

- ShiftPlanner.Data: Microsoft.EntityFrameworkCore.SqlServer 10.0.15, Microsoft.EntityFrameworkCore.Design 10.0.15
- ShiftPlanner.Lab2: Microsoft.Data.SqlClient 6.1.7, Microsoft.Extensions.Hosting 10.0.15
- ShiftPlanner.Api: Microsoft.AspNetCore.OpenApi 10.0.12, Microsoft.AspNetCore.Authentication.JwtBearer 10.0.12, Asp.Versioning.Mvc.ApiExplorer 10.2.1, Scalar.AspNetCore 3.1.1, FluentValidation.DependencyInjectionExtensions 12.2.0, Riok.Mapperly 4.3.1
- ShiftPlanner.Desktop: Avalonia 12.1.6, Avalonia.Desktop 12.1.6, Avalonia.Themes.Fluent 12.1.6, Avalonia.Fonts.Inter 12.1.6, Avalonia.Controls.DataGrid 12.1.2, CommunityToolkit.Mvvm 8.4.2, Riok.Mapperly 4.3.1, Microsoft.Extensions.DependencyInjection 10.0.15, Microsoft.Extensions.Configuration.Json 10.0.15
- ShiftPlanner.Desktop.Tests: xunit 2.9.3, xunit.runner.visualstudio 3.1.4, Microsoft.NET.Test.Sdk 17.14.1

## Запуск

```powershell
dotnet tool restore

# ЛР 2: створення БД, міграції, демонстрація
dotnet ef database update --project src/ShiftPlanner.Data --startup-project src/ShiftPlanner.Lab2
cd src/ShiftPlanner.Lab2; dotnet run -- --reset; cd ../..

# ЛР 3: Keycloak і API (http://localhost:5080/scalar)
powershell -File keycloak/start-keycloak.ps1
dotnet run --project src/ShiftPlanner.Api --launch-profile http
node tests/load/get-token.mjs vasyl.kravets
k6 run -e TOKEN=<token> tests/load/shifts-load.js

# ЛР 4: Angular (http://localhost:4200)
cd web/shift-planner-web; npm install; ng serve; ng test --watch=false; ng build; cd ../..

# ЛР 5: Avalonia і тести ViewModel
dotnet run --project src/ShiftPlanner.Desktop
dotnet test tests/ShiftPlanner.Desktop.Tests
```

Облікові записи Keycloak для розробки: `admin`, `vasyl.kravets` (manager), `olena.koval`, `ihor.melnyk` (employee), пароль `Passw0rd!`.
