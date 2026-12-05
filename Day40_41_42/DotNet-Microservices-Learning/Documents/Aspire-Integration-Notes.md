# .NET Aspire Integration – RetailOrdering

## 1. Objective

Integrate .NET Aspire 17.0.0 into the existing RetailOrdering microservices solution and use Aspire AppHost to orchestrate the existing services.

**Technology Stack**
- .NET 10
- .NET Aspire CLI 17.0.0
- ASP.NET Core Web API
- YARP API Gateway
- Visual Studio 2026

## 2. Existing Solution Structure

```text
RetailOrdering/
├── ProductService.API/
├── OrderService.API/
├── ApiGateway/
└── RetailOrdering.slnx
```

## 3. Install Aspire CLI

Open PowerShell in the solution directory.

Install Aspire CLI:

```powershell
dotnet tool install -g Aspire.Cli
```

Verify installation:

```powershell
aspire --version
```

Installed version: **17.0.0**

## 4. Initialize Aspire

Run:

```powershell
aspire init
```

Selections:
- AppHost language: C# (.NET)
- Configure AI agent environments: No (`n`)

Aspire generated the following project:

```text
RetailOrdering.AppHost/
├── AppHost.cs
├── appsettings.json
├── appsettings.Development.json
├── aspire.config.json
├── RetailOrdering.AppHost.csproj
└── Properties/
    └── launchSettings.json
```

## 5. Add AppHost to the Solution

The AppHost folder was created, but it was not initially included in the solution.

Add it:

```powershell
dotnet sln add .\RetailOrdering.AppHost\RetailOrdering.AppHost.csproj
```

Verify:

```powershell
dotnet sln list
```

The solution now contains four projects:
1. ProductService.API
2. OrderService.API
3. ApiGateway
4. RetailOrdering.AppHost

## 6. Understand AppHost Project Configuration

File: `RetailOrdering.AppHost.csproj`

Target framework: `net10.0`

Installed packages:

```xml
<ItemGroup>
    <PackageReference Include="Aspire.Hosting.AppHost" Version="17.0.0" />
    <PackageReference Include="Aspire.Hosting.Dotnet" Version="17.0.0" />
</ItemGroup>
```

These packages provide Aspire's AppHost orchestration capabilities and .NET project integration.

## 7. Configure AppHost

File: `RetailOrdering.AppHost/AppHost.cs`

Initially generated code:

```csharp
var builder = DistributedApplication.CreateBuilder(args);

builder.Build().Run();
```

Updated code to register the existing microservices:

```csharp
var builder = DistributedApplication.CreateBuilder(args);

// Register ProductService
var productService = builder.AddDotnetProject(
    "productservice",
    "../ProductService.API/ProductService.API.csproj");

// Register OrderService
var orderService = builder.AddDotnetProject(
    "orderservice",
    "../OrderService.API/OrderService.API.csproj");

// Register API Gateway
var apiGateway = builder.AddDotnetProject(
    "apigateway",
    "../ApiGateway/ApiGateway.csproj");

builder.Build().Run();
```

**Explanation:**

- `CreateBuilder()` initializes the Aspire distributed application.
- `AddDotnetProject()` registers an existing .NET project as an Aspire resource.
- The first argument specifies the logical resource name.
- The second argument specifies the relative project file path.
- `Build().Run()` builds and starts the distributed application.

## 8. Build AppHost

Run from the solution root:

```powershell
dotnet build .\RetailOrdering.AppHost\RetailOrdering.AppHost.csproj
```

**Result:** Build succeeded.

## 9. Run the Distributed Application

Run:

```powershell
aspire run --project .\RetailOrdering.AppHost\RetailOrdering.AppHost.csproj
```

Aspire started all three registered services and opened the Aspire Dashboard.

### Dashboard verification

| Service | Endpoint | Status |
|---|---|---|
| ProductService | https://localhost:7001 | Running |
| OrderService | https://localhost:7002 | Running |
| ApiGateway | https://localhost:7113 | Running |

Dashboard URL observed during this run:

`http://localhost:17045`

The dashboard port may change between runs.

## 10. What We Achieved

Before Aspire:
- We started each microservice separately.
- We managed multiple terminals to run the application.

After Aspire:
- AppHost manages the startup of all three services.
- Services appear as resources in the Aspire Dashboard.
- We can monitor their resource status and endpoints centrally.

### Current Architecture

```text
             Aspire AppHost
                   |
          +--------+--------+
          |        |        |
          v        v        v
       Product   Order    API Gateway
       Service   Service
          |        |
          +--------+
                   |
             Aspire Dashboard
```

## 11. What Is Still Pending?

This milestone implements **Aspire orchestration only**.

The following are not yet implemented:

- Aspire ServiceDefaults project.
- Aspire service discovery configuration.
- Replacing the hardcoded ProductService URL in OrderService.
- Dynamic ProductService destination discovery in YARP.
- Testing dynamic instance registration and removal through Aspire.

Our existing YARP static destinations and health checks remain unchanged.

**Important:** Starting services through Aspire does not automatically enable service discovery or dynamic YARP destination updates.

## 12. Git Commands

Check changes:

```powershell
git status
```

Stage changes:

```powershell
git add .
```

Commit:

```powershell
git commit -m "Integrate .NET Aspire for microservices orchestration"
```

Push:

```powershell
git push origin main
```

## 13. Next Implementation Milestone

### Aspire Service Discovery

1. Configure service defaults and service discovery.
2. Configure OrderService to discover ProductService using a logical service name.
3. Remove the hardcoded ProductService base address.
4. Test OrderService-to-ProductService communication.
5. Integrate discovered instances with YARP.
6. Test dynamic destination updates and instance failure scenarios.

---

**Milestone Status:** Aspire AppHost integration and orchestration completed successfully.