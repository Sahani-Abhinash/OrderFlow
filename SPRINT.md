# OrderFlow Sprint Tasks

**How to use this list**

1. Do one task at a time, in order.
2. After each task, read the summary: what we did, why, and how to check it.
3. Tick a task (`[x]`) once it is done and checked. If you cannot explain it in your own words yet, ask before moving on.
4. At the end of a sprint, answer its checkpoint questions without looking at the notes, and tick those yourself.

The design and the reason for each technology are in [PROJECT_STRUCTURE.md](PROJECT_STRUCTURE.md).

## Duration

Estimates for 2 hours a day, including reading and debugging. Adjust them after Sprint 1, once you know your real pace.

| Sprint | Focus | Hours | Days |
|---|---|---|---|
| 0 | Setup and Git | 3.2 | Day 1 to 2 |
| 1 | Two services and Kafka | 17.5 | Day 3 to 11 |
| 2 | Docker | 5.5 | Day 12 to 14 |
| 3 | Tests, GitHub Actions and SonarQube | 8.5 | Day 15 to 18 |
| 4 | Kubernetes and Helm | 15.5 | Day 19 to 26 |
| 5 | Prometheus and Grafana | 8.0 | Day 27 to 30 |
| 6 | Complete the application | 9.8 | Day 31 to 34 |
| 7 | Azure and Terraform | 13.6 | Day 35 to 41 |
| 8 | Ansible and Jenkins | 11.5 | Day 42 to 47 |
| 9 | Finish | 5.2 | Day 48 to 50 |
| | **Total** | **98.3** | **50 days** |

## Sprint 0: Setup and Git (3.2 h)

- [x] 0.1 Check the installed tools: Git, .NET 10 SDK, Docker Desktop — 30 min
- [x] 0.2 Create the local Git repo with `.gitignore`, and make the first commit — 30 min
- [x] 0.3 Create the GitHub repo and push to it — 30 min
- [x] 0.4 Practise the workflow: branch, commit, pull request, merge — 1 h
- [ ] 0.5 Protect `main` so changes need a pull request — 15 min (postponed: do it just before 3.6)

**Checkpoint** — 30 min
- [x] What is the difference between merge, squash and rebase?
- [x] Why should nobody push directly to `main`?

## Sprint 1: Two services and Kafka (17.5 h)

**Order Service**
- [x] 1.1 Create the solution and an empty Order Service with a health endpoint — 45 min
- [x] 1.2 Run PostgreSQL in Docker, with a separate database and user per service — 1 h
- [x] 1.3 Add the `Order` entity, DbContext and first migration — 1.5 h
- [x] 1.4 Add endpoints to create and read an order (status `Pending`) — 1 h

**Inventory Service**
- [x] 1.5 Create Inventory Service with its own database and stock table — 1 h
- [x] 1.6 Add endpoints to set and read stock — 45 min

**Kafka**
- [x] 1.7 Run Kafka in Docker, then send and read messages from the command line — 1 h
- [x] 1.8 Create `OrderFlow.Contracts` with the event definitions — 30 min
- [x] 1.9 Publish `OrderPlaced` from Order Service — 1.5 h
- [x] 1.10 Consume `OrderPlaced` in Inventory Service and reserve stock — 2 h
- [x] 1.10a Build a practice page (OrderFlow Lab) to try each step by hand
- [ ] 1.10b Do the five experiments on the practice page
- [x] 1.11 Publish `StockReserved` or `StockUnavailable`, and update the order status — 1.5 h

**Reliability**
- [ ] 1.12 Ignore duplicate events by recording processed event IDs — 1 h
- [ ] 1.13 Add the outbox pattern, to both services that publish events — 2.5 h
- [ ] 1.14 Break it on purpose: stop Kafka, place an order, restart Kafka, check nothing was lost — 1 h

