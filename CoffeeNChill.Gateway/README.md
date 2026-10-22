# Coffee N Chill API Gateway (Role 1)

ASP.NET Core Web API (net10.0). One entry point in front of the Azure Functions app and Azure Storage.
Swagger UI: `http://localhost:5080/swagger`

## Run locally
1. Start Azurite, then the Functions app (`func start`, default http://localhost:7071).
2. `cd CoffeeNChill.Gateway` then `dotnet run`.
3. If your Functions run on another port, change `Functions:BaseUrl` in `appsettings.json`.

## Endpoints
| Method | Route | Access | Goes to |
|---|---|---|---|
| GET | /api/menu | Anonymous | Functions |
| GET | /api/menu/category/{category} | Anonymous | Functions |
| GET | /api/menu/item/{category}/{id} | Anonymous | Functions |
| POST | /api/menu | Admin, Staff | Functions |
| PUT | /api/menu/{category}/{id} | Admin, Staff | Functions |
| DELETE | /api/menu/{category}/{id} | Admin, Staff | Functions |
| GET | /api/documents | Admin, Staff | Functions (Blob) |
| POST | /api/documents (multipart: file, directoryName) | Admin, Staff | Functions (Blob) |
| GET | /api/documents/{fileName} | Admin, Staff | Functions (Blob) |
| DELETE | /api/documents/{fileName} | Admin, Staff | Functions (Blob) |
| POST | /api/orders/queue | Anonymous | Functions (Queue) |
| PUT | /api/orders/status | Admin, Staff | Orders table directly |

Errors are RFC 7807 JSON from the global middleware (`Middleware/ExceptionHandlingMiddleware.cs`):
Functions 4xx are passed through, Functions down = 503, timeout = 504, anything else = 500.

## Role 2 (auth)
Only edit `Security/AuthSetup.cs`: swap the placeholder for `AddJwtBearer(...)` and delete `DevBypassAuthHandler.cs`.
Controllers already have `[AllowAnonymous]` / `[Authorize(Roles = "Admin,Staff")]`; `Program.cs` already calls
`UseAuthentication()` and `UseAuthorization()`.
Until then, in Development (`Auth:DevBypass=true`) every request is logged in as Admin; send header
`X-Dev-Role: Staff` or `Customer` to test other roles. Outside Development it is off, so protected routes return 401.

## Role 3 (Docker)
`Dockerfile` is in this folder (build context = this folder, listens on 8080). Compose service example:
```yaml
  coffeenchill-gateway:
    image: <dockerhub-user>/coffeenchill-gateway:v1.0
    ports:
      - "8080:8080"
    environment:
      Functions__BaseUrl: "http://coffeenchill-functions/api"
      ConnectionStrings__Storage: "<same Azurite connection string as the functions service>"
    depends_on:
      - coffeenchill-functions
    networks:
      - coffeenchill-network
```
Health check: `GET /health`.
