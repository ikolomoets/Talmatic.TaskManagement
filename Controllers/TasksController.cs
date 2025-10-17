using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Talmatic.TaskManagement.Data;
using Talmatic.TaskManagement.Models.Enums;
using Talmatic.TaskManagement.Services.Interfaces;

namespace Talmatic.TaskManagement.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TasksController(
        AppDbContext context,
        ITaskAssignmentService assignmentService,
        ILogger<TasksController> logger
        ) : ControllerBase
    {
        // GET: api/tasks
        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetTasks()
        {
            var tasks = await context.Tasks
                .Include(t => t.AssignedUser)
                .Include(t => t.AssignmentHistory)
                .Select(t => new
                {
                    t.Id,
                    t.Title,
                    t.State,
                    AssignedUser = t.AssignedUser != null ? t.AssignedUser.Name : null,
                    AssignedToCount = t.AssignmentHistory.Select(h => h.UserId).Distinct().Count()
                })
                .ToListAsync();

            return Ok(tasks);
        }

        // GET: api/tasks/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<object>> GetTask(int id)
        {
            var task = await context.Tasks
                .Include(t => t.AssignedUser)
                .Include(t => t.AssignmentHistory)
                .Where(t => t.Id == id)
                .Select(t => new
                {
                    t.Id,
                    t.Title,
                    t.State,
                    AssignedUser = t.AssignedUser != null ? new { t.AssignedUser.Id, t.AssignedUser.Name } : null,
                    AssignmentHistory = t.AssignmentHistory
                        .OrderByDescending(h => h.AssignedAt)
                        .Select(h => new { h.UserId, h.AssignedAt })
                })
                .FirstOrDefaultAsync();

            if (task == null)
                return NotFound($"Task with ID {id} not found");

            return Ok(task);
        }

        // POST: api/tasks
        [HttpPost]
        public async Task<ActionResult<Models.Task>> CreateTask([FromBody] CreateTaskRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Title))
                return BadRequest("Task title is required");

            // Check if task with same title already exists
            if (await context.Tasks.AnyAsync(t => t.Title == request.Title))
                return Conflict($"Task with title '{request.Title}' already exists");

            var task = new Models.Task { Title = request.Title };

            // Automatically assign to a user if available
            await assignmentService.AssignTaskToUserAsync(task);

            context.Tasks.Add(task);
            await context.SaveChangesAsync();

            logger.LogInformation($"Task '{task.Title}' created with ID {task.Id}, State: {task.State}");

            return CreatedAtAction(nameof(GetTask), new { id = task.Id },
                new { task.Id, task.Title, task.State, task.AssignedUserId });
        }

        // PUT: api/tasks/{id}/complete
        [HttpPut("{id}/complete")]
        public async Task<IActionResult> CompleteTask(int id)
        {
            var task = await context.Tasks.FindAsync(id);

            if (task == null)
                return NotFound($"Task with ID {id} not found");

            task.State = TaskState.Completed;
            task.AssignedUserId = null;
            await context.SaveChangesAsync();

            logger.LogInformation($"Task '{task.Title}' manually completed");

            return Ok(new { message = $"Task '{task.Title}' completed", task.Id, task.State });
        }
    }

    public class CreateTaskRequest
    {
        public string Title { get; set; } = string.Empty;
    }
}
