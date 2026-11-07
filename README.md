# CoffeeNChill Canteen Management System — Part 1 & Part 2

**Module:** Cloud Development B (CLDV6212/w)  
**Assessment:** Portfolio of Evidence — Part 1 (Azure Functions, Tables, Files & Docker Hub) & Part 2 (Queue Triggers & Docker Compose Orchestration)

## Overview

CoffeeNChill is a campus canteen management system being modernised into a cloud-enabled microservices platform. Part 1 laid the cloud foundation; Part 2 adds asynchronous order processing and multi-container orchestration:

- **Menu management** — Azure Table Storage accessed through HTTP-triggered Azure Functions, replacing paper menus and chalkboards.
- **Staff document management** — centralised storage for operational documents such as recipe sheets, cleaning manuals, and health & safety policies.
- **Asynchronous order processing** — orders are submitted via HTTP, placed onto an Azure Storage Queue, and processed by a queue-triggered function that tracks status in an Orders Azure Table.
- **Local development with Azurite** — the system can be developed and tested locally without an Azure subscription.
- **Containerisation** — the Functions app is packaged as a Docker image and published to Docker Hub.
- **Multi-container orchestration** — Azurite and the Functions app are started together with a single `docker-compose up` command, pulling the Functions image directly from Docker Hub.

## Architecture

```text
┌───────────────────────────┐
│   Azure Functions Host    │
│ (CoffeeNChill.Functions)  │
│                           │
│ Menu Functions ───────────┼──▶ Azure Table Storage
│ (Create/Read/Update/     │     (MenuItems table)
│  Delete/Category filter)  │
│                           │
│ Document Functions ───────┼──▶ Azure Blob Storage
│ (Upload/List/Download/   │     (staff-docs container)
│  Delete)                  │
└───────────────────────────┘
            │
            ▼
   Azurite (local storage emulator)
   Blob:  http://127.0.0.1:10000
   Queue: http://127.0.0.1:10001
   Table: http://127.0.0.1:10002
```

## Features

### Menu Management

- Create menu items
- List all menu items
- Filter menu items by category
- Retrieve a single menu item
- Update menu items with partial update support
- Delete menu items

### Staff Document Management

- Upload staff documents
- List uploaded documents
- Download documents
- Delete documents

### Order Processing

- Submit an order for asynchronous processing
- Automatic status tracking (Received → Preparing → Ready → Collected) via queue-triggered function

## Design Decisions

### Staff Document Storage

The assignment brief specifies an Azure File Share (`staff-docs`) for staff document storage. During local development, we found that **Azurite** — the local Azure Storage emulator — supports Blob Storage but does not support Azure File Share emulation.

To keep local development and testing fully functional against Azurite, staff document storage was implemented using **Azure Blob Storage** instead. The same logical container name (`staff-docs`) is preserved.

### Partial Updates on `UpdateMenuItem`