**Checkpoint** — 30 min
- [ ] What are a topic, partition, offset and consumer group?
- [ ] What goes wrong without the outbox pattern?
- [ ] Why can the same message arrive twice?

## Sprint 2: Docker (5.5 h)

- [ ] 2.1 Write a simple Dockerfile for Order Service and run it — 45 min
- [ ] 2.2 Convert it to a multi-stage build and compare image sizes — 45 min
- [ ] 2.3 Order the layers for faster builds, add `.dockerignore`, run as a non-root user — 45 min
- [ ] 2.4 Write the Dockerfile for Inventory Service — 30 min
- [ ] 2.5 Add both services to `docker-compose.yml` — 45 min
- [ ] 2.6 Add health checks, volumes and a `.env` file — 1 h
- [ ] 2.7 Start everything with one command and place an order — 30 min

**Checkpoint** — 30 min
- [ ] What is the difference between an image and a container?
- [ ] Why does a container use `postgres` as the host name instead of `localhost`?
- [ ] What happens to the data when a container is deleted?

## Sprint 3: Tests, GitHub Actions and SonarQube (8.5 h)

- [ ] 3.1 Write unit tests for the order and stock rules — 1 h
- [ ] 3.2 Write an integration test with Testcontainers — 2 h
- [ ] 3.3 Create a workflow that builds and tests on every pull request — 1 h
- [ ] 3.4 Add caching, and path filters so only changed services build — 1 h
- [ ] 3.5 Connect SonarQube Cloud and send it test coverage — 1 h
- [ ] 3.6 Block pull requests when tests or the quality gate fail — 30 min
- [ ] 3.7 Build Docker images and push them to GitHub Container Registry — 1 h
- [ ] 3.8 Open a bad pull request on purpose and watch it get blocked — 30 min

**Checkpoint** — 30 min
- [ ] What are a workflow, job, step and runner?
- [ ] What is the difference between CI and CD?
- [ ] Why tag images with the commit SHA instead of `latest`?

## Sprint 4: Kubernetes and Helm (15.5 h)

**Kubernetes**
- [ ] 4.1 Turn on a local cluster and learn the basic `kubectl` commands — 1 h
- [ ] 4.2 Deploy Order Service with a Deployment, then delete a pod and watch it return — 1 h
- [ ] 4.3 Add a Service, and call one pod from another — 45 min
- [ ] 4.4 Move settings to a ConfigMap and passwords to a Secret — 1 h
- [ ] 4.5 Run PostgreSQL and Kafka in the cluster with persistent storage — 2 h
- [ ] 4.6 Run database migrations as a Job — 1 h
- [ ] 4.7 Add liveness and readiness probes, plus CPU and memory limits — 1 h
- [ ] 4.8 Deploy Inventory Service and test the full order flow — 1 h
- [ ] 4.9 Expose the services outside the cluster — 1 h
- [ ] 4.10 Do a rolling update, then autoscale with an HPA — 1.5 h

**Helm**
- [ ] 4.11 Turn the manifests into a Helm chart — 2 h
- [ ] 4.12 Add separate values files for local and Azure — 45 min
- [ ] 4.13 Install, upgrade, break and roll back a release — 1 h

**Checkpoint** — 30 min
- [ ] What is the difference between a Pod, Deployment and Service?
- [ ] What is the difference between a liveness and a readiness probe?
- [ ] Is a Kubernetes Secret encrypted?
- [ ] What does Helm add over plain YAML files?

## Sprint 5: Prometheus and Grafana (8.0 h)

- [ ] 5.1 Add a `/metrics` endpoint to both services — 45 min
- [ ] 5.2 Install Prometheus and Grafana with Helm — 1 h
- [ ] 5.3 Make Prometheus collect metrics from both services — 45 min
- [ ] 5.4 Learn basic PromQL: request rate, error rate, 95th percentile latency — 1.5 h
- [ ] 5.5 Build a service dashboard and save it as JSON in Git — 1.5 h
- [ ] 5.6 Add Kafka consumer lag to the dashboard — 1 h
- [ ] 5.7 Create an alert, then trigger it by breaking a service — 1 h

