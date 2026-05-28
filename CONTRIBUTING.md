# Contributing

Thanks for helping improve the MakePay ASP.NET Core starter.

## Development

```bash
dotnet restore tests/MakePay.AspNetCore.Starter.Tests
dotnet build tests/MakePay.AspNetCore.Starter.Tests --configuration Release --no-restore
dotnet test tests/MakePay.AspNetCore.Starter.Tests --configuration Release --no-build
```

## Pull Requests

- Keep MakePay API secrets out of tests, examples, and screenshots.
- Add or update tests for request payloads, headers, webhook verification, and checkout URL behavior.
- Keep routes stable unless the change is intentionally breaking.
- Update the README when changing endpoint shape, configuration, or deployment behavior.
