using Talmatic.TaskManagement.Services.Interfaces;

namespace Talmatic.TaskManagement.Services;

public class TaskReassignmentBackgroundService(
    IServiceScopeFactory serviceScopeFactory,
    ILogger<TaskReassignmentBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Task Reassignment Background Service started");

        // Wait 2 minutes before first run to allow app initialization
        await Task.Delay(TimeSpan.FromMinutes(2), cancellationToken);

        while (!cancellationToken.IsCancellationRequested)
        {
            using var scope = serviceScopeFactory.CreateScope();

            var assignmentService = scope.ServiceProvider.GetRequiredService<ITaskAssignmentService>();

            try
            {
                logger.LogInformation("Running task reassignment cycle");
                await assignmentService.ReassignAllTasksAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error during task reassignment");
            }

            // Wait 2 minutes before next cycle
            await Task.Delay(TimeSpan.FromMinutes(2), cancellationToken);
        }
    }
}
