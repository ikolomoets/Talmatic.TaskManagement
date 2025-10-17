using Microsoft.EntityFrameworkCore;
using Talmatic.TaskManagement.Models;

namespace Talmatic.TaskManagement.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Models.Task> Tasks { get; set; }
    public DbSet<TaskAssignmentHistory> TaskAssignmentHistory { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // User entity
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Name)
            .IsUnique();

        // Task entity
        modelBuilder.Entity<Models.Task>()
            .HasIndex(t => t.Title)
            .IsUnique();

        modelBuilder.Entity<Models.Task>()
            .HasOne(t => t.AssignedUser)
            .WithMany(u => u.Tasks)
            .HasForeignKey(t => t.AssignedUserId)
            .OnDelete(DeleteBehavior.SetNull); // When user deleted, set task to null

        // TaskAssignmentHistory
        modelBuilder.Entity<TaskAssignmentHistory>()
            .HasOne<Models.Task>()
            .WithMany(t => t.AssignmentHistory)
            .HasForeignKey(h => h.TaskId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
