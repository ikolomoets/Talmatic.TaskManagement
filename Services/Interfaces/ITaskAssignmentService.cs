namespace Talmatic.TaskManagement.Services.Interfaces;

public interface ITaskAssignmentService
{
    Task AssignTaskToUserAsync(Models.Task task);
    Task ReassignAllTasksAsync(CancellationToken cancellationToken);
}
