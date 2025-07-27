namespace Spark.Core.Constants
{
    public static class HostConstant
    {
        public static class LocalHost
        {
            public const string Gateway = "https://localhost:7085";
            public const string AuthenticationService = "https://localhost:7193";
            public const string UserService = "https://localhost:7039";
            public const string FlashcardService = "https://localhost:7001";
            public const string ChronosService = "https://localhost:7287";
        }

        public static class Production
        {
            public const string Gateway = "https://sa-gateway.azurewebsites.net";
            public const string AuthenticationService = "https://sa-authentication-service.azurewebsites.net";
            public const string UserService = "https://sa-user-service.azurewebsites.net";
            public const string FlashcardService = "https://sa-flashcard-service.azurewebsites.net";
            public const string ChronosService = "https://sa-chronos-service.azurewebsites.net";
        }

    }
}
