# CoffeeNChill Canteen Management System — Part 1

**Module:** Cloud Development B (CLDV6212/w)
**Assessment:** Portfolio of Evidence — Part 1 (Azure Functions, Tables, Files & Docker Hub)

## Overview

CoffeeNChill is a campus canteen management system being modernised into a
cloud-enabled microservices platform. Part 1 lays the cloud foundation:

- **Menu management** — Azure Table Storage, accessed via HTTP-triggered Azure
  Functions, replacing paper menus and chalkboards.
- **Staff document management** — centralised storage for operational
  documents (recipe sheets, cleaning manuals, health & safety policies),
  replacing the filing cabinet.
- **Local emulation** — all storage is emulated locally with Azurite so the
  system can be developed and tested without an Azure subscription.
- **Containerisation** — the Functions app is packaged as a standalone Docker
  image and published to Docker Hub.


## Architecture

```
                ┌───────────────────────────┐
                │   Azure Functions Host     │
                │  (CoffeeNChill.Functions)  │
                │                            │
                │  Menu Functions ───────────┼──▶ Azure Table Storage
                │  (Create/Read/Update/      │     (MenuItems table)
                │   Delete/Category filter)  │
                │                            │
                │  Document Functions ───────┼──▶ Azure Blob Storage
                │  (Upload/List/Download/    │     (staff-docs container)
                │   Delete)                  │
                └───────────────────────────┘
                            │
                            ▼
                  Azurite (local storage emulator)
                  Blob:  http://127.0.0.1:10000
                  Queue: http://127.0.0.1:10001
                  Table: http://127.0.0.1:10002
```

## Design Decisions

### Staff Document Storage: Blob Storage instead of Azure File Share

The assignment brief specifies an Azure File Share (`staff-docs`) for staff
document storage. During local development we found that **Azurite** — the
local Azure Storage emulator — only supports the Blob, Queue, and Table
services; it does not emulate Azure File Shares (see the official support
matrix: https://github.com/Azure/Azurite).

To keep local development and testing fully functional against Azurite, we
implemented staff document storage using **Azure Blob Storage** instead,
using the same logical container name (`staff-docs`) and preserving identical
Upload/List/Download/Delete behaviour via virtual "directory" paths encoded
in the blob name (e.g. `manuals/cleaning-guide.pdf`).

### Partial updates on `UpdateMenuItem`

`UpdateMenuItem` supports partial updates — a client can send only the
field(s) they want to change (e.g. `{"Price": 30.00}`) and any omitted
fields keep their existing stored value. This is handled by merging the
incoming request over the existing entity at the Function layer before
validation and persistence.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Azure Functions Core Tools v4](https://learn.microsoft.com/en-us/azure/azure-functions/functions-run-local)
- [Node.js](https://nodejs.org/) (required by Azurite)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- Azurite: `npm install -g azurite`

## Local Setup

### 1. Start Azurite

Azurite must be started with `--skipApiVersionCheck` — newer versions of the
Azure Storage SDKs default to a REST API version that this build of Azurite
does not yet recognise, which otherwise causes storage calls to fail with
`InvalidHeaderValue`.

```bash
azurite --location C:\azurite --debug C:\azurite\debug.log --skipApiVersionCheck
```

This starts:
- Blob service at `http://127.0.0.1:10000`
- Queue service at `http://127.0.0.1:10001`
- Table service at `http://127.0.0.1:10002`

### 2. Configure `local.settings.json`

In `CoffeeNChill.Functions/local.settings.json`:

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated"
  }
}
```

### 3. Run the Functions app

From the `CoffeeNChill.Functions` project folder:

```bash
dotnet build
func start
```

Or run/debug directly from Visual Studio (F5 / Ctrl+F5).

The app will start at `http://localhost:7071`.

## API Endpoints

### Menu Management

| Method | Route | Description |
|---|---|---|
| POST | `/api/menu` | Create a new menu item |
| GET | `/api/menu` | Get all menu items |
| GET | `/api/menu/category/{category}` | Get menu items by category |
| GET | `/api/menu/item/{category}/{id}` | Get a single menu item |
| PUT | `/api/menu/{category}/{id}` | Update a menu item (supports partial updates) |
| DELETE | `/api/menu/{category}/{id}` | Delete a menu item |

