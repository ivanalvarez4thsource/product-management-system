# product-management-system

Full-stack product management system using .NET, Angular, Clean Architecture and TDD.

## Local demo data

Demo initialization is explicit and is intended only for local development. It does not overwrite or delete existing users or products.

Demo credentials:

- Email: `demo@example.com`
- Password: `DemoUser!2026`

With Docker SQL Server running and the local `.env` file configured, initialize the demo data from the repository root:

```powershell
Get-Content .env | ForEach-Object { if ($_ -match '^([^#][^=]*)=(.*)$') { Set-Item -Path "Env:$($Matches[1])" -Value $Matches[2] } }
dotnet run --project tools/ProductManagement.DemoSeeder/ProductManagement.DemoSeeder.csproj
```

The command is idempotent. It seeds one demo user and ten sample products, including an out-of-stock product. Re-running it will not create duplicate demo rows. The password is hashed with the application's existing `MicrosoftPasswordHasher` before it is stored.