**Checkpoint** — 30 min
- [ ] What is the difference between a counter, gauge and histogram?
- [ ] Why does Prometheus pull metrics instead of services pushing them?
- [ ] What does growing consumer lag tell you?

## Sprint 6: Complete the application (9.8 h)

- [ ] 6.1 Create Product Service, and load the website's products from it — 1 h
- [ ] 6.2 Create Notification Service, using its own consumer group — 1 h
- [ ] 6.3 Create the API gateway with YARP, and send the website's calls through it — 1 h
- [x] 6.4 Create the Angular app with a product list — 1.5 h (done early, after 1.11)
- [x] 6.5 Add the order form and order status page — 2 h (done early, after 1.11)
- [ ] 6.6 Add the new parts to Docker, the pipeline, Helm and monitoring — 2 h
- [ ] 6.7 Test the full flow from the browser — 45 min

**Checkpoint** — 30 min
- [ ] Why use an API gateway instead of calling each service directly?
- [ ] Why can Notification and Order both read the same event?

## Sprint 7: Azure and Terraform (13.6 h)

- [ ] 7.1 Set an Azure budget alert **before creating anything** — 20 min
- [ ] 7.2 Learn `init`, `plan`, `apply` and `destroy` with one resource group — 1 h
- [ ] 7.3 Store the Terraform state in Azure Storage — 45 min
- [ ] 7.4 Create the network and container registry (ACR) — 1 h
- [ ] 7.5 Create the AKS cluster and connect with `kubectl` — 1.5 h
- [ ] 7.6 Create the managed PostgreSQL server — 1 h
- [ ] 7.7 Create Key Vault and let the cluster read secrets from it — 1.5 h
- [ ] 7.8 Split the Terraform code into modules — 1.5 h
- [ ] 7.9 Deploy OrderFlow to AKS with Helm — 1.5 h
- [ ] 7.10 Deploy from GitHub Actions using OIDC, with no stored Azure password — 2 h
- [ ] 7.11 Destroy everything, recreate it from code, then destroy it again — 1 h

**Checkpoint** — 30 min
- [ ] What is Terraform state, and why keep it remote and locked?
- [ ] What happens if someone changes a resource by hand in the portal?
- [ ] How does AKS get permission to pull images from ACR?

## Sprint 8: Ansible and Jenkins (11.5 h)

- [ ] 8.1 Create a Linux VM with Terraform — 1 h
- [ ] 8.2 Connect with Ansible using an inventory and a first playbook — 1 h
- [ ] 8.3 Write roles to install Docker, Jenkins and SonarQube — 2.5 h
- [ ] 8.4 Run the playbook twice and confirm the second run changes nothing — 30 min
- [ ] 8.5 Set up Jenkins credentials and an agent — 1.5 h
- [ ] 8.6 Write a `Jenkinsfile` that builds and tests — 1.5 h
- [ ] 8.7 Add SonarQube, image push and Helm deployment stages — 2 h
- [ ] 8.8 Write a short comparison of Jenkins and GitHub Actions — 45 min
- [ ] 8.9 Destroy the VM and all other Azure resources — 15 min

**Checkpoint** — 30 min
- [ ] What is the difference between Terraform and Ansible?
- [ ] What does idempotent mean?
- [ ] When would you choose Jenkins over GitHub Actions?

## Sprint 9: Finish (5.2 h)

- [ ] 9.1 Practise troubleshooting: crashing pod, wrong image, wrong secret, full consumer lag — 2 h
- [ ] 9.2 Write the README with an architecture diagram and screenshots — 2 h
- [ ] 9.3 Tag release `v1.0.0` — 15 min
- [ ] 9.4 Explain the whole project aloud in 5 minutes, as in an interview — 1 h
