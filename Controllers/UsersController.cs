using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Talmatic.TaskManagement.Data;
using Talmatic.TaskManagement.Models;
using Talmatic.TaskManagement.Models.Enums;

namespace Talmatic.TaskManagement.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<UsersController> _logger;

        public UsersController(AppDbContext context, ILogger<UsersController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/users
        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetUsers()
        {
            var users = await _context.Users
                .Include(u => u.Tasks)
                .Select(u => new
                {
                    u.Id,
                    u.Name,
                    TaskCount = u.Tasks.Count(t => t.State != TaskState.Completed),
                    Tasks = u.Tasks.Select(t => new { t.Id, t.Title, t.State })
                })
                .ToListAsync();

            return Ok(users);
        }

        // GET: api/users/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<object>> GetUser(int id)
        {
            var user = await _context.Users
                .Include(u => u.Tasks)
                .Where(u => u.Id == id)
                .Select(u => new
                {
                    u.Id,
                    u.Name,
                    Tasks = u.Tasks.Select(t => new { t.Id, t.Title, t.State })
                })
                .FirstOrDefaultAsync();

            if (user == null)
                return NotFound($"User with ID {id} not found");

            return Ok(user);
        }

        // POST: api/users
        [HttpPost]
        public async Task<ActionResult<User>> CreateUser([FromBody] CreateUserRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                return BadRequest("User name is required");

            // Check if user with same name already exists
            if (await _context.Users.AnyAsync(u => u.Name == request.Name))
                return Conflict($"User with name '{request.Name}' already exists");

            var user = new User { Name = request.Name };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"User '{user.Name}' created with ID {user.Id}");

            return CreatedAtAction(nameof(GetUser), new { id = user.Id }, new { user.Id, user.Name });
        }

        // DELETE: api/users/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users
                .Include(u => u.Tasks)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
                return NotFound($"User with ID {id} not found");

            // When user is deleted, their tasks become unassigned and set to Waiting
            // The tasks will be reassigned in the next cycle
            var assignedTasks = user.Tasks.ToList();
            foreach (var task in assignedTasks)
            {
                task.AssignedUserId = null;
                task.State = TaskState.Waiting;
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"User '{user.Name}' deleted. {assignedTasks.Count} tasks set to Waiting state");

            return Ok(new { message = $"User '{user.Name}' deleted successfully", unassignedTasks = assignedTasks.Count });
        }
    }
    public class CreateUserRequest
    {
        public string Name { get; set; } = string.Empty;
    }
}
