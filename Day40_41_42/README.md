# .NET Microservices – Retail Ordering System

## Overview

This project demonstrates the development and integration of a Retail Ordering System using **.NET Microservices Architecture**.

The application is divided into independent services, each responsible for a specific business operation. It demonstrates synchronous HTTP communication, asynchronous messaging, API Gateway routing, service discovery, distributed application orchestration, and observability.

This repository contains the learning and implementation work completed during **Day 40, Day 41, and Day 42**.

## Technology Stack

| Technology | Purpose |
|---|---|
| C# | Programming language |
| .NET 10 | Application framework |
| ASP.NET Core Web API | Backend API development |
| RabbitMQ | Asynchronous message broker |
| YARP | API Gateway and reverse proxy |
| .NET Aspire | Distributed application orchestration |
| HttpClient / IHttpClientFactory | Service-to-service HTTP communication |
| OpenTelemetry | Application observability |
| Docker | Containerization |

## Architecture

The application follows Microservices Architecture.

### Main Microservices

**1. ProductService**
- Manages product information.
- Provides product details through REST APIs.
- Supports multiple service instances.

**2. OrderService**
- Handles customer order requests.
- Communicates with ProductService using HTTP.
- Validates product information.
- Creates orders.
- Publishes OrderCreated events to RabbitMQ.

**3. InventoryService**
- Consumes OrderCreated events from RabbitMQ.
- Processes incoming messages using BackgroundService.
- Acknowledges successfully processed messages.

### Supporting Components

**API Gateway – YARP**
- Acts as the single entry point for client requests.
- Routes requests to the appropriate microservices.
- Supports rate limiting and reverse proxy functionality.

**RabbitMQ**
- Enables asynchronous communication.
- Uses exchanges and queues to route messages.
- Supports publisher-consumer communication.

**.NET Aspire**
- Manages the distributed application.
- Configures service references and dependencies.
- Provides the Aspire Dashboard for monitoring.

**ServiceDefaults**
- Provides common service configurations.
- Supports service discovery, health checks, HTTP resilience, and OpenTelemetry.

## Application Workflow

The order processing workflow is:

1. Customer sends an order request.
2. YARP API Gateway receives the request.
3. Gateway forwards the request to OrderService.
4. OrderService communicates with ProductService using HTTP.
5. ProductService returns the requested product details.
6. OrderService validates the product and creates the order.
7. OrderService creates an OrderCreated event.
8. OrderMessagePublisher publishes the event to RabbitMQ.
9. RabbitMQ routes the message through the `order-events` Fanout Exchange.
10. The message is delivered to `inventory-queue`.
11. InventoryService consumes and processes the event.
12. InventoryService sends an ACK after successful processing.

## RabbitMQ Message Flow

**Producer → Publisher → Exchange → Queue → Consumer → ACK**

| Component | Implementation |
|---|---|
| Producer | OrderService |
| Event | OrderCreated |
| Publisher | OrderMessagePublisher |
| Exchange | order-events |
| Exchange Type | Fanout |
| Queue | inventory-queue |
| Consumer | OrderMessageConsumer |
| Acknowledgement | BasicAckAsync |

## Important Concepts Covered

- Microservices Architecture
- Monolithic vs Microservices
- Synchronous and Asynchronous Communication
- REST API
- Dependency Injection
- IHttpClientFactory
- RabbitMQ Publisher and Consumer
- Exchange and Queue
- Fanout Exchange
- Event-Driven Architecture
- Message Acknowledgement (ACK/NACK)
- BackgroundService
- API Gateway using YARP
- Reverse Proxy
- Rate Limiting
- Load Balancing
- Service Discovery
- .NET Aspire AppHost
- ServiceDefaults
- Service Replicas
- Health Checks
- Retry and Circuit Breaker
- OpenTelemetry

## Interview Preparation

The interview preparation document contains questions and answers covering .NET Microservices, RabbitMQ, YARP, .NET Aspire, Dependency Injection, service communication, load balancing, resilience, and project-based scenarios.

**Google Docs – Interview Questions and Answers:**

[Review Day40–Day42 Interview Preparation](https://docs.google.com/document/d/1u8oHG4PW1l-tkWQlOOuoUuwNuANQkwTo_XgR6scl1FU/edit?usp=sharing)

## Learning Outcomes

Through this project, I gained practical understanding of:

- Designing applications using Microservices Architecture.
- Implementing communication between independent services.
- Integrating RabbitMQ for asynchronous event processing.
- Developing an API Gateway using YARP.
- Managing distributed applications using .NET Aspire.
- Configuring service discovery and multiple replicas.
- Understanding distributed application monitoring using OpenTelemetry.
- Handling message acknowledgement and service failures.

## Future Enhancements

- Implement database persistence for all services.
- Implement actual inventory deduction.
- Add message retry and Dead Letter Queue handling.
- Implement idempotent message processing.
- Introduce the Transactional Outbox Pattern.
- Add authentication and authorization.
- Improve automated testing and production deployment.

## Conclusion

This project provides practical experience in developing distributed applications using .NET 10 Microservices Architecture. It demonstrates how independent services communicate through HTTP and RabbitMQ while using YARP and .NET Aspire to manage routing and orchestration.