using Talmatic.TaskManagement.Models.Enums;

namespace Talmatic.TaskManagement.Models;

public class Task
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public TaskState State { get; set; } = TaskState.Waiting;
    public int? AssignedUserId { get; set; }
    public User? AssignedUser { get; set; }

    // Track which users have been assigned to this task
    public List<TaskAssignmentHistory> AssignmentHistory { get; set; } = new();

    // Helper to get the last assigned user (for reassignment logic)
    public int? GetPreviousUserId()
    {
        var lastTwo = AssignmentHistory
            .OrderByDescending(h => h.AssignedAt)
            .Take(2)
            .ToList();

        // Return the second-to-last user (if exists)
        return lastTwo.Count == 2 ? lastTwo[1].UserId : null;
    }

    public bool HasBeenAssignedToUser(int userId)
    {
        return AssignmentHistory.Any(h => h.UserId == userId);
    }
}
