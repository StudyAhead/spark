using Spark.Libraries.BackgroundServices.BackgroundTask;
using Spark.Libraries.BackgroundServices.Settings;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Spark.Core.Messages;
using System.Collections.Concurrent;

namespace Spark.Libraries.BackgroundServices.Workers
{
    public class WorkerService<TQueue> : BackgroundService where TQueue : IBackgroundTaskQueue
    {
        private readonly TQueue _taskQueue; // Queue for tasks that workers will process
        private readonly ConcurrentBag<(Task WorkerTask, CancellationTokenSource CancellationTokenSource)> _workers = new(); // Collection to track active workers and their cancellation tokens
        private readonly SemaphoreSlim _semaphore = new(1, 1); // Semaphore to ensure thread-safe scaling
        private readonly WorkerSetting _workerSettings; // Worker settings from app configuration
        private readonly ILogger<WorkerService<TQueue>> _logger; // Logger for the service

        public WorkerService(TQueue taskQueue, IOptions<WorkerSetting> options, ILogger<WorkerService<TQueue>> logger)
        {
            _taskQueue = taskQueue; // Inject the task queue
            _workerSettings = options.Value; // Inject the worker settings

            // Logs
            _logger = logger;

            _logger.LogInformation(LogMessages.InitLogMessage, typeof(TQueue).Name);
            _logger.LogInformation(
                "[WorkerService] Initialized with settings: MinWorkers={MinWorkers}, MaxWorkers={MaxWorkers}, ScaleInterval={ScaleInterval} seconds, TaskThresholdToScaleUp={TaskThresholdToScaleUp}, TaskThresholdToScaleDown={TaskThresholdToScaleDown}",
                _workerSettings.MinWorkerCount,
                _workerSettings.MaxWorkerCount,
                _workerSettings.ScaleInterval,
                _workerSettings.TaskThresholdToScaleUp,
                _workerSettings.TaskThresholdToScaleDown
            );

        }

        public int WorkerCount => _workers.Count; // Property to get the current number of active workers

        // Main execution loop for the background service
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Initialize with the default number of workers
            for (int i = 0; i < _workerSettings.MinWorkerCount; i++)
            {
                AddWorker(stoppingToken);
            }

            // Start monitoring and scaling workers
            await Task.Run(() => MonitorAndScaleAsync(stoppingToken), stoppingToken);

            // Keep the service running indefinitely until stopped
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }

        // Monitors the queue and scales workers up or down based on task demand
        public async Task MonitorAndScaleAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("[AutoScale] Monitoring and scaling workers...");
            while (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogDebug("[AutoScale] Checking task demand...");
                try
                {
                    // Wait for the next scaling interval
                    await Task.Delay(_workerSettings.ScaleInterval, stoppingToken);

                    var pendingTaskCount = _taskQueue.PendingTaskCount; // Get the number of pending tasks in the queue

                    // Ensure only one scaling operation happens at a time
                    await _semaphore.WaitAsync(stoppingToken);
                    try
                    {
                        // Scale up: Add more workers if pending tasks are high and worker count is below maximum
                        if (pendingTaskCount > _workerSettings.TaskThresholdToScaleUp && _workers.Count < _workerSettings.MaxWorkerCount)
                        {
                            var additionalWorkers = Math.Min(_workerSettings.MaxWorkerCount - _workers.Count, pendingTaskCount - _workers.Count);
                            for (int i = 0; i < additionalWorkers; i++)
                            {
                                AddWorker(stoppingToken);
                            }
                            _logger.LogInformation("[AutoScale] Scaled up workers to {Count}", _workers.Count);
                        }

                        // Scale down: Remove workers if task demand is low and worker count is above minimum
                        else if (pendingTaskCount < _workerSettings.TaskThresholdToScaleDown && _workers.Count > _workerSettings.MinWorkerCount)
                        {
                            var workersToRemove = _workers.Count - _workerSettings.MinWorkerCount;
                            for (int i = 0; i < workersToRemove; i++)
                            {
                                await RemoveWorker();
                            }
                            _logger.LogInformation("[AutoScale] Scaled down workers to {Count}", _workers.Count);
                        }
                    } finally
                    {
                        _semaphore.Release(); // Release the semaphore after scaling
                    }
                } catch (Exception ex)
                {
                    // Log errors during scaling
                    _logger.LogError(ex, "[Error] Scaling failed: {Message}", ex.Message);
                }
            }
        }

        // Adds a new worker to process tasks from the queue
        public void AddWorker(CancellationToken stoppingToken)
        {
            var cts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken); // Create a linked token to allow individual cancellation
            var workerTask = Task.Run(async () =>
            {
                while (!cts.Token.IsCancellationRequested)
                {
                    try
                    {
                        // Dequeue a work item and process it
                        var workItem = await _taskQueue.DequeueAsync(cts.Token);
                        await workItem(cts.Token);
                    } catch (OperationCanceledException)
                    {
                        break; // Graceful cancellation
                    } catch (Exception ex)
                    {
                        // Log errors from task processing
                        _logger.LogError(ex, "[Worker] Error: {Message}", ex.Message);
                    }
                }
            }, cts.Token);

            // Add the new worker task and its cancellation token to the collection
            _workers.Add((workerTask, cts));
            _logger.LogInformation("[Worker] Added. Current worker count: {Count}", _workers.Count);
        }

        // Removes a worker from the collection and cancels its task
        public async Task RemoveWorker()
        {
            if (_workers.TryTake(out var worker)) // Safely remove a worker from the collection
            {
                await worker.CancellationTokenSource.CancelAsync(); // Signal the worker task to stop
                try
                {
                    await worker.WorkerTask; // Wait for the worker task to finish
                } catch (OperationCanceledException)
                {
                    // Ignore cancellation exceptions
                }
               _logger.LogInformation("[Worker] Removed. Current worker count: {Count}", _workers.Count);
            }
        }

        // Gracefully stops the service and ensures all worker tasks are completed
        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogWarning("[Service] Stopping...");

            // Cancel all worker tasks
            foreach (var worker in _workers)
            {
                await worker.CancellationTokenSource.CancelAsync();
            }

            // Wait for all worker tasks to complete
            await Task.WhenAll(_workers.Select(w => w.WorkerTask));
            _semaphore.Dispose(); // Dispose of the semaphore
            await base.StopAsync(cancellationToken);
        }
    }


}
