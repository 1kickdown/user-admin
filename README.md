# UserAdmin

Web application with registration, sign-in and a user management table.

- **Live demo:** https://user-admin-l95x.onrender.com
- **Video:** https://drive.google.com/file/d/1EfCi3UUT1jt--iTh6MCrvks7IundENvo/view?usp=sharing

## Features
- Registration with e-mail confirmation, sent in the background
- Sign-in and password reset by e-mail
- User table: block, unblock, delete, delete unverified, multiple selection
- Blocked or deleted users are signed out on their next request
- E-mail uniqueness is guaranteed by a unique index in PostgreSQL

## Stack
ASP.NET Core Razor Pages (.NET 10), EF Core, PostgreSQL, Bootstrap 5, Brevo

## Run locally
Requires .NET 10 SDK and Docker.

```
docker run -d --name useradmin-db -e POSTGRES_PASSWORD=<password> -e POSTGRES_DB=useradmin -p 127.0.0.1:5433:5432 postgres:16-alpine
dotnet user-secrets set ConnectionStrings:Default "Host=localhost;Port=5433;Database=useradmin;Username=postgres;Password=<password>" --project UserAdmin
dotnet run --project UserAdmin
```

To send e-mails, also set the `Brevo:ApiKey` and `Brevo:SenderEmail` secrets.
Without an API key e-mails are skipped.

## Tests
Docker must be running: the tests start a temporary PostgreSQL with Testcontainers.

```
dotnet test UserAdmin.Test
```

## Deploy
Build from the `Dockerfile` (for example, a Render web service) and use a PostgreSQL database (for example, Neon).

| Variable | Value |
|---|---|
| `ConnectionStrings__Default` | `Host=...;Database=...;Username=...;Password=...;SSL Mode=Require` |
| `Brevo__ApiKey` | Brevo API key |
| `Brevo__SenderEmail` | sender address verified in Brevo |
| `App__PublicUrl` | public address of the site without a trailing slash; without it links in e-mails are relative |