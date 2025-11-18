namespace Spark.Core.Messages
{
    /// <summary>
    /// Exception and error messages
    /// </summary>
    public static class ExceptionMessages
    {
        // Validation
        public const string ValidationError = "One or more validation errors occurred";
        public const string InvalidInput = "Invalid input provided";

        // Authentication & Authorization
        public const string Unauthorized = "Unauthorized access. Please authenticate.";
        public const string UnauthorizedAnonymous = "Authentication required to access this resource";
        public const string Forbidden = "You do not have permission to perform this action";
        public const string ForbiddenResource = "Access to this resource is forbidden";
        public const string InvalidCredentials = "Invalid username or password";
        public const string TokenExpired = "Your session has expired. Please login again.";
        public const string TokenInvalid = "Invalid authentication token";

        // Not Found
        public const string ResourceNotFound = "The requested resource was not found";
        public const string EntityNotFound = "{0} with id '{1}' was not found";
        
        // Conflict
        public const string ResourceConflict = "A conflict occurred with the current state of the resource";
        public const string DuplicateResource = "A resource with the same identifier already exists";
        public const string EmailExists = "An account with this email already exists";
        
        // Bad Request
        public const string BadRequest = "The request could not be processed";
        public const string InvalidOperation = "The operation is not valid for the current state";
        public const string MissingRequired = "Required field '{0}' is missing";
        public const string InvalidFormat = "Field '{0}' has an invalid format";
        
        // Business Logic
        public const string BusinessRuleViolation = "Business rule violation: {0}";
        public const string OperationNotAllowed = "This operation is not allowed";
        public const string MaxLimitReached = "Maximum limit of {0} has been reached";
        
        // Server Errors
        public const string InternalServerError = "An error occurred while processing your request. Please try again later.";
        public const string DatabaseError = "A database error occurred. Please contact support.";
        public const string ServiceUnavailable = "The service is temporarily unavailable. Please try again later.";
        
        // Generic
        public const string UnexpectedError = "An unexpected error occurred";
        public const string ContactSupport = "Please contact support if this problem persists. Error ID: {0}";
    }
}
