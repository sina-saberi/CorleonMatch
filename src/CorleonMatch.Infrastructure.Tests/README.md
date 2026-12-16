# Infrastructure integration tests

These tests use a dedicated local PostgreSQL database and apply the repository migrations.

Create a separate database named `corleonmatch_test` in the local Aspire PostgreSQL instance, then set:

```powershell
$env:CORLEONMATCH_TEST_CONNECTION = "Host=localhost;Port=<Aspire-host-port>;Database=corleonmatch_test;Username=<local-user>;Password=<local-password>"
dotnet test src/CorleonMatch.Infrastructure.Tests/CorleonMatch.Infrastructure.Tests.csproj -c Release
```

The fixture refuses non-local hosts and database names that do not end in `_test`.
It never drops the test database. Test rows use unique identifiers and remain isolated
from the normal development database.

Do not point this connection at production or the regular `corleonmatch` database.
