namespace Spark.Core.Constants
{
    public static class HostConstant
    {
        public static class LocalHost
        {
            public const string Gateway = "https://localhost:5001";
            public const string AuthenticationService = "https://localhost:7152";
            public const string UserService = "https://localhost:7242";
            public const string FlashcardService = "https://localhost:7031";
            public const string ChronosService = "https://localhost:7196";
        }

        public static class Production
        {
            public const string Gateway = "https://gateway.example.com";
            public const string AuthenticationService = "https://auth.example.com";
            public const string UserService = "https://user.example.com";
            public const string FlashcardService = "https://flashcard.example.com";
            public const string ChronosService = "https://chronos.example.com";
        }

    }
}
