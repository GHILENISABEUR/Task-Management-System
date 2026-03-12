using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Infrastructure.Persistence;
using TaskManager.Infrastructure.Services;

namespace TaskManager.API.Extensions;

/// <summary>
/// Database initializer for seeding initial data
/// </summary>
public static class DbInitializer
{
    /// <summary>
    /// Initializes the database with seed data
    /// </summary>
    public static void Initialize(TaskManagerDbContext context)
    {
        // Check if any users exist
        if (context.Users.Any())
        {
            return;
        }

        // Create authentication service for password hashing
        var authService = new AuthenticationService(
            "TaskManager-Super-Secret-Key-01234567890123",
            "TaskManager",
            "TaskManagerAPI",
            60
        );

        // Create admin user
        var adminUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Admin User",
            Email = "admin@taskmanager.com",
            PasswordHash = authService.HashPassword("Admin@12345"),
            Role = UserRole.Admin,
            CreatedAt = DateTime.UtcNow
        };

        // Create manager user
        var managerUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Manager User",
            Email = "manager@taskmanager.com",
            PasswordHash = authService.HashPassword("Manager@12345"),
            Role = UserRole.Manager,
            CreatedAt = DateTime.UtcNow
        };

        // Create regular user
        var regularUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "John Doe",
            Email = "user@taskmanager.com",
            PasswordHash = authService.HashPassword("User@12345"),
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow
        };

        context.Users.AddRange(adminUser, managerUser, regularUser);

        // Create sample tasks
        var task1 = new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Implement Authentication",
            Description = "Implement JWT-based authentication for the API",
            Status = TaskStatus.Completed,
            Priority = TaskPriority.High,
            DueDate = DateTime.UtcNow.AddDays(1),
            AssignedUserId = managerUser.Id,
            CreatedAt = DateTime.UtcNow
        };

        var task2 = new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Database Optimization",
            Description = "Optimize database queries and add appropriate indexes",
            Status = TaskStatus.InProgress,
            Priority = TaskPriority.High,
            DueDate = DateTime.UtcNow.AddDays(3),
            AssignedUserId = regularUser.Id,
            CreatedAt = DateTime.UtcNow
        };

        var task3 = new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "API Documentation",
            Description = "Complete API documentation with examples",
            Status = TaskStatus.Todo,
            Priority = TaskPriority.Medium,
            DueDate = DateTime.UtcNow.AddDays(7),
            AssignedUserId = null,
            CreatedAt = DateTime.UtcNow
        };

        context.Tasks.AddRange(task1, task2, task3);
        context.SaveChanges();
    }
}
