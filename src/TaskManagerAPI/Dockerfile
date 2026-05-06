# =========================================================
# Stage 1: Build
# =========================================================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copiar archivos de proyecto y restaurar dependencias
COPY ["src/TaskManagerAPI/TaskManagerAPI.csproj", "src/TaskManagerAPI/"]
RUN dotnet restore "src/TaskManagerAPI/TaskManagerAPI.csproj"

# Copiar el resto del código
COPY . .
WORKDIR "/src/src/TaskManagerAPI"
RUN dotnet build "TaskManagerAPI.csproj" -c Release -o /app/build

# =========================================================
# Stage 2: Publish
# =========================================================
FROM build AS publish
RUN dotnet publish "TaskManagerAPI.csproj" -c Release -o /app/publish --no-restore

# =========================================================
# Stage 3: Runtime
# =========================================================
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Crear directorio de logs
RUN mkdir -p logs

COPY --from=publish /app/publish .

# Puerto expuesto
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "TaskManagerAPI.dll"]
