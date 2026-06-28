namespace SigmaChat
{
    public static class ApiClientProvider
    {
        public static RestApiClient Instance { get; } = new RestApiClient();
    }
} 