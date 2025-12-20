# 🔥 SPARK – Service Pack and Rapid Kit

**SPARK** is a powerful, opinionated starter toolkit for building enterprise-grade microservices with .NET 8. It provides essential configurations, integrated libraries, and best practices to accelerate development while maintaining consistency and quality across your microservices architecture.

[![.NET Version](https://img.shields.io/badge/.NET-8.0-blue.svg)](https://dotnet.microsoft.com/)
[![NuGet Version](https://img.shields.io/badge/NuGet-v1.7-orange.svg)](https://www.nuget.org/packages/SparkToolkit)
[![License](https://img.shields.io/badge/license-MIT-green.svg)](https://opensource.org/licenses/MIT)

---

## ✨ Key Features

### 🏗️ **Core Infrastructure**
- ✅ **Centralized Configuration** - Structured settings management with validation
- 🎯 **Dependency Injection** - Advanced DI patterns with service discovery
- 🛡️ **Global Exception Handling** - Comprehensive error management middleware with custom exception types
- 📊 **API Versioning** - Built-in versioning support with Swagger/Scalar documentation

### 🔄 **Message Queues & Communication**
- 🐰 **RabbitMQ Integration** - Full MassTransit support with consumer discovery and quorum queues
- 📨 **Redis Pub/Sub** - High-performance message publishing and subscription with automatic handler discovery
- ⚡ **Apache Kafka** - Enterprise-grade streaming platform support (Confluent.Kafka)
- 🎭 **MediatR CQRS** - Command/Query pattern with pipeline behaviors (Validation, Caching, Transaction)

### 💾 **Data Access & Storage**
- 🐘 **PostgreSQL** - Entity Framework Core 9.x with advanced configurations and interceptors
- 🍃 **MongoDB** - Document database support with repository patterns and aggregation pipelines
- 🔴 **Redis Caching** - Distributed caching with connection multiplexing (StackExchange.Redis)
- 📋 **Repository Pattern** - Abstracted data access layer with Specification pattern

### 🔐 **Security & Authentication**
- 🔑 **JWT Authentication** - Token-based authentication with Bearer support
- 🛡️ **Authorization** - Role-based and policy-based access control
- 🌐 **CORS Configuration** - Environment-based CORS policies

### 🔁 **Resilience & Reliability**
- 🔄 **Retry Strategies** - Configurable retry policies with exponential backoff using Polly
- ⚡ **Circuit Breaker** - Prevent cascade failures with circuit breaker pattern
- ⏱️ **Timeout Handling** - Per-attempt timeout configuration

### 📄 **Pagination**
- 📑 **Offset-based Pagination** - Traditional page/size pagination
- 🔗 **Cursor-based Pagination** - Efficient cursor pagination for large datasets
- 📊 **Pagination Metadata** - Automatic metadata middleware

### 🧪 **Development & Documentation**
- 📖 **Swagger/OpenAPI** - Auto-generated API documentation with Scalar UI
- ✅ **FluentValidation** - Comprehensive model validation with MediatR integration
- 🗺️ **AutoMapper** - Object mapping with profile configurations
- 🔧 **Background Services** - Scalable background task processing with auto-scaling workers

---

## 📦 Installation

```bash
dotnet add package SparkToolkit
```

---

## 🚀 Quick Start

### 1. **Basic Usage**

```csharp
var builder = WebApplication.CreateBuilder(args);

// Add SPARK libraries
builder.AddLibrary();

var app = builder.Build();

// Use SPARK middleware and configurations
await app.UseLibrary();
```

### 2. **Configuration Setup**

Add the following sections to your `appsettings.json`:

```json
{
  "DocumentApiSetting": {
    "Title": "My Microservice API",
    "Description": "A powerful microservice built with SPARK"
  },
  "RedisSetting": {
    "ClientName": "MyService",
    "Host": "localhost",
    "Port": 6379,
    "User": "default",
    "Password": "your-password"
  },
  "RabbitMqSetting": {
    "Host": "localhost",
    "Username": "guest",
    "Password": "guest",
    "Port": 5672
  },
  "PostgresSetting": {
    "ConnectionString": "Host=localhost;Database=mydb;Username=postgres;Password=password",
    "CommandTimeout": 30,
    "RetryCount": 3,
    "RetryDelay": 1000
  },
  "MongoSetting": {
    "Username": "admin",
    "Password": "password",
    "Host": "localhost",
    "Port": "27017",
    "DatabaseName": "mydatabase"
  },
  "JwtSetting": {
    "SecurityKey": "your-super-secret-key-here",
    "Issuer": "your-issuer",
    "Audience": "your-audience",
    "TokenExpiry": 3600,
    "RefreshTokenExpiry": 86400
  },
  "WorkerSetting": {
    "MinWorkerCount": 1,
    "MaxWorkerCount": 10,
    "ScaleInterval": 1800,
    "TaskThresholdToScaleUp": 50,
    "TaskThresholdToScaleDown": 20
  },
  "ResilienceDefaults": {
    "RetryCount": 3,
    "BaseDelayMilliseconds": 200,
    "JitterMilliseconds": 100,
    "TimeoutPerAttemptSeconds": 5,
    "MinimumThroughput": 5,
    "FailureRatio": 1.0,
    "BreakDurationSeconds": 30
  }
}
```

---

## 🔧 Advanced Usage

### **Message Queue Integration**

#### RabbitMQ with MassTransit
```csharp
builder.Services.AddMassTransitWithRabbitMq(
    builder.Configuration,
    typeof(Program).Assembly  // Consumer assemblies
);
```

#### Redis Pub/Sub
```csharp
// Register Redis Pub/Sub (both publisher and subscriber)
builder.Services.AddRedisPubSub(builder.Configuration);

// Or register only publisher
builder.Services.AddRedisPublisher(builder.Configuration);

// Or register only subscriber
builder.Services.AddRedisSubscriber(builder.Configuration);

// Register message handlers from assemblies
builder.Services.AddRedisMessageHandlers(typeof(Program).Assembly);

// Or register specific handlers
builder.Services.AddRedisMessageHandler<MyMessageHandler>("my-channel");
```

### **MediatR with Behaviors**
```csharp
builder.Services.AddMediatr(typeof(Program).Assembly);
```

Includes built-in behaviors:
- **ValidationBehaviour** - FluentValidation integration
- **CachingBehavior** - Automatic response caching with `[Cache]` attribute
- **TxBehavior** - Database transaction management

#### Command/Query Pattern
```csharp
// Define a command
public class CreateUserCommand : ICommand<UserDto>
{
    public string Name { get; set; }
    public string Email { get; set; }
}

// Define a query
public class GetUserQuery : IQuery<UserDto>
{
    public Guid UserId { get; set; }
}

// Handle with caching
[Cache("users", expirationTime: 300)]
public class GetUserQueryHandler : IQueryHandler<GetUserQuery, UserDto>
{
    public async Task<UserDto> Handle(GetUserQuery request, CancellationToken cancellationToken)
    {
        // Your logic here
    }
}
```

### **Entity Framework Configuration**
```csharp
// Base Entity with ID
public class MyEntity : BaseEntity<Guid>
{
    public string Name { get; set; } = string.Empty;
}

// Auditable Entity with CreatedAt, UpdatedAt, Version
public class MyAuditableEntity : BaseAuditableEntity<Guid>
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

// Trackable Entity with CreatedBy, UpdatedBy
public class MyTrackableEntity : BaseTrackableEntity<Guid>
{
    public string Name { get; set; } = string.Empty;
}

// Entity Configuration
public class MyEntityConfiguration : BaseConfiguration<MyEntity, Guid>
{
    public override void Configure(EntityTypeBuilder<MyEntity> builder)
    {
        base.Configure(builder);
        
        builder.Property(e => e.Name)
               .HasMaxLength(200)
               .IsRequired();
    }
}
```

### **Repository Pattern with Specification**
```csharp
// Using Specification pattern for complex queries
var spec = new Specification<User>
{
    Criteria = u => u.IsActive && u.Role == "Admin",
    Includes = new List<Expression<Func<User, object>>> { u => u.Profile },
    SortBy = "CreatedAt",
    IsAscending = false,
    Page = 1,
    PageSize = 20,
    AsNoTracking = true
};

var users = await _repository.GetListAsync(spec);

// Cursor-based pagination
var cursorSpec = new Specification<User>
{
    PaginationMode = PaginationMode.Cursor,
    Cursor = "encoded-cursor-string",
    CursorKeySelector = u => u.Id,
    PageSize = 20
};

// With projection (Specification<T, TResult>)
var projectedSpec = new Specification<User, UserDto>
{
    Criteria = u => u.IsActive,
    Selector = u => new UserDto { Id = u.Id, Name = u.Name }
};

var userDtos = await _repository.GetListAsync(projectedSpec);
```

### **Resilience Pipelines**
```csharp
// Register resilience pipelines
builder.Services.AddResiliencePipelines(builder.Configuration);

// Use in your services
public class MyService
{
    private readonly IResiliencePipelineFactory _pipelineFactory;
    
    public async Task<T> ExecuteWithResilienceAsync<T>(Func<Task<T>> action)
    {
        var pipeline = _pipelineFactory.GetPipeline("default");
        return await pipeline.ExecuteAsync(async ct => await action(), CancellationToken.None);
    }
}
```

### **Custom Exceptions**
```csharp
// Available exception types
throw new BadRequestException("Invalid input", new { Field = "email" });
throw new UnauthorizedException("Invalid token");
throw new ForbiddenException("Access denied");
throw new NotFoundException("User", userId);
throw new ConflictException("User already exists");
throw new UnprocessableEntityException("Cannot process request");
throw new BusinessException("Business rule violation");
throw new ServiceUnavailableException("Service temporarily unavailable");
throw new ServerErrorException("An unexpected error occurred");
```

### **Caching Service**
```csharp
public class MyService
{
    private readonly ICacheService _cacheService;

    // Get cached value
    var user = await _cacheService.GetAsync<User>("user:123");
    
    // Get with type prefix
    var user = await _cacheService.GetAsync<User>("users", "123");
    
    // Set cache with expiration (in minutes)
    await _cacheService.SetAsync("user:123", user, timeCache: 60);
    
    // Set multiple values
    await _cacheService.SetAsync(dictionary, type: "users", timeCache: 60);
    
    // Remove cache
    await _cacheService.RemoveAsync("user:123");
    
    // Remove all cache by type
    await _cacheService.RemoveTypeAsync("users");
}
```

### **Background Services**
```csharp
// Auto-scaling background worker
builder.Services.AddHostedService<WorkerService<MyTaskQueue>>();
```

---

## 📁 Project Structure

```
Spark/
├── Core/                              # Core abstractions and models
│   ├── Attributes/                    # Custom attributes (CacheAttribute, RedisMessageHandlerAttribute)
│   ├── Constants/                     # Application constants
│   │   ├── DefaultConstant.cs
│   │   ├── HostConstant.cs
│   │   ├── PolicyType.cs
│   │   ├── RedisEventConstant.cs
│   │   ├── StorageRedis.cs
│   │   ├── SystemConstant.cs
│   │   └── UserClaimType.cs
│   ├── Enums/                         # System and User enums
│   ├── Extensions/                    # Extension methods
│   │   ├── ConstantExtension.cs
│   │   ├── DateTimeExtensions.cs
│   │   ├── EnumExtensions.cs
│   │   ├── ExceptionExtensions.cs     # Custom exception types
│   │   └── IndentityExtension.cs
│   ├── Messages/                      # Centralized messages
│   │   ├── CommonMessages.cs
│   │   ├── ExceptionMessages.cs
│   │   └── LogMessages.cs
│   ├── Models/                        # DTOs, settings, and response models
│   │   ├── Common/                    # ApiResponse, ErrorResponse, ErrorValidation
│   │   └── Settings/                  # JWTSetting, MongoSetting, PostgresSetting
│   └── SeedWorks/                     # Base entities and abstractions
│       ├── Abstractions/              # IEntity, IAuditableEntity, ISoftDelete, etc.
│       └── Implements/                # BaseEntity, BaseAuditableEntity, BaseTrackableEntity
│
└── Libraries/                         # Implementation libraries
    ├── BackgroundServices/            # Background task processing
    │   ├── BackgroundTask/            # IBackgroundTaskQueue, BackgroundTaskQueue
    │   ├── Settings/                  # WorkerSetting
    │   └── Workers/                   # WorkerService
    ├── Cache/                         # Redis caching implementation
    │   ├── Helpers/                   # ProdCacheKey
    │   ├── Services/                  # CacheService
    │   ├── Settings/                  # RedisSetting
    │   ├── Extension.cs
    │   └── ICacheService.cs
    ├── DocumentApi/                   # Swagger/OpenAPI configuration
    │   ├── Settings/                  # DocumentApiSetting
    │   ├── Swagger/                   # SwaggerConfig, SwaggerGenConfig
    │   ├── Versions/                  # API versioning extensions
    │   └── Extension.cs
    ├── EntityFramework/               # EF Core configurations
    │   ├── BaseConfig/                # BaseConfiguration
    │   ├── Extensions/                # AuditExtensions, ModelBuilderExtension, QueryableExtensions
    │   └── Interceptors/              # AuditableEntityInterceptor
    ├── Mediatr/                       # MediatR pipeline behaviors
    │   ├── Behaviors/                 # CachingBehavior, ValidationBehaviour, TxBehavior
    │   ├── Contracts/                 # ICommand, IQuery, ICommandHandler, IQueryHandler, ITxRequest
    │   └── Extension.cs
    ├── MessageQueues/                 # Message queue implementations
    │   ├── RabbitMQ/                  # MassTransit integration
    │   │   ├── Options/               # RabbitMqSetting, MassTransitConfiguration
    │   │   ├── BaseConsumer.cs
    │   │   └── RabbitMqExtensions.cs
    │   └── RedisPubSub/               # Redis Pub/Sub
    │       ├── Options/               # RedisPubSubQueue, HandlerDiscovery, RedisPublishOptions
    │       ├── Publisher/             # IRedisPublishService, RedisPublishService
    │       ├── Settings/              # RedisMessage
    │       ├── Subscriber/            # IRedisMessageHandler, RedisSubscriberBackgroundService
    │       └── Extension.cs
    ├── Middlewares/                   # Custom middleware
    │   ├── GlobalException.cs         # Global exception handling
    │   ├── MiddlewareExtensions.cs
    │   └── PaginationMetadataMiddleware.cs
    ├── Mongo/                         # MongoDB support
    │   ├── Extensions/                # PipelineExtension
    │   └── ReferenceAttribute.cs
    ├── Pagination/                    # Pagination implementation
    │   ├── Helpers/                   # CursorHelper
    │   ├── Implements/                # PagedList (Offset & Cursor)
    │   ├── Models/                    # CursorMetadata, OffsetMetadata
    │   └── IPagedList.cs
    ├── Repositories/                  # Repository pattern implementation
    │   ├── Abstractions/              # ISqlRepository, IMongoRepository
    │   ├── Implements/                # SqlRepository, MongoRepository
    │   ├── Options/                   # Specification
    │   ├── Settings/                  # QueryOption
    │   └── Extension.cs               # IRepository interface
    ├── RetryStrategy/                 # Resilience with Polly
    │   ├── Options/                   # ResiliencePipelineOptions
    │   ├── Services/                  # IResiliencePipelineFactory, ResiliencePipelineFactory
    │   ├── Settings/                  # ResilienceDefaults
    │   └── Extension.cs
    ├── SystemConfig/                  # System configurations
    │   └── CorsConfig.cs
    ├── DependencyInjection.cs         # Main DI setup (AddLibrary, UseLibrary)
    └── ServiceCollectionExtensions.cs # Service registration helpers
```

---

## 🎯 Core Concepts

### **Base Entities**
All entities inherit from base classes providing:
- **BaseEntity<T>** - Basic entity with ID
- **BaseAuditableEntity<T>** - Adds CreatedAt, UpdatedAt, Version
- **BaseTrackableEntity<T>** - Adds CreatedBy, UpdatedBy for user tracking
- **ISoftDelete** - Interface for soft delete support

### **Message Handling**
- **Automatic Discovery** - Handlers are automatically registered via reflection
- **Typed Messages** - Strong typing with `ITypedMessageHandler<T>`
- **Channel-based Routing** - Redis Pub/Sub with channel-specific handlers
- **Resilience** - Built-in retry and circuit breaker support

### **Caching Strategy**
- **Distributed Caching** - Redis-based caching with connection pooling
- **Attribute-based** - Method-level caching with `[Cache]` attribute
- **Type-based Keys** - Organize cache by type prefixes
- **Flexible Expiration** - null (60 min default), 0 (indefinite), > 0 (custom minutes)

### **Specification Pattern**
- **Criteria** - Filter expressions
- **Includes** - Navigation property loading
- **Sorting** - Dynamic sort by property name
- **Pagination** - Offset or Cursor-based
- **Projection** - Select specific fields with `Selector`
- **No Tracking** - Optimize read-only queries

---

## 📚 Dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| Asp.Versioning.Mvc.ApiExplorer | 8.1.0 | API Versioning |
| AutoMapper | 14.0.0 | Object Mapping |
| Confluent.Kafka | 2.11.0 | Kafka Support |
| FluentValidation | 12.0.0 | Model Validation |
| MassTransit | 8.5.0 | RabbitMQ Integration |
| MediatR | 12.5.0 | CQRS Pattern |
| Microsoft.AspNetCore.Authentication.JwtBearer | 8.0.16 | JWT Auth |
| Microsoft.EntityFrameworkCore | 9.0.6 | ORM |
| Microsoft.Extensions.Caching.StackExchangeRedis | 10.0.1 | Redis Caching |
| MongoDB.Driver | 3.4.0 | MongoDB Support |
| Npgsql.EntityFrameworkCore.PostgreSQL | 9.0.4 | PostgreSQL Provider |
| Polly | 8.6.2 | Resilience |
| Scalar.AspNetCore | 2.4.13 | API Documentation UI |
| Swashbuckle.AspNetCore | 8.1.4 | OpenAPI/Swagger |

---

## 🌍 Environment Configuration

SPARK supports environment-specific configurations:

- **Development** - Full Swagger UI with Scalar documentation
- **Production** - Optimized settings with security headers
- **Staging** - Balanced configuration for testing

---

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes (`git commit -m 'Add some amazing feature'`)
4. Push to the branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

---

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

---

## 🆘 Support

- 📧 **Email**: support.study@gmail.com
- 🌐 **Website**: [max-h.vercel.app](https://max-h.vercel.app)
- 📦 **NuGet**: [SparkToolkit](https://www.nuget.org/packages/SparkToolkit)

---

**Built with ❤️ for the .NET community by [StudyAhead](https://github.com/StudyAhead)**
