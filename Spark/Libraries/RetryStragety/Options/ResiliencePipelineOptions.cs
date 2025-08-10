namespace Spark.Libraries.RetryStragety.Options
{
    /// <summary>
    /// Options for Redis publisher configuration.
    /// </summary>
    public class ResiliencePipelineOptions
    {
        /// <summary>
        /// Name of the publisher instance.
        /// </summary>
        public string Name { get; set; } = "default";

        // Retry

        /// <summary>
        /// Number of retry attempts for failed operations.
        /// </summary>
        public int RetryCount { get; set; } = 3;

        /// <summary>
        /// Base delay in milliseconds for retry attempts.
        /// </summary>
        public int BaseDelayMilliseconds { get; set; } = 200;

        /// <summary>
        /// Maximum jitter in milliseconds added to the retry delay.
        /// </summary>
        public int JitterMilliseconds { get; set; } = 100;

        // Timeout per attempt

        /// <summary>
        /// Timeout duration in seconds for each retry attempt.
        /// </summary>
        public int TimeoutPerAttemptSeconds { get; set; } = 5;

        // Circuit breaker

        /// <summary>
        /// Minimum throughput required to keep the circuit breaker closed.
        /// </summary>
        public int MinimumThroughput { get; set; } = 5;

        /// <summary>
        /// Duration of the circuit breaker break in seconds.
        /// </summary>
        public double FailureRatio { get; set; } = 1.0;

        /// <summary>
        /// Duration of the break when the circuit is opened, in seconds.
        /// </summary>
        public int BreakDurationSeconds { get; set; } = 30;

        // Convenience props

        /// <summary>
        /// Base delay for retry attempts.
        /// </summary>
        public TimeSpan BaseDelay => TimeSpan.FromMilliseconds(BaseDelayMilliseconds);

        /// <summary>
        /// Maximum jitter added to the retry delay.
        /// </summary>
        public TimeSpan TimeoutPerAttempt => TimeSpan.FromSeconds(TimeoutPerAttemptSeconds);

        /// <summary>
        /// Duration of the circuit breaker break.
        /// </summary>
        public TimeSpan BreakDuration => TimeSpan.FromSeconds(BreakDurationSeconds);
    }
}
