using Microsoft.EntityFrameworkCore;
using Talmatic.TaskManagement.Data;
using Talmatic.TaskManagement.Models;
using Talmatic.TaskManagement.Models.Enums;
using Talmatic.TaskManagement.Services.Interfaces;

namespace Talmatic.TaskManagement.Services;

public class TaskAssignmentService(
    ILogger<TaskAssignmentService> logger,
    AppDbContext context) : ITaskAssignmentService
{
    // Assign a task to an available user when task is created
    public async System.Threading.Tasks.Task AssignTaskToUserAsync(Models.Task task)
    {
        var availableUser = await FindAvailableUserAsync(task.Id);

        if (availableUser != null)
        {
            task.AssignedUserId = availableUser.Id;
            task.State = TaskState.InProgress;

            // Record assignment in history
            task.AssignmentHistory.Add(new TaskAssignmentHistory
            {
                UserId = availableUser.Id,
                AssignedAt = DateTime.UtcNow
            });

            logger.LogInformation($"Task '{task.Title}' assigned to user '{availableUser.Name}'");
        }
        else
        {
            task.State = TaskState.Waiting;
            logger.LogInformation($"Task '{task.Title}' remains in Waiting state - no available users");
        }
    }

    // Reassign all tasks to different users (called every 2 minutes)
    public async System.Threading.Tasks.Task ReassignAllTasksAsync(CancellationToken cancellationToken)
    {
        // Get all non-completed tasks
        var tasks = await context.Tasks
            .Include(t => t.AssignmentHistory)
            .Include(t => t.AssignedUser)
            .Where(t => t.State != TaskState.Completed)
            .ToListAsync();

        logger.LogInformation($"Starting task reassignment. Total tasks: {tasks.Count}");

        foreach (var task in tasks)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                logger.LogInformation("Cancellation requested");
                break;
            }

            await ReassignTaskAsync(task, cancellationToken);
        }

        logger.LogInformation("Task reassignment completed");
    }

    private async System.Threading.Tasks.Task ReassignTaskAsync(Models.Task task, CancellationToken cancellationToken)
    {
        var allUsers = context.Users.Include(u => u.Tasks);

        // Check if task has been assigned to all existing users
        var unassignedUsers = await allUsers
            .Where(u => !task.HasBeenAssignedToUser(u.Id))
            .ToListAsync();

        // If task has been assigned to all users, mark as completed
        if (unassignedUsers.Count == 0)
        {
            task.State = TaskState.Completed;
            task.AssignedUserId = null;
            logger.LogInformation($"Task '{task.Title}' completed - assigned to all users");
            await context.SaveChangesAsync(cancellationToken);
            return;
        }

        // Find eligible users for reassignment
        var currentUserId = task.AssignedUserId;
        var previousUserId = task.GetPreviousUserId();

        var eligibleUsers = unassignedUsers
            .Where(u => u.CanAcceptMoreTasks())
            .Where(u => u.Id != currentUserId) // Cannot be current user
            .Where(u => u.Id != previousUserId) // Cannot be previous user
            .ToList();

        if (eligibleUsers.Any())
        {
            // Pick a random eligible user
            var random = new Random();
            var selectedUser = eligibleUsers[random.Next(eligibleUsers.Count)];

            // Unassign from current user if exists
            if (task.AssignedUserId.HasValue)
            {
                var oldUser = await allUsers.FirstOrDefaultAsync(u => u.Id == task.AssignedUserId.Value);
                if (oldUser != null)
                {
                    oldUser.Tasks.Remove(task);
                }
            }

            // Assign to new user
            task.AssignedUserId = selectedUser.Id;
            task.State = TaskState.InProgress;
            selectedUser.Tasks.Add(task);

            // Record in history
            task.AssignmentHistory.Add(new TaskAssignmentHistory
            {
                UserId = selectedUser.Id,
                AssignedAt = DateTime.UtcNow
            });

            logger.LogInformation($"Task '{task.Title}' reassigned from user {currentUserId} to '{selectedUser.Name}'");
        }
        else
        {
            // No eligible users available, set to waiting
            task.State = TaskState.Waiting;
            task.AssignedUserId = null;
            logger.LogInformation($"Task '{task.Title}' set to Waiting - no eligible users");
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task<User?> FindAvailableUserAsync(int excludeTaskId)
    {
        // Find users who can accept more tasks
        var users = await context.Users
            .Include(u => u.Tasks)
            .ToListAsync();

        return users
            .Where(u => u.CanAcceptMoreTasks())
            .OrderBy(_ => Guid.NewGuid()) // Random selection
            .FirstOrDefault();
    }
}
