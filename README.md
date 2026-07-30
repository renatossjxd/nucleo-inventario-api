# Núcleo Inventario API

API REST de inventario construida con ASP.NET Core y PostgreSQL. Complementa el frontend
[Núcleo Inventario](https://github.com/renatossjxd/nucleo-inventario) y demuestra un flujo
backend cercano a un sistema empresarial real.

## Funcionalidades

- Autenticación mediante JWT.
- Catálogo de productos y categorías.
- Búsqueda por nombre o SKU y filtro por categoría.
- Entradas y salidas de stock con validación.
- Detección de productos con stock bajo.
- Dashboard con unidades, valorización y alertas.
- Documentación interactiva con Swagger.
- PostgreSQL mediante Entity Framework Core.
- Contenedores con Docker Compose.
- Pruebas automatizadas y cobertura.
- Integración continua con GitHub Actions.

## Tecnologías

- .NET 10 y ASP.NET Core Minimal APIs
- Entity Framework Core 10
- PostgreSQL 17
- JWT Bearer
- xUnit
- Docker
- GitHub Actions

## Arquitectura

```text
Cliente web
    │ HTTP + JWT
    ▼
ASP.NET Core API
    ├── Endpoints y contratos
    ├── Servicios de aplicación
    ├── Dominio de inventario
    └── Entity Framework Core
              │
              ▼
         PostgreSQL
```

## Ejecución con Docker

1. Copia `.env.example` como `.env`.
2. Cambia las contraseñas y la clave JWT.
3. Inicia los servicios:

```bash
docker compose up --build
```

La documentación estará disponible en `http://localhost:8080/swagger`.

El frontend puede ejecutarse desde `http://localhost:5173` o `http://localhost:3000`.
Esos orígenes están autorizados en la configuración CORS de desarrollo.

## Inicio de sesión de desarrollo

Usa los valores `ADMIN_EMAIL` y `ADMIN_PASSWORD` definidos en `.env`:

```http
POST /api/auth/login
Content-Type: application/json

{
  "email": "admin@nucleoinventario.local",
  "password": "ChangeMe123!"
}
```

Copia el token obtenido y úsalo como `Bearer token` en Swagger.

## Endpoints principales

| Método | Ruta | Descripción |
|---|---|---|
| `POST` | `/api/auth/login` | Obtiene un token JWT |
| `GET` | `/api/products` | Lista y filtra productos |
| `GET` | `/api/products/{id}` | Obtiene un producto |
| `POST` | `/api/products` | Crea un producto |
| `PUT` | `/api/products/{id}` | Actualiza un producto |
| `POST` | `/api/products/{id}/movements` | Registra entrada o salida |
| `GET` | `/api/categories` | Lista categorías |
| `GET` | `/api/dashboard` | Obtiene indicadores |

## Desarrollo local

Requisitos: SDK de .NET 10 y una instancia de PostgreSQL.

```bash
dotnet restore NucleoInventario.slnx
dotnet build NucleoInventario.slnx
dotnet test NucleoInventario.slnx
dotnet run --project src/NucleoInventario.Api
```

## Decisiones técnicas

- El stock solo cambia mediante movimientos, lo que permite conservar un historial.
- Una salida no puede dejar existencias negativas.
- Los SKU se normalizan en mayúsculas y son únicos.
- Las credenciales y claves de producción se reciben mediante variables de entorno.
- La automatización compila y ejecuta las pruebas en cada pull request.

## Próximas mejoras

- Reemplazar la cuenta administrativa de demostración por ASP.NET Core Identity.
- Incorporar paginación e historial consultable de movimientos.
- Usar migraciones de Entity Framework en despliegues.
- Agregar pruebas de integración con PostgreSQL mediante Testcontainers.
- Desplegar la API y el frontend juntos en un entorno público.

## Autor

Desarrollado por [Renato Toro](https://github.com/renatossjxd) como proyecto de portafolio
orientado a posiciones backend y full-stack junior con .NET.