**Example — create a menu item:**
```bash
curl -X POST http://localhost:7071/api/menu \
  -H "Content-Type: application/json" \
  -d "{
        \"Category\":\"Hot Drinks\",
        \"SKU\":\"COF-001\",
        \"Name\":\"Espresso\",
        \"Description\":\"Strong shot\",
        \"Price\":25.00,
        \"IsAvailable\":true
      }"
```

**Example — partial update (price only):**
```bash
curl -X PUT http://localhost:7071/api/menu/Hot%20Drinks/COF-001 \
  -H "Content-Type: application/json" \
  -d "{\"Price\":22.00}"
```

### Staff Document Management

| Method | Route | Description |
|---|---|---|
| POST | `/api/documents/upload` | Upload a staff document (multipart/form-data) |
| GET | `/api/documents` | List all staff documents |
| GET | `/api/documents/download/{fileName}` | Download a staff document |
| DELETE | `/api/documents/{fileName}` | Delete a staff document |

**Example — upload a document:**
```bash
curl -X POST http://localhost:7071/api/documents/upload \
  -F "file=@C:\path\to\file.pdf" \
  -F "directoryName=manuals"
```

**Example — download a document:**
```bash
curl -i http://localhost:7071/api/documents/download/file.pdf --output file.pdf
```

## Postman Collection

A Postman collection covering every endpoint above is available at
[`/docs/CoffeeNChill.postman_collection.json`](./docs/CoffeeNChill.postman_collection.json).
It uses a `{{baseUrl}}` collection variable (default `http://localhost:7071`)
so it can be pointed at a different host without editing individual requests.

## Docker

### Build the Functions image

```bash
docker build -t st10491804/coffeenchill-functions:v1.1 .
```

### Run Azurite in its own container

```bash
docker run -d --name coffeenchill-azurite --network coffeenchill-network --restart unless-stopped -p 10000:10000 -p 10001:10001 -p 10002:10002 -v c:\azurite-docker-data:/data mcr.microsoft.com/azure-storage/azurite azurite --location /data --blobHost 0.0.0.0 --queueHost 0.0.0.0 --tableHost 0.0.0.0 --skipApiVersionCheck
```

### Run the Functions container standalone

```bash
docker run -d --name coffeenchill.functions --network coffeenchill-network -p 7071:80 -e AzureWebJobsStorage="DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;BlobEndpoint=http://coffeenchill-azurite:10000/devstoreaccount1;QueueEndpoint=http://coffeenchill-azurite:10001/devstoreaccount1;TableEndpoint=http://coffeenchill-azurite:10002/devstoreaccount1;" st10491804/coffeenchill-functions:v1.1
```

### Docker Hub

- Functions image: https://hub.docker.com/r/st10491804/coffeenchill-functions (tag: v1.1) — includes fix for AuthorizationLevel on document endpoints (was Function, now Anonymous)
- Azurite image: _TODO — Upstream baseline referenced from official Microsoft container registry image path: [mcr.microsoft.com/azure-storage/azurite](https://docker.com)

## Video Demonstration

_TODO — unlisted YouTube link demonstrating:_
- _Running both containers via `docker run`_
- _Successful execution of the Postman collection_
- _A walkthrough of the code architecture and design decisions_

## Team Contributions

- **Sipho Chigwida (ST10488110)** — Menu Management: Azure Table Storage functions (Create, Read, Update, Delete, category filtering)
- **Anesu Murisi (ST10492047)** — Staff Document Management: Azure Blob Storage functions (Upload, List, Download, Delete)
- **Michael Ezeh (ST10467429)** — Docker containerisation, Dockerfile, Docker Hub publishing
- **Nomathemba Ncube (ST10491804)** — Testing (Postman collection covering all endpoints), documentation, README, bug fixes (AuthorizationLevel and syntax error fixes on document functions), and video demonstration

## Known Deviations from the Brief

- **Staff document storage uses Azure Blob Storage instead of Azure File
  Share**, due to Azurite not supporting File Share emulation. See
  [Design Decisions](#design-decisions) above for details.
