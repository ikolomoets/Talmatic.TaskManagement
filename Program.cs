using Microsoft.EntityFrameworkCore;
using Talmatic.TaskManagement.Data;
using Talmatic.TaskManagement.Services;
using Talmatic.TaskManagement.Services.Interfaces;

namespace Talmatic.TaskManagement
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            builder.Services.AddControllers();
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            // Database - Using InMemory
            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase("TaskManagementDb"));

            // Register services
            builder.Services.AddScoped<ITaskAssignmentService, TaskAssignmentService>();
            builder.Services.AddHostedService<TaskReassignmentBackgroundService>();

            // Logging
            builder.Services.AddLogging(config =>
            {
                config.AddConsole();
                config.AddDebug();
            });

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();

            // Initialize database
            using (var scope = app.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                context.Database.EnsureCreated();
            }

            app.MapControllers();

            app.Run();
        }
    }
}
