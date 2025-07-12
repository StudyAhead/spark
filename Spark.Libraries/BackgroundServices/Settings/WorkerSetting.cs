namespace Spark.Libraries.BackgroundServices.Settings
{
    public class WorkerSetting
    {
        public int MinWorkerCount { get; set; } = 1; // Minimum number of workers to maintain
        public int MaxWorkerCount { get; set; } = 10; // Maximum number of workers to scale up to
        public int ScaleInterval { get; set; } = 30 * 60; // Time interval for monitoring and scaling workers. calculating by seconds
        public int TaskThresholdToScaleUp { get; set; } = 50; // Number of pending tasks to trigger scaling up
        public int TaskThresholdToScaleDown { get; set; } = 20; // Number of pending tasks to trigger scaling down
    }
}
