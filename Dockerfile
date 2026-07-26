FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["project management system/project management system/project management system.csproj", "project management system/project management system/"]
RUN dotnet restore "project management system/project management system/project management system.csproj"

COPY . .
RUN dotnet publish "project management system/project management system/project management system.csproj" \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "project management system.dll"]
