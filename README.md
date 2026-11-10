# CoffeeNChill Canteen Management System — Parts 1, 2 and 3

**Module:** Cloud Development B (CLDV6212/w)
**Assessment:** Portfolio of Evidence — Parts 1, 2 and 3

## Table of contents

- [1. Project overview](#1-project-overview)
- [2. Architecture](#2-architecture)
- [3. Technology stack](#3-technology-stack)
- [4. Repository structure](#4-repository-structure)
- [5. Gateway API reference](#5-gateway-api-reference)
- [6. Local development with Docker Compose](#6-local-development-with-docker-compose)
- [7. Docker images](#7-docker-images)
- [8. Azure VM deployment](#8-azure-vm-deployment)
- [9. Postman collection and testing](#9-postman-collection-and-testing)
- [10. Code walkthrough](#10-code-walkthrough)
- [11. Queue processing details](#11-queue-processing-details)
- [12. Design decisions and known deviations](#12-design-decisions-and-known-deviations)
- [13. Demonstration videos](#13-demonstration-videos)
- [14. Team contributions](#14-team-contributions)
- [15. References](#15-references)
- [16. Changelog](#16-changelog)

## 1. Project overview

CoffeeNChill is a cloud-enabled canteen management system developed in three
stages. The solution uses an ASP.NET Core API Gateway as the public API, an
Azure Functions application for menu, document and queue operations, and
Azure Storage-compatible services for persistence.

### Part 1 — Azure Functions and storage

- Menu items can be created, retrieved, filtered, updated and deleted in Azure
  Table Storage [1].
- Staff documents can be uploaded, listed, downloaded and deleted in Blob
  Storage [2].
- Azurite provides local Blob, Queue and Table Storage-compatible services
  [3].
- The Functions application is containerised and published as a Docker image
  [4].

### Part 2 — Queue processing and Docker Compose

- `POST /api/orders/queue` places an order message on the
  `order-processing-queue` Azure Storage Queue [5].
- `ProcessOrderQueue` consumes messages and records orders in the `Orders`
  table.
- The order lifecycle is `Received`, `Preparing`, `Ready`, then `Collected`.
- Docker Compose runs the Gateway, Functions application and Azurite together
  [6].
- The Postman collection includes order submission and validation requests
  [7][8].

### Part 3 — API Gateway, authentication and Azure VM deployment

- The ASP.NET Core Gateway provides the public REST API on port `8080` [9].
- Registration and login issue signed JSON Web Tokens (JWTs) [9].
- Staff and Admin roles protect menu mutations, document operations and order
  status updates [9].
- The containerised stack can be deployed to an Azure Linux virtual machine
  [10].
- The documented VM deployment uses Ubuntu 24.04 LTS and an Azure Network
  Security Group rule allowing inbound traffic on port `8080` [10].

The VM deployment uses an Azurite container for Blob, Queue and Table services.
Azurite is a local-development emulator [3]; this deployment must not be
described as using a managed Azure Storage account unless the storage
configuration is changed to one.

## 2. Architecture

```mermaid
flowchart TB
    Client["Client / Postman / Swagger"]
    subgraph Compose["Docker Compose network"]
        Gateway["CoffeeNChill.Gateway<br/>ASP.NET Core REST API<br/>HTTP :8080<br/>JWT authentication and role checks"]
        Functions["CoffeeNChill.Functions<br/>HTTP-triggered Functions<br/>Queue-triggered processing"]
        Azurite["Azurite<br/>Blob :10000 | Queue :10001 | Table :10002"]
    end
    Client -->|HTTP requests| Gateway
    Gateway -->|Menu, document and queue API calls| Functions
    Gateway -->|User and order-status table access| Azurite
    Functions -->|Blob, Queue and Table Storage| Azurite
```

The same container relationships are used for local Docker Compose testing.
The local Gateway is available at `http://localhost:8080`; the Functions
container is available at `http://localhost:7071`.

### Main components

| Component | Responsibility |
|---|---|
| `CoffeeNChill.Gateway` | Public API, request validation, JWT authentication, role-based authorization, Swagger and communication with the Functions app |
| `CoffeeNChill.Functions` | Menu and document operations, order queue submission and queue-triggered order processing |
| Azurite | Local-compatible Blob, Queue and Table Storage services |
| `docker-compose.yml` | Gateway, Functions and Azurite containers, networking and persistent storage |
| Azure Linux VM | Hosts the Docker Compose deployment and exposes the Gateway |

## 3. Technology stack

- C# and .NET 10
- ASP.NET Core Web API
- Azure Functions isolated worker [11]
- Azure Data Tables-compatible storage [1]
- Azure Blob Storage-compatible storage [2]
- Azure Queue Storage-compatible storage [5]
- JWT bearer authentication and role-based authorization [9]
- Docker and Docker Compose [6][12]
- Azurite [3]
- Microsoft Azure Linux Virtual Machines [10]
- Postman collections, environments and collection runs [7][13][8]

## 4. Repository structure

```text
cldv6212-cldv6212-poe-Group9/
├── CoffeeNChill.Functions.slnx
├── CoffeeNChill.Functions.csproj
├── CoffeeNChill.Gateway/
│   ├── Controllers/
│   ├── Clients/
│   ├── Configuration/
│   ├── Models/
│   ├── Security/
│   └── Services/
├── Functions/
├── Models/
├── Services/
├── DTOs/
├── docs/
│   ├── CoffeeNChill.postman_collection.json
│   ├── CoffeeNChill.local.postman_environment.json
│   ├── CoffeeNChill.azure-vm.postman_environment.json
│   ├── AppLaunch.txt
│   └── Test-Gateway.ps1
├── docker-compose.yml
├── Dockerfile
├── host.json
├── local.settings.json
└── README.md
```

## 5. Gateway API reference

These are the public Gateway routes. They are different from the internal
Functions routes used between containers.

Swagger UI:

- Local: [`http://localhost:8080/swagger`](http://localhost:8080/swagger)
- Live (Azure VM): [`http://74.148.48.99:8080/swagger`](http://74.148.48.99:8080/swagger)

XML documentation is generated for the Gateway project
(`GenerateDocumentationFile`) and loaded into Swagger via
`IncludeXmlComments` [9], so controller summaries and response codes appear in
the Swagger UI.

### Authentication

| Method | Route | Access | Description |
|---|---|---|---|
| `POST` | `/api/auth/register` | Public | Register a Customer account |
| `POST` | `/api/auth/login` | Public | Authenticate a user and return a JWT bearer token |

Registration creates Customer accounts. Staff and Admin accounts must already
exist in the Users table.

### Menu management

| Method | Route | Access | Description |
|---|---|---|---|
| `GET` | `/api/menu` | Public | Retrieve all menu items |
| `GET` | `/api/menu/category/{category}` | Public | Retrieve menu items in a category |
| `GET` | `/api/menu/item/{category}/{id}` | Public | Retrieve one menu item |
| `POST` | `/api/menu` | Staff, Admin | Create a menu item |
| `PUT` | `/api/menu/{category}/{id}` | Staff, Admin | Update supplied fields; omitted fields retain their existing values |
| `DELETE` | `/api/menu/{category}/{id}` | Staff, Admin | Delete a menu item |

Example create-menu request:

```json
{
  "category": "Coffee",
  "sku": "COF-001",
  "name": "Flat White",
  "description": "Double espresso with steamed milk",
  "price": 38.5,
  "isAvailable": true
}
```

### Order processing

| Method | Route | Access | Description |
|---|---|---|---|
| `POST` | `/api/orders/queue` | Public | Submit an order for asynchronous processing; returns `202 Accepted` |
| `PUT` | `/api/orders/status` | Staff, Admin | Update an order status |

Accepted statuses are `Received`, `Preparing`, `Ready` and `Collected`. An
order ID is generated when one is not supplied.

Example queue-order request:

```json
{
  "customerName": "Sipho",
  "selectedItemSKUs": ["COF-001", "MUF-003"],
  "totalPrice": 89.5
}
```

Example order-status request:

```json
{
  "orderId": "ORD-1001",
  "status": "Preparing"
}
```

### Staff document management

All document endpoints require a Staff or Admin bearer token.

| Method | Route | Access | Description |
|---|---|---|---|
| `GET` | `/api/documents` | Staff, Admin | List stored staff-document metadata |
| `POST` | `/api/documents` | Staff, Admin | Upload a file using `multipart/form-data` |
| `GET` | `/api/documents/{fileName}` | Staff, Admin | Download a document by its exact filename |
| `DELETE` | `/api/documents/{fileName}` | Staff, Admin | Delete a document by its exact filename |

Uploads require `file` and `directoryName` form parts and are limited to
25 MB. Although the assessment brief refers to an Azure File Share, the
implementation uses Blob Storage because Azurite does not emulate Azure File
Shares. The logical container name is `staff-docs`.

### Authorization summary

| Operation | Anonymous | Customer | Staff | Admin |
|---|---:|---:|---:|---:|
| Register / login | Yes | Yes | Yes | Yes |
| Read menu | Yes | Yes | Yes | Yes |
| Create, update or delete menu items | No | No | Yes | Yes |
| Queue an order | Yes | Yes | Yes | Yes |
| Update an order status | No | No | Yes | Yes |
| List, upload, download or delete staff documents | No | No | Yes | Yes |

The API returns `401 Unauthorized` when authentication is missing or invalid
and `403 Forbidden` when an authenticated user does not have the required role.

## 6. Local development with Docker Compose

### Prerequisites

- Git
- Docker Desktop with Docker Compose support
- Postman (optional)
- .NET 10 SDK and Azure Functions Core Tools v4 when running the applications
  directly outside Docker

### Run the Functions application locally

From the repository root:

```bash
azurite --location ./azurite-data --debug ./azurite-debug.log --skipApiVersionCheck
dotnet build CoffeeNChill.Functions.csproj
func start
```

Azurite exposes Blob on port `10000`, Queue on port `10001` and Table on port
`10002` [3]. The Functions host runs on `http://localhost:7071`.

The Functions app reads `AzureWebJobsStorage` and
`FUNCTIONS_WORKER_RUNTIME` from `local.settings.json`. Keep local settings and
JWT keys out of source control.

### Run the complete stack with Docker Compose

```bash
docker compose up -d
docker compose ps
```

Docker Compose defines and runs the multi-container application from the
Compose file [6].

This starts:

- `coffeenchill-azurite` — Blob `10000`, Queue `10001`, Table `10002`
- `coffeenchill-functions` — Functions host on `http://localhost:7071`
- `coffeenchill-gateway` — public Gateway on `http://localhost:8080`

Stop the stack with:

```bash
docker compose down
```

The Compose configuration declares a named volume (`azurite-data`) mounted at
`/data`. Do not use
`docker compose down -v` unless you intentionally want to delete local storage
data. Inspect service logs with:

```bash
docker compose logs -f gateway
docker compose logs -f functions
docker compose logs -f azurite
```

The Compose file defaults to the published images
`michael3z3/coffeenchill-functions:v3.0` and
`michael3z3/coffeenchill-gateway:v1.0` [14]. CI/CD overrides these with the
versioned images published on each commit (see section 8).

## 7. Docker images

The repository contains separate Dockerfiles for the Functions application and
the Gateway:

- `Dockerfile` — Azure Functions isolated worker, listening on container port
  `80`
- `CoffeeNChill.Gateway/Dockerfile` — ASP.NET Core Gateway, listening on
  container port `8080`

The Compose file maps these containers to the local ports described above
using Dockerfile-defined container images [12][4].

CI/CD publishes versioned images on every `main` commit:

- Functions: `st10491804/coffeenchill-functions:functions-<sha>` and `:latest`
- Gateway: `st10491804/coffeenchill-gateway:gateway-<sha>` and `:latest`

Earlier images remain available:

- Functions (Parts 2–3): https://hub.docker.com/r/michael3z3/coffeenchill-functions — tag `v3.0`
- Gateway (Part 3): https://hub.docker.com/r/michael3z3/coffeenchill-gateway — tag `v1.0`
- Part 1 images: https://hub.docker.com/r/st10491804/coffeenchill-functions (`v1.1`) and https://hub.docker.com/r/st10491804/coffeenchill-azurite (`v1.0`)

## 8. Azure VM deployment

The Part 3 deployment runs Docker Compose on an Ubuntu 24.04 LTS Azure Linux
virtual machine. The VM hosts the Gateway, Functions and Azurite containers.
The Network Security Group must allow inbound TCP traffic on port `8080`.

The deployment endpoint documented for this assessment is:

[`http://74.148.48.99:8080/swagger/index.html`](http://74.148.48.99:8080/swagger/index.html)

The endpoint may be unavailable if the VM has been stopped or deallocated.
For local testing, use the local Swagger URL instead. Storage service ports
should not be opened to the public internet.

### CI/CD pipeline

`.github/workflows/deploy.yml` runs on every `main` commit:

1. Restore, build and test the Functions, Gateway and test projects.
2. Build and push versioned Docker Hub images
   (`:functions-<sha>` / `:gateway-<sha>` plus `:latest`).
3. SSH into the Azure VM and run `docker compose pull && docker compose up -d`
   using the published image tags.

Publishing requires the `DOCKERHUB_USERNAME` and `DOCKERHUB_TOKEN` secrets.
VM deployment requires the `DEPLOY_HOST`, `DEPLOY_USER`, `DEPLOY_DIRECTORY`,
`DEPLOY_SSH_PRIVATE_KEY` and `DEPLOY_SSH_KNOWN_HOSTS` secrets.

## 9. Postman collection and testing

The Postman collection is available at
[`docs/CoffeeNChill.postman_collection.json`](./docs/CoffeeNChill.postman_collection.json).
It uses the `{{baseUrl}}` variable so requests can target either the local
Gateway or the VM deployment [13]. Postman Collection Runner can execute the
requests and record test results [8].
Environments for local and VM testing are in
`docs/CoffeeNChill.local.postman_environment.json` and
`docs/CoffeeNChill.azure-vm.postman_environment.json`.

Test coverage should include:

- Customer registration and login, plus Staff login.
- Public menu reads and Staff/Admin menu create, update and delete operations.
- Anonymous and Customer attempts to access Staff-only operations.
- Valid order submission and Staff/Admin status updates through all four states.
- Staff document upload, list, download and delete operations.
- Invalid menu values, invalid order status and invalid order payloads.

## 10. Code walkthrough

### Gateway project

| File / area | Responsibility |
|---|---|
| `CoffeeNChill.Gateway/Program.cs` | Configures dependency injection, middleware and controller routing |
| `CoffeeNChill.Gateway/Controllers/AuthController.cs` | Registers users, validates credentials and issues JWT bearer tokens |
| `CoffeeNChill.Gateway/Security/AuthSetup.cs` | Registers Table Storage and configures JWT validation |
| `CoffeeNChill.Gateway/Controllers/MenuController.cs` | Exposes public menu reads and Staff/Admin menu mutations |
| `CoffeeNChill.Gateway/Controllers/OrdersController.cs` | Accepts public orders and restricts status updates |
| `CoffeeNChill.Gateway/Controllers/DocumentsController.cs` | Restricts and proxies staff document operations |
| `CoffeeNChill.Gateway/Clients/` | Communicates with the Functions application |

### Functions project

| File / area | Responsibility |
|---|---|
| `Functions/` | HTTP-triggered menu, document and order functions |
| `Functions/ProcessOrderQueue.cs` | Processes `order-processing-queue` messages and progresses order status |
| `Models/OrderEntity.cs` | Represents order records persisted in Table Storage |
| `Services/` | Implements Blob, Queue and Table Storage access |

### Infrastructure files

| File | Responsibility |
|---|---|
| `docker-compose.yml` | Defines container startup, networking and persistent data |
| `Dockerfile` files | Build the Functions and Gateway container images |
| `.gitignore` | Excludes build output, local settings and sensitive files |

## 11. Queue processing details

`ProcessOrderQueue` uses the `order-processing-queue` trigger to:

1. Deserialize the order message.
2. Create an order in the `Orders` table with `Received` status.
3. Progress the order through `Preparing`, `Ready` and `Collected`.
4. Persist each status update.

The queue extension allows a maximum of five dequeue attempts. Failed messages
are therefore eligible for poison-message handling by the Functions runtime
[5].

## 12. Design decisions and known deviations

### Blob Storage instead of Azure Files

The original assessment design specified Azure File Share for staff documents.
Azurite does not emulate Azure Files [3], so the implementation uses Blob
Storage [2] with the logical container name `staff-docs`. This keeps document
operations testable in the local containerized environment.

### Partial menu updates

`PUT /api/menu/{category}/{id}` accepts only the fields that need to change.
Omitted fields retain their existing values.

### Asynchronous order processing

Order submission and processing are separate operations. The queue endpoint
returns `202 Accepted` after placing the message on the queue, while the
queue-triggered function persists the order and its lifecycle asynchronously.

### Storage emulator in the VM deployment

Azurite is used for the deployed stack's Blob, Queue and Table services. It is
an emulator for local-compatible development and testing, not a managed Azure
Storage account.

## 13. Demonstration videos

- **Part 1 — Azure Functions and storage:** https://youtu.be/NKi6Atl44rE
- **Part 2 — Queue Triggers and Docker Compose:** https://youtu.be/rxsnnCWlFBI
- **Part 3 — Gateway, authentication and Azure VM deployment:** https://youtu.be/SH9xlbpqVW4

## 14. Team contributions

- **Sipho Chigwida (ST10488110)** — menu management and order queue submission.
- **Anesu Murisi (ST10492047)** — staff document management, queue-triggered
  processing and Orders table integration.
- **Michael Ezeh (ST10467429)** — Docker containerisation, Docker Hub
  publishing and Docker Compose orchestration.
- **Nomathemba Ncube (ST10491804)** — testing, Postman collection,
  documentation, README improvements and Docker Compose validation.

## 15. References

[1] Microsoft, "Azure Table Storage bindings for Azure Functions," Microsoft Learn. Accessed: Nov. 10, 2026. [Online]. Available: https://learn.microsoft.com/azure/azure-functions/functions-bindings-storage-table

[2] Microsoft, "Azure Blob Storage bindings for Azure Functions," Microsoft Learn. Accessed: Nov. 10, 2026. [Online]. Available: https://learn.microsoft.com/azure/azure-functions/functions-bindings-storage-blob

[3] Microsoft, "Use Azurite for local Azure Storage development," Microsoft Learn. Accessed: Nov. 10, 2026. [Online]. Available: https://learn.microsoft.com/azure/storage/common/storage-use-azurite

[4] Docker Inc., "Dockerfile reference," Docker Docs. Accessed: Nov. 10, 2026. [Online]. Available: https://docs.docker.com/reference/dockerfile/

[5] Microsoft, "Azure Queue Storage bindings for Azure Functions," Microsoft Learn. Accessed: Nov. 10, 2026. [Online]. Available: https://learn.microsoft.com/azure/azure-functions/functions-bindings-storage-queue

[6] Docker Inc., "Docker Compose documentation," Docker Docs. Accessed: Nov. 10, 2026. [Online]. Available: https://docs.docker.com/compose/

[7] Postman Inc., "Postman Collections," Postman Learning Center. Accessed: Nov. 10, 2026. [Online]. Available: https://learning.postman.com/docs/collections/using-collections/

[8] Postman Inc., "Run tests with the Collection Runner," Postman Learning Center. Accessed: Nov. 10, 2026. [Online]. Available: https://learning.postman.com/docs/tests-and-scripts/running-collections/intro-to-collection-runs/

[9] Microsoft, "Configure JWT bearer authentication in ASP.NET Core," Microsoft Learn. Accessed: Nov. 10, 2026. [Online]. Available: https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication

[10] Microsoft, "Azure Linux virtual machines documentation," Microsoft Learn. Accessed: Nov. 10, 2026. [Online]. Available: https://learn.microsoft.com/azure/virtual-machines/linux/

[11] Microsoft, "Azure Functions isolated worker process for .NET," Microsoft Learn. Accessed: Nov. 10, 2026. [Online]. Available: https://learn.microsoft.com/azure/azure-functions/dotnet-isolated-process-guide

[12] Docker Inc., "Docker Compose quickstart," Docker Docs. Accessed: Nov. 10, 2026. [Online]. Available: https://docs.docker.com/compose/gettingstarted/

[13] Postman Inc., "Postman environments and variables," Postman Learning Center. Accessed: Nov. 10, 2026. [Online]. Available: https://learning.postman.com/docs/sending-requests/variables/environment-variables/

[14] Docker Inc., "Docker Hub documentation," Docker Docs. Accessed: Nov. 10, 2026. [Online]. Available: https://docs.docker.com/docker-hub/

## 16. Changelog

### Part 3 — Gateway and Azure VM deployment

- Integrated the ASP.NET Core Gateway with the Functions backend.
- Added user registration and login with JWT bearer authentication.
- Added Staff/Admin role restrictions for protected operations.
- Deployed the Gateway, Functions and Azurite containers to an Azure Linux VM
  using Docker Compose.

### Part 2 — Queue processing and Docker Compose

- Added asynchronous order processing through `order-processing-queue`.
- Added the `ProcessOrderQueue` trigger and Orders table lifecycle tracking.
- Added Docker Compose orchestration for the Functions application and Azurite.