`UpdateMenuItem` supports partial updates, so a client can send only the field(s) they want to change, for example `{"Price": 30.00}`. Any omitted fields keep their existing stored values. The incoming JSON is merged with the existing entity before it is saved.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Azure Functions Core Tools v4](https://learn.microsoft.com/en-us/azure/azure-functions/functions-run-local)
- [Node.js](https://nodejs.org/) — required by Azurite
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- Azurite: `npm install -g azurite`

## Local Setup

### 1. Start Azurite

Azurite must be started with `--skipApiVersionCheck`. Newer versions of the Azure Storage SDK default to a REST API version that some Azurite builds may not recognise, which can otherwise cause storage requests to fail.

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

Or run/debug directly from Visual Studio using F5 or Ctrl+F5.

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
| POST | `/api/documents/upload` | Upload a staff document (`multipart/form-data`) |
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

### Order Processing (Queue-Based)

| Method | Route               | Description                                      |
|--------|----------------------|---------------------------------------------------|
| POST   | /api/orders/queue    | Submit a new order for asynchronous processing    |

Orders are accepted immediately (`202 Accepted`) and processed asynchronously via an Azure Storage Queue (`order-processing-queue`). A queue-triggered function picks up the message and progresses the order through the status lifecycle: `Received` → `Preparing` → `Ready` → `Collected`, persisting each status to the `Orders` Azure Table (PartitionKey: order date, RowKey: OrderId).

Example — queue a new order:

```bash
curl -X POST http://localhost:7071/api/orders/queue \
  -H "Content-Type: application/json" \
  -d "{
        \"orderId\":\"ORD-1001\",
        \"customerName\":\"Noma Ncube\",
        \"selectedItemSKUs\":[\"CAP-001\",\"MUF-003\"],
        \"totalPrice\":89.50
      }"
```

## Postman Collection

A Postman collection covering every endpoint above is available at [`/docs/CoffeeNChill.postman_collection.json`](./docs/CoffeeNChill.postman_collection.json).
It uses a `{{baseUrl}}` collection variable (default `http://localhost:7071`) so it can be pointed at a different host without editing individual requests.

## Docker

### Build the Functions image

```bash
docker build -t st10491804/coffeenchill-functions:v1.1 .
```

### Run Azurite in its own container

```bash
docker run -d --name coffeenchill-azurite --network coffeenchill-network --restart unless-stopped -p 10000:10000 -p 10001:10001 -p 10002:10002 -v c:\azurite-docker-data:/data st10491804/coffeenchill-azurite:v1.0
```

### Run the Functions container standalone

```bash
docker run -d --name coffeenchill-functions --network coffeenchill-network -p 7071:80 -e AzureWebJobsStorage="DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqF...;BlobEndpoint=http://coffeenchill-azurite:10000/devstoreaccount1;QueueEndpoint=http://coffeenchill-azurite:10001/devstoreaccount1;TableEndpoint=http://coffeenchill-azurite:10002/devstoreaccount1" st10491804/coffeenchill-functions:v1.1
```

### Running with Docker Compose (Part 2)

The full stack (Azurite + Functions app, pulling the published v2.0 image from Docker Hub) can now be started with a single command:

```bash
docker-compose up -d
```

This starts:
- `coffeenchill-azurite` — Blob (10000), Queue (10001), Table (10002)
- `coffeenchill-functions-app` — Functions host at `http://localhost:7071`, pulling `michael3z3/coffeenchill-functions:v2.0` from Docker Hub

To stop everything:

```bash
docker-compose down
```

## Docker Hub

- Functions image: https://hub.docker.com/r/st10491804/coffeenchill-functions — tag `v1.1`
- Azurite image: https://hub.docker.com/r/st10491804/coffeenchill-azurite — tag `v1.0`
- Functions image (Part 2): https://hub.docker.com/r/michael3z3/coffeenchill-functions — tag `v2.0`


## Part 2 Video Demonstration

https://youtu.be/rxsnnCWlFBI

## Part 2 - Person 2 Deliverables & Implementation Details

### Queue Trigger & Order Tracking (`ProcessOrderQueue`)
- **Queue Processor**: Created `ProcessOrderQueue.cs` with `[QueueTrigger("order-processing-queue")]` attribute to process orders asynchronously.
- **Table Storage Integration**: Created `OrderEntity.cs` mapping orders to the `Orders` Azure Table with `PartitionKey` (`OrderDate`) and `RowKey` (`OrderId`).
- **Status Lifecycle Simulation**: Simulated order preparation progression (`Received` -> `Preparing` -> `Ready` -> `Collected`).
- **Poison Message Configuration**: Added queue extension settings to `host.json` (`maxDequeueCount: 5`) to route failed messages to `order-processing-queue-poison`.

## Changelog

### Part 2 — Queue Triggers & Docker Compose Orchestration
- Added asynchronous order processing via Azure Storage Queue (`order-processing-queue`).
- New endpoint: `POST /api/orders/queue` — accepts and validates order submissions, returns `202 Accepted`.
- New queue-triggered function `ProcessOrderQueue` — consumes queue messages, writes to the `Orders` Azure Table, and simulates status progression (`Received` → `Preparing` → `Ready` → `Collected`).
- Added `docker-compose.yml` to orchestrate Azurite and the Functions app as a single stack, pulling the Functions image (`michael3z3/coffeenchill-functions:v2.0`) directly from Docker Hub.
- Fixed a Docker Compose YAML bug where Azurite's startup flags were malformed, causing the container to crash-loop on launch.
- Updated the Postman collection with new tests for the order queue endpoint (success and validation-failure cases), using the `{{baseUrl}}` variable for consistency with the rest of the suite.
- Added Part 2 demo video link below.

## Team Contributions

- **Sipho Chigwida (ST10488110)**
  - Part 1: Menu management — Azure Table Storage functions (create, read, update, delete, category filtering)
  - Part 2: Order producer — queue submission endpoint and order serialization
- **Anesu Murisi (ST10492047)**
  - Part 1: Staff document management — Azure Blob Storage functions (upload, list, download, delete)
  - Part 2: Queue-triggered function and Orders Azure Table integration (status lifecycle tracking)
- **Michael Ezeh (ST10467429)**
  - Part 1: Docker containerisation, Dockerfile, Docker Hub publishing
  - Part 2: Docker Compose orchestration and Docker Hub v2.0 image publishing
- **Nomathemba Ncube (ST10491804)**
  - Part 1: Testing, Postman collection, documentation, README improvements, bug fixes
  - Part 2: Testing, Postman collection updates, documentation, README improvements, Docker Compose bug fix, demo video

## Known Deviations from the Brief

- **Staff document storage uses Azure Blob Storage instead of Azure File Share** because Azurite does not support File Share emulation.
- The implementation is designed to be fully functional in local development and containerised environments.

## Part 3
Michael's Notes: For the part 3 of the project, I incoporated the well designed gateway built by Sipho and Anesu into a live deployment hosted on azure. 

The CoffeeNChill application was containerized using Docker and deployed to a Linux Virtual Machine hosted on Microsoft Azure. 
Separate Docker images were created for the Gateway and Functions applications and published to DockerHub. An Ubuntu 24.04 LTS VM was provisioned and configured 
with Docker and Docker Compose. A docker-compose.yml file was created on the VM to orchestrate the Gateway, Functions, and Azurite containers. 
After configuring the Azure Network Security Group to allow inbound traffic on port 8080, the application was successfully deployed and made publicly 
accessible through the Swagger interface hosted on the virtual machine.

Let it be known that this would be my first time using these technologies so I hereby state the reference of AI, Copilot to be specific that i used in navigating my way through the deployment of the application. I also used the Microsoft Azure documentation to help me understand how to deploy a dockerized application on a Linux VM hosted on Azure.

The BaseUrl for the project running live right now  is http://74.148.48.99:8080/swagger. Let it be also known that if this link does not work then, there 
is a possibility that it azure imght have terminated the VM due to inactivity or budget constraints.