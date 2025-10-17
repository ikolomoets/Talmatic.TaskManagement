namespace Talmatic.TaskManagement.Models;

public class TaskAssignmentHistory
{
    public int Id { get; set; }
    public int TaskId { get; set; }
    public int UserId { get; set; }
    public DateTime AssignedAt { get; set; }
}
