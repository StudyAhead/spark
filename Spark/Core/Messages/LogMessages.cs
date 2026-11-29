namespace Spark.Core.Messages
{
    /// <summary>
    /// Centralized log messages for consistent logging across the application
    /// </summary>
    public static class LogMessages
    {
        // Exception Logging
        public const string ApplicationExceptionOccurred = "Application exception occurred. Path: {Path}, StatusCode: {StatusCode}, Message: {Message}";
        public const string ValidationErrorOccurred = "Validation error occurred. Path: {Path}, ErrorCount: {ErrorCount}";
        public const string UnauthorizedAccessAttempt = "Unauthorized access attempt. Path: {Path}, User: {User}";
        public const string ResourceNotFound = "Resource not found. Path: {Path}";
        public const string BadRequest = "Bad request. Path: {Path}, Message: {Message}";
        public const string UnhandledExceptionOccurred = "Unhandled exception occurred. Path: {Path}, Method: {Method}, User: {User}, TraceId: {TraceId}";

        // Request/Response Logging
        public const string RequestReceived = "Request received. Path: {Path}, Method: {Method}, User: {User}";
        public const string RequestCompleted = "Request completed. Path: {Path}, StatusCode: {StatusCode}, Duration: {Duration}ms";
        public const string RequestFailed = "Request failed. Path: {Path}, StatusCode: {StatusCode}, Error: {Error}";

        // Database Logging
        public const string DatabaseQueryExecuted = "Database query executed. Query: {Query}, Duration: {Duration}ms";
        public const string DatabaseConnectionFailed = "Database connection failed. Error: {Error}";
        public const string DatabaseTimeoutOccurred = "Database timeout occurred. Query: {Query}, Timeout: {Timeout}s";

        // Authentication/Authorization Logging
        public const string UserAuthenticated = "User authenticated successfully. User: {User}, Method: {Method}";
        public const string UserAuthenticationFailed = "User authentication failed. User: {User}, Reason: {Reason}";
        public const string UserAuthorizationFailed = "User authorization failed. User: {User}, Resource: {Resource}, Action: {Action}";
        public const string TokenGenerated = "Token generated for user: {User}, ExpiresAt: {ExpiresAt}";
        public const string TokenValidationFailed = "Token validation failed. Token: {Token}, Reason: {Reason}";

        // Business Logic Logging
        public const string EntityCreated = "Entity created. Type: {Type}, Id: {Id}, By: {User}";
        public const string EntityUpdated = "Entity updated. Type: {Type}, Id: {Id}, By: {User}";
        public const string EntityDeleted = "Entity deleted. Type: {Type}, Id: {Id}, By: {User}";
        public const string EntityNotFound = "Entity not found. Type: {Type}, Id: {Id}";
        public const string BusinessRuleViolation = "Business rule violation. Rule: {Rule}, Entity: {Entity}, Details: {Details}";

        // External Service Logging
        public const string ExternalServiceCalled = "External service called. Service: {Service}, Endpoint: {Endpoint}";
        public const string ExternalServiceSuccess = "External service call successful. Service: {Service}, Duration: {Duration}ms";
        public const string ExternalServiceFailed = "External service call failed. Service: {Service}, Error: {Error}, StatusCode: {StatusCode}";
        public const string ExternalServiceTimeout = "External service timeout. Service: {Service}, Timeout: {Timeout}s";

        // Cache Logging
        public const string CacheHit = "Cache hit. Key: {Key}";
        public const string CacheMiss = "Cache miss. Key: {Key}";
        public const string CacheSet = "Cache set. Key: {Key}, ExpiresIn: {ExpiresIn}s";
        public const string CacheRemoved = "Cache removed. Key: {Key}";
        public const string CacheCleared = "Cache cleared. Pattern: {Pattern}";

        // Performance Logging
        public const string SlowQueryDetected = "Slow query detected. Query: {Query}, Duration: {Duration}ms, Threshold: {Threshold}ms";
        public const string HighMemoryUsage = "High memory usage detected. Current: {Current}MB, Threshold: {Threshold}MB";
        public const string LongRunningOperation = "Long running operation detected. Operation: {Operation}, Duration: {Duration}ms";

        // Worker/Background Job Logging
        public const string WorkerServiceInitialized = "[WorkerService] Initialized with task queue: {TaskQueueName}";
        public const string WorkerServiceInitializedWithSettings = "[WorkerService] Initialized with settings: MinWorkers={MinWorkers}, MaxWorkers={MaxWorkers}, ScaleInterval={ScaleInterval} seconds, TaskThresholdToScaleUp={TaskThresholdToScaleUp}, TaskThresholdToScaleDown={TaskThresholdToScaleDown}";
        public const string WorkerAutoScaleMonitoring = "[AutoScale] Monitoring and scaling workers...";
        public const string WorkerAutoScaleChecking = "[AutoScale] Checking task demand...";
        public const string WorkerScaledUp = "[AutoScale] Scaled up workers to {Count}";
        public const string WorkerScaledDown = "[AutoScale] Scaled down workers to {Count}";
        public const string WorkerScalingFailed = "[Error] Scaling failed: {Message}";
        public const string WorkerAdded = "[Worker] Added. Current worker count: {Count}";
        public const string WorkerRemoved = "[Worker] Removed. Current worker count: {Count}";
        public const string WorkerError = "[Worker] Error: {Message}";
        public const string WorkerServiceStopping = "[Service] Stopping...";
    }
}
