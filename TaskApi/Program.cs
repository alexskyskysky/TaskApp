using Microsoft.EntityFrameworkCore;
using TaskApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<TaskDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSingleton<IMessagePublisher, RabbitMqPublisher>();

var app = builder.Build();

app.MapPost("/tasks", async (CreateTaskRequest req, TaskDbContext db) => 
{
    if (string.IsNullOrWhiteSpace(req.Title) || req.Title.Length > 200)
        return Results.BadRequest();

    var task = new TaskItem
    {
        Id = Guid.NewGuid(),
        Title = req.Title,
        IsCompleted = false,
        CreatedAt = DateTimeOffset.UtcNow,
        Priority = req.Priority
    };

    db.Tasks.Add(task);
    await db.SaveChangesAsync();
    
    return Results.Created($"/tasks/{task.Id}", task);
});

app.MapGet("/tasks", async (TaskDbContext db) => 
    await db.Tasks.ToListAsync());

app.MapPut("/tasks/{id}/complete", async (Guid id, TaskDbContext db, IMessagePublisher publisher) => 
{
    var task = await db.Tasks.FindAsync(id);
    if (task is null) return Results.NotFound();
    if (task.IsCompleted) return Results.Ok(task);

    task.IsCompleted = true;
    task.CompletedAt = DateTimeOffset.UtcNow;

    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateConcurrencyException)
    {
        return Results.Conflict();
    }

    publisher.PublishTaskCompleted(task.Id, task.Title, task.CompletedAt.Value, task.Priority);

    return Results.Ok(task);
});

app.MapDelete("/tasks/{id}", async (Guid id, TaskDbContext db) => 
{
    var task = await db.Tasks.FindAsync(id);
    if (task is null) return Results.NotFound();
    
    db.Tasks.Remove(task);
    await db.SaveChangesAsync();
    
    return Results.NoContent();
});

app.Run();

public partial class Program { }