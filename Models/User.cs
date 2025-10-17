using Talmatic.TaskManagement.Models.Enums;

namespace Talmatic.TaskManagement.Models;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<Task> Tasks { get; set; } = new();

    // Business rule: max 3 tasks per user
    public bool CanAcceptMoreTasks() => Tasks.Count(t => t.State != TaskState.Completed) < 3;
}
