# TaskManager API

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![.NET 8](https://img.shields.io/badge/.NET-8.0-purple.svg)](https://dotnet.microsoft.com/)
[![MySQL](https://img.shields.io/badge/MySQL-8.0-blue.svg)](https://www.mysql.com/)

> API RESTful profesional para gestión de tareas y usuarios, desarrollada en **.NET 8 / ASP.NET Core Web API** como proyecto de portafolio. Demuestra el uso de JWT, roles, Entity Framework Core + MySQL, procedimientos almacenados, Serilog, Swagger, pruebas unitarias con xUnit y Docker.

---

## 📋 Tabla de Contenidos

- [Características](#características)
- [Arquitectura](#arquitectura)
- [Requisitos previos](#requisitos-previos)
- [Configuración de la base de datos](#configuración-de-la-base-de-datos)
- [Cómo ejecutar el proyecto](#cómo-ejecutar-el-proyecto)
- [Docker](#docker)
- [Endpoints disponibles](#endpoints-disponibles)
- [Ejemplos de peticiones (curl)](#ejemplos-de-peticiones-curl)
- [Pruebas unitarias](#pruebas-unitarias)
- [Control de versiones con Git](#control-de-versiones-con-git)
- [Variables de entorno importantes](#variables-de-entorno-importantes)
- [Licencia](#licencia)

---

## ✨ Características

| Característica | Detalle |
|---|---|
| **Autenticación** | JWT Bearer con roles (Admin / User) |
| **Contraseñas** | Hasheadas con BCrypt (work factor 12) |
| **Base de datos** | MySQL 8 + Entity Framework Core (Pomelo) |
| **Consulta optimizada** | Procedimiento almacenado `sp_GetTareasByFiltros` con paginación |
| **Documentación** | Swagger / OpenAPI con comentarios XML |
| **Logging** | Serilog — consola + archivo rotativo diario |
| **Rate Limiting** | 60 req/min global, 10 req/5min en auth |
| **Health Check** | `/health` con estado de la BD |
| **Contenedores** | Dockerfile + docker-compose (API + MySQL) |
| **Pruebas** | 7 pruebas unitarias xUnit + Moq + FluentAssertions |

---

## 🏗️ Arquitectura

```
TaskManagerAPI/
├── TaskManagerAPI.sln
├── .gitignore
├── .editorconfig
├── docker-compose.yml
├── Database/
│   └── init.sql                    ← Script SQL completo
├── src/
│   └── TaskManagerAPI/
│       ├── Controllers/            ← Capa de presentación (HTTP)
│       ├── Services/               ← Lógica de negocio
│       │   └── Interfaces/
│       ├── Repositories/           ← Acceso a datos (EF Core + SP)
│       │   └── Interfaces/
│       ├── Models/                 ← Entidades de dominio
│       ├── DTOs/                   ← Objetos de transferencia
│       │   ├── Auth/
│       │   ├── Tareas/
│       │   └── Usuarios/
│       ├── Data/                   ← DbContext (EF Core)
│       ├── Middlewares/            ← Manejo global de excepciones
│       ├── Helpers/                ← JWT helper, ApiResponse
│       └── Program.cs              ← Punto de entrada + DI
└── tests/
    └── TaskManagerAPI.Tests/
        └── Services/
            └── TareaServiceTests.cs
```

**Patrón de capas:**
```
HTTP Request
    ↓
[Middleware: Auth + RateLimit + GlobalException]
    ↓
[Controller] ← valida ModelState, extrae Claims
    ↓
[Service] ← lógica de negocio, autorización por rol
    ↓
[Repository] ← EF Core / Procedimientos almacenados
    ↓
[MySQL 8]
```

---

## 🛠️ Requisitos Previos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8)
- [MySQL 8.0](https://dev.mysql.com/downloads/mysql/) (local o Docker)
- [Docker](https://www.docker.com/) (opcional, para contenedores)
- [Git](https://git-scm.com/)

---

## 🗄️ Configuración de la Base de Datos

### Opción A — MySQL local

1. Conectarse a MySQL como root:

```bash
mysql -u root -p
```

2. Ejecutar el script de inicialización:

```bash
mysql -u root -p < Database/init.sql
```

El script realiza lo siguiente:
- Crea la base de datos `taskmanager_db`
- Crea las tablas `Usuarios` y `Tareas` con restricciones e índices
- Crea el procedimiento almacenado `sp_GetTareasByFiltros`
- Inserta datos de prueba (3 usuarios y 5 tareas)

3. Crear usuario de aplicación (opcional, más seguro):

```sql
CREATE USER 'taskuser'@'localhost' IDENTIFIED BY 'TaskPass2024!';
GRANT ALL PRIVILEGES ON taskmanager_db.* TO 'taskuser'@'localhost';
FLUSH PRIVILEGES;
```

4. Actualizar `appsettings.Development.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Port=3306;Database=taskmanager_db;User=taskuser;Password=TaskPass2024!;CharSet=utf8mb4;"
}
```

### Opción B — Docker (recomendado)

Ver sección [Docker](#docker) más abajo.

---

## 🚀 Cómo Ejecutar el Proyecto

### Instalación y ejecución local

```bash
# 1. Clonar el repositorio
git clone https://github.com/TU_USUARIO/TaskManagerAPI.git
cd TaskManagerAPI

# 2. Restaurar paquetes NuGet
dotnet restore

# 3. Aplicar migraciones de EF Core (si no usas el script SQL)
cd src/TaskManagerAPI
dotnet ef migrations add InitialCreate --output-dir Data/Migrations
dotnet ef database update

# 4. Ejecutar la API
dotnet run --project src/TaskManagerAPI

# La API estará disponible en:
# → http://localhost:5000
# → Swagger UI: http://localhost:5000/swagger
# → Health check: http://localhost:5000/health
```

### Credenciales de prueba (seed data)

| Email | Contraseña (original) | Rol |
|---|---|---|
| admin@taskmanager.com | Admin123! | Admin |
| juan@taskmanager.com | Admin123! | User |
| maria@taskmanager.com | Admin123! | User |

> **Nota:** Los hashes en `init.sql` son de ejemplo. Para producción, registra usuarios nuevos con el endpoint `/api/auth/register`.

---

## 🐳 Docker

```bash
# Levantar toda la stack (MySQL + API)
docker-compose up --build -d

# Ver logs
docker-compose logs -f api

# La API estará en:   http://localhost:5000
# Swagger UI:         http://localhost:5000/swagger
# Health check:       http://localhost:5000/health

# Detener y limpiar
docker-compose down -v
```

**Puertos:**
- API: `5000` (mapeado desde `8080` del contenedor)
- MySQL: `3307` (mapeado desde `3306` del contenedor)

---

## 📡 Endpoints Disponibles

### Auth (público)

| Método | Endpoint | Descripción |
|---|---|---|
| POST | `/api/auth/register` | Registrar nuevo usuario |
| POST | `/api/auth/login` | Iniciar sesión → JWT |

### Tareas (requiere JWT)

| Método | Endpoint | Rol mínimo | Descripción |
|---|---|---|---|
| GET | `/api/tareas` | User | Listar con filtros y paginación |
| GET | `/api/tareas/{id}` | User | Obtener por ID |
| POST | `/api/tareas` | User | Crear tarea |
| PUT | `/api/tareas/{id}` | User | Actualizar tarea |
| DELETE | `/api/tareas/{id}` | **Admin** | Eliminar tarea |

**Query params para GET /api/tareas:**
- `estado` → `Pendiente` \| `EnProgreso` \| `Completada`
- `usuarioId` → Solo Admin
- `pagina` → Default: 1
- `tamanoPag` → Default: 10, Máx: 100

### Usuarios (requiere JWT)

| Método | Endpoint | Rol mínimo | Descripción |
|---|---|---|---|
| GET | `/api/usuarios/me` | User | Mi perfil |
| PUT | `/api/usuarios/me` | User | Actualizar mi perfil |
| GET | `/api/usuarios` | **Admin** | Listar todos |
| GET | `/api/usuarios/{id}` | **Admin** | Obtener por ID |
| PUT | `/api/usuarios/{id}` | **Admin** | Actualizar cualquier usuario |

### Sistema

| Endpoint | Descripción |
|---|---|
| `GET /health` | Estado de salud de la API y BD |
| `GET /swagger` | Documentación interactiva |

---

## 🌐 Ejemplos de Peticiones (curl)

### 1. Registrar usuario

```bash
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "nombre": "Pablo García",
    "email": "pablo@ejemplo.com",
    "password": "MiPass123!"
  }'
```

### 2. Iniciar sesión

```bash
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "admin@taskmanager.com",
    "password": "Admin123!"
  }'
```

**Respuesta:**
```json
{
  "success": true,
  "message": "Inicio de sesión exitoso.",
  "data": {
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "email": "admin@taskmanager.com",
    "nombre": "Administrador",
    "rol": "Admin",
    "expiracion": "2026-05-07T01:00:00Z"
  }
}
```

### 3. Crear tarea

```bash
TOKEN="eyJhbGci..."   # token del login

curl -X POST http://localhost:5000/api/tareas \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{
    "titulo": "Implementar autenticación",
    "descripcion": "Usar JWT con refresh tokens",
    "fechaVencimiento": "2026-12-31"
  }'
```

### 4. Listar tareas con filtros

```bash
curl "http://localhost:5000/api/tareas?estado=Pendiente&pagina=1&tamanoPag=5" \
  -H "Authorization: Bearer $TOKEN"
```

### 5. Actualizar estado de tarea

```bash
curl -X PUT http://localhost:5000/api/tareas/1 \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{"estado": "EnProgreso"}'
```

### 6. Eliminar tarea (solo Admin)

```bash
curl -X DELETE http://localhost:5000/api/tareas/1 \
  -H "Authorization: Bearer $TOKEN"
```

### 7. Ver perfil propio

```bash
curl http://localhost:5000/api/usuarios/me \
  -H "Authorization: Bearer $TOKEN"
```

---

## 🧪 Pruebas Unitarias

```bash
# Ejecutar todas las pruebas
dotnet test

# Con reporte de cobertura
dotnet test --collect:"XPlat Code Coverage"

# Solo las pruebas del servicio de tareas
dotnet test --filter "FullyQualifiedName~TareaServiceTests"
```

**Pruebas incluidas (`TareaServiceTests`):**

| # | Prueba | Qué verifica |
|---|---|---|
| 1 | `ObtenerPorFiltrosAsync_UsuarioNormal_SoloVeSusPropiasTareas` | Fuerza filtro por UsuarioId para rol User |
| 2 | `ObtenerPorFiltrosAsync_Admin_PuedeFiltrarPorCualquierUsuario` | Admin mantiene filtro original |
| 3 | `ObtenerPorIdAsync_TareaNoExiste_LanzaKeyNotFoundException` | Manejo de recurso no encontrado |
| 4 | `ObtenerPorIdAsync_UsuarioNormal_NoVeTareaAjena_LanzaUnauthorized` | Aislamiento de tareas por usuario |
| 5 | `CrearAsync_UsuarioNormal_SeAutoAsignaLaTarea` | User no puede asignar tareas a otros |
| 6 | `EliminarAsync_TareaNoExiste_LanzaKeyNotFoundException` | No eliminar lo que no existe |
| 7 | `ActualizarAsync_EstadoInvalido_LanzaArgumentException` | Validación de estado de tarea |

---

## 🔀 Control de Versiones con Git

```bash
# 1. Iniciar repositorio
cd TaskManagerAPI
git init

# 2. Agregar todos los archivos (el .gitignore excluye bin/, obj/, logs/, etc.)
git add .

# 3. Primer commit
git commit -m "feat: initial project setup - TaskManager API .NET 8"

# 4. Conectar con GitHub
git remote add origin https://github.com/TU_USUARIO/TaskManagerAPI.git

# 5. Subir
git push -u origin main

# --- Workflow típico ---
# Crear rama de feature
git checkout -b feature/nombre-feature

# Commit frecuente
git add .
git commit -m "feat: descripción del cambio"

# Merge a main
git checkout main
git merge feature/nombre-feature
git push
```

**Convención de commits (Conventional Commits):**
- `feat:` → nueva funcionalidad
- `fix:` → corrección de bug
- `docs:` → documentación
- `refactor:` → refactorización sin cambio funcional
- `test:` → agregar o corregir pruebas

---

## 🔐 Variables de Entorno Importantes

Para producción, **nunca** uses los valores por defecto. Configura las siguientes variables:

| Variable | Descripción |
|---|---|
| `ConnectionStrings__DefaultConnection` | Cadena de conexión MySQL |
| `JwtSettings__SecretKey` | Clave secreta JWT (mínimo 32 chars) |
| `JwtSettings__ExpirationMinutes` | Duración del token en minutos |
| `ASPNETCORE_ENVIRONMENT` | `Development` / `Staging` / `Production` |

---

## 📄 Licencia

Este proyecto está bajo la licencia **MIT**. Consulta el archivo [LICENSE](LICENSE) para más detalles.

---

*Desarrollado como proyecto de portafolio para demostrar habilidades en .NET 8 + ASP.NET Core + MySQL.*
