# SCM-4082 – Events Booking Microservices

## 1. Project Overview

This project is developed as part of the Software Configuration Management (SCM) practical assignment.

It implements an Events Booking System using a microservices architecture consisting of two independent services:

- **BookingService (Service A):** Handles booking operations and API integrations.
- **TicketCapacityService (Service B):** Manages event resource capacities and seat reservations through gRPC.

The BookingService communicates with TicketCapacityService to reserve and release seats.

## 2. Assignment Configuration

| Configuration | Value |
|---|---|
| Assignment Number | 4082 |
| Project | Events |
| Service A | Booking |
| Service B | TicketCapacity |
| Kubernetes Namespace | `scm-4082` |
| Maximum Seats per Booking | 3 |

### Initial Resources

| Resource ID | Initial Capacity |
|---|---:|
| 4082-R1 | 4102 |
| 4082-R2 | 4107 |
| 4082-R3 | 4112 |

The configuration is stored in `assignment-config.json`.

## 3. Technologies Used

- C# and .NET
- ASP.NET Core Web API
- REST API and JSON
- gRPC and Protocol Buffers
- SOAP 1.1 and WSDL
- WebSocket
- JWT Authentication and Authorization
- Docker and Docker Compose
- Kubernetes
- Jenkins
- Git and GitHub
- Postman

## 4. System Architecture

### BookingService

Responsible for:
- Creating bookings.
- Retrieving booking information.
- Updating bookings.
- Cancelling bookings.
- REST API integration.
- SOAP availability integration.
- WebSocket notifications.
- JWT authentication and role-based authorization.

### TicketCapacityService

Responsible for:
- Managing event resource capacities.
- Reserving seats.
- Releasing seats.
- Preventing reservations beyond available capacity.
- Providing capacity operations through gRPC.

### Service Communication

BookingService communicates with TicketCapacityService through gRPC for capacity management.

## 5. Implemented Features

### REST API
- Create booking (POST).
- Retrieve bookings (GET).
- Update booking (PUT).
- Cancel booking (DELETE).
- JSON request validation.
- HTTP status code handling.
- Swagger/OpenAPI documentation.
- Maximum booking limit of 3 seats.

### gRPC
- Protocol Buffers contract.
- Typed gRPC client.
- Seat reservation and release.
- Capacity availability checks.
- Insufficient capacity handling.

### SOAP
- SOAP 1.1 integration.
- WSDL support.
- Read-only resource availability.
- SOAP Fault handling for invalid resources.

### WebSocket
- Persistent WebSocket connection.
- Client subscription.
- Subscription acknowledgment.
- Notifications for successful booking creation, updates, and cancellations.

### Security
- JWT authentication.
- Token validation.
- Role-based authorization.
- Admin-only update and cancellation operations.

## 6. Project Structure

```text
PROJECT_CONFIGURATION/
│
├── BookingService/
│   ├── Dockerfile
│   └── ...
│
├── TicketCapacityService/
│   ├── Dockerfile
│   ├── Data/
│   └── ...
│
├── k8s/
│   └── deployment.yaml
│
├── assignment-config.json
├── docker-compose.yml
├── Jenkinsfile
├── SCM-4082.slnx
└── .gitignore
```

## 7. Running the Project Locally

### Prerequisites
- .NET SDK
- Docker Desktop
- Docker Compose

### Configure Environment Variables

Create a local `.env` file containing the required JWT configuration.

Do not upload `.env` or secret values to GitHub.

### Run Both Services

From the project root directory:

```powershell
docker compose up --build -d
```

### Check Running Containers

```powershell
docker ps
```

### Local Service Ports

| Service | Port |
|---|---:|
| BookingService | 5049 |
| TicketCapacityService | 5096 |

Swagger/OpenAPI is available through the BookingService, subject to its configured application route.

## 8. Docker Images

The project contains separate Dockerfiles for both microservices.

Docker Hub repositories:

- `shahd1s/4082-booking-service`
- `shahd1s/4082-ticket-capacity-service`

Version 15 images were built and pushed successfully to Docker Hub.

## 9. Kubernetes Deployment

The Kubernetes resources are defined in:

`k8s/deployment.yaml`

The configuration includes:
- Namespace: `scm-4082`
- Booking Deployment and Service.
- TicketCapacity Deployment and Service.
- Internal service communication.
- JWT secret reference.

### Apply Kubernetes Configuration

```powershell
kubectl apply -f k8s/deployment.yaml
```

### Check Deployments

```powershell
kubectl get deployments -n scm-4082
```

### Check Pods

```powershell
kubectl get pods -n scm-4082
```

### Check Services

```powershell
kubectl get services -n scm-4082
```

### Check Deployment Rollout

```powershell
kubectl rollout status deployment/booking -n scm-4082
kubectl rollout status deployment/ticket-capacity -n scm-4082
```

### Access BookingService Locally

```powershell
kubectl port-forward -n scm-4082 service/booking 5049:8080
```

The BookingService can then be accessed through `http://localhost:5049`.

The Kubernetes deployment uses the `booking-secrets` Secret for the JWT signing key. The Secret must be configured in the namespace before deploying the BookingService.

## 10. Jenkins CI Pipeline

The project includes a `Jenkinsfile` defining the CI pipeline.

The pipeline includes:
1. Checkout source code from GitHub.
2. Restore .NET dependencies.
3. Build the solution.
4. Build Docker images for both services.

The Jenkins pipeline successfully completed Build #15.

Docker images were pushed manually to Docker Hub after successful image builds because of a Docker Hub authentication issue in the Jenkins environment.

Kubernetes deployment was applied and verified separately.

## 11. Testing

API testing was performed using Postman.

The tested functionality includes:
- Successful booking creation.
- Retrieving booking records.
- Invalid resource handling.
- Maximum booking limit validation.
- Insufficient capacity handling.
- Booking updates and cancellations.
- Admin authorization and access restrictions.
- gRPC communication and capacity checks.
- SOAP requests and fault handling.
- WebSocket notifications.
- JWT authentication and authorization.

The project was also verified after Kubernetes deployment, including a successful gRPC connectivity check through the BookingService.

## 12. GitHub Repository

**Repository:**  
https://github.com/shahdfathy079-byte/SCM-4082

**GitHub Profile:**  
https://github.com/shahdfathy079-byte

---

**Project:** SCM-4082 – Events Booking Microservices  
**Course:** Software Configuration Management