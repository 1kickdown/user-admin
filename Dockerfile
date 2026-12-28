FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY UserAdmin/UserAdmin.csproj UserAdmin/
RUN dotnet restore UserAdmin/UserAdmin.csproj
COPY UserAdmin/ UserAdmin/
RUN dotnet publish UserAdmin/UserAdmin.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "UserAdmin.dll"]