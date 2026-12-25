# OrderFlow: Project Structure and Technology Choices

OrderFlow is an order and inventory system built to practise DevOps end to end. The business logic is deliberately small, so most of the effort goes into delivery, infrastructure and monitoring.

## 1. How it works

```mermaid
flowchart LR
    UI[Angular] --> GW[API Gateway<br/>YARP]
    GW --> P[Product Service]
    GW --> O[Order Service]
    GW --> I[Inventory Service]
    P --> PDB[(products_db)]
    O --> ODB[(orders_db)]
    I --> IDB[(inventory_db)]
    O <-->|events| K{{Kafka}}
    I <-->|events| K
    K --> N[Notification Service]
```

1. Order Service saves an order as `Pending` and publishes `OrderPlaced`.
2. Inventory Service tries to reserve stock, then publishes `StockReserved` or `StockUnavailable`.
3. Order Service marks the order `Confirmed` or `Rejected`.
4. Notification Service logs a simulated message to the customer.

| Topic | Events | Producer | Consumers |
|---|---|---|---|
| `orders` | `OrderPlaced` | Order | Inventory |
| `inventory` | `StockReserved`, `StockUnavailable` | Inventory | Order, Notification |

The website calls the services over HTTP. Until the gateway and Product Service exist (step 6), Angular's development server forwards each call to the right service, and the product names are a fixed list in the website.

Messages use the order ID as the key, so events for one order stay in sequence within each topic.

## 2. Folder structure

Folders are added in the step that needs them, not all at once. The step numbers refer to section 5.

```plaintext
OrderFlow/
├── src/
│   ├── Services/
│   │   ├── OrderService/            # Step 1
│   │   ├── InventoryService/        # Step 1
│   │   ├── ProductService/          # Step 6
│   │   └── NotificationService/     # Step 6
│   ├── Shared/
│   │   └── OrderFlow.Contracts/     # Step 1: event definitions only
│   ├── ApiGateway/                  # Step 6
│   └── Frontend/orderflow-web/      # Step 1: the Angular website
├── tools/
│   └── OrderFlow.Lab/               # Step 1: shows what is inside Kafka, never deployed
├── scripts/                         # Step 1: start everything locally, commit and push
├── tests/
│   ├── OrderService.Tests/          # Step 3
│   ├── InventoryService.Tests/      # Step 3
│   └── IntegrationTests/            # Step 3
├── deploy/
│   ├── postgres/                    # Step 1: creates databases and users
│   ├── kubernetes/                  # Step 4: plain manifests, written first
│   └── helm/orderflow/              # Step 4: the manifests as a chart
├── monitoring/
│   ├── prometheus/                  # Step 5: alert rules
│   └── grafana/                     # Step 5: dashboards as JSON
├── infrastructure/
│   ├── terraform/                   # Step 7: Azure resources
│   └── ansible/                     # Step 8: Jenkins and SonarQube VM
├── .github/workflows/               # Step 3
├── dotnet-tools.json                # Step 1: fixes the version of dotnet ef
├── docker-compose.yml               # Step 1: Kafka, PostgreSQL. Step 2: services
├── Jenkinsfile                      # Step 8
├── OrderFlow.slnx
└── README.md
```

Each service is a single project:

```plaintext
OrderService/
├── Endpoints/       # HTTP API
├── Domain/          # Entities and business rules
├── Data/            # DbContext and migrations
├── Messaging/       # Kafka producer, consumer and outbox (outbox: task 1.13)
├── Program.cs
└── Dockerfile       # Step 2
```

**Why one repository?** One place for code, pipelines and infrastructure is easier for one person. Path filters let CI build only the services that changed.

**Why one project per service?** Four Clean Architecture layers per service would mean 16 projects for very little logic. Folders give enough separation here.

**Why is `Contracts` the only shared project?** Sharing business code or entities would tie the services together, so they could no longer be changed and deployed independently.

## 3. Technologies and why

### Application

| Technology | Used for | Why |
|---|---|---|
| .NET 10 (LTS) | Services and gateway | Familiar, and has long-term support |
| Angular 21, TypeScript | The website: shop, orders and stock | Shows the whole flow, and gives the pipelines a second type of build |
| YARP | API gateway | One entry point, configured in .NET |
| PostgreSQL | One database per service on one server | Free, runs well in containers, and is available as a managed Azure service |
| EF Core | Data access and migrations | Each service owns and versions its schema |
| Apache Kafka (KRaft mode) | Events between services | Teaches partitions, consumer groups and offsets. KRaft needs no ZooKeeper |
| Kafka UI | Looking inside Kafka during development | Kafka has no built-in UI. Optional, because it needs extra memory |
| Confluent.Kafka | .NET Kafka client | Used directly, so Kafka concepts are not hidden behind a framework |

### Delivery

| Technology | Used for | Why |
|---|---|---|
| Git and GitHub | Source control, pull requests | Everything else is triggered from here |
| Docker, Docker Compose | Images and local environment | The same image runs locally, in CI and in Azure |
| xUnit, Testcontainers | Unit and integration tests | Integration tests run against real PostgreSQL and Kafka |
| GitHub Actions | First CI/CD pipeline | No server to maintain |
| Jenkins | The same pipeline, rebuilt | Common in enterprises, and teaches agents and server management |
| SonarQube | Code quality and coverage | A quality gate stops poor code from progressing |

### Platform

| Technology | Used for | Why |
|---|---|---|
| Kubernetes | Running the services | Self-healing, scaling and rolling updates |
| Helm | Packaging the manifests | One chart with different values per environment, plus rollback |
| Terraform | Creating Azure resources | Repeatable, and can be destroyed after use to save money |
| Ansible | Configuring the Jenkins and SonarQube VM | Terraform creates the VM, Ansible sets up what runs on it |
| Azure AKS, ACR, Key Vault | Cluster, image registry, secrets | Managed services that match AZ-104 and AZ-400 topics |
| Prometheus | Metrics and alerts | The usual choice for Kubernetes |
| Grafana | Dashboards | Shows latency, errors and Kafka consumer lag in one place |

## 4. Key decisions

| Decision | Reason |
|---|---|
| Separate database and user per service | Services cannot read or change each other's data |
| Outbox pattern | An event is not lost if a service crashes after saving to its database |
| Consumers record processed event IDs | Kafka can deliver twice, and stock must only be reduced once |
| Migrations run as a separate job in Kubernetes | Several replicas should not migrate the same database at once |
| SonarQube Cloud with GitHub Actions, self-hosted SonarQube with Jenkins | The free self-hosted edition does not analyse pull requests, and GitHub's runners cannot reach a server on a local machine |
| No secrets in Git | Local values go in an ignored `.env` file, Azure values in Key Vault |

**Left out for now:** Redis, Entra ID login, CQRS, full DDD and OpenTelemetry tracing. They add work without teaching the tools this project is for, and can be added later.

## 5. Build order

| Step | Focus | Done when |
|---|---|---|
| 1 | Order and Inventory services with Kafka, and the website | An order placed on the website reduces stock through an event |
| 2 | Docker Compose | One command starts everything |
| 3 | Tests, GitHub Actions, SonarQube | A failed quality gate blocks a pull request |
| 4 | Local Kubernetes, then Helm | A release can be upgraded and rolled back |
| 5 | Prometheus and Grafana | A dashboard shows latency, errors and Kafka lag |
| 6 | Product and Notification services, gateway | The full app runs locally |
| 7 | Terraform, AKS, ACR and Key Vault | Azure can be created and destroyed from code |
| 8 | Ansible and Jenkins | Jenkins runs the same pipeline as GitHub Actions |
