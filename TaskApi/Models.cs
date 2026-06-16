using System.ComponentModel.DataAnnotations;

namespace TaskApi;

public enum Priority { Low, Medium, High }

public class TaskItem
{
    public Guid Id { get; set; }
    
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;
    
    public bool IsCompleted { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public Priority Priority { get; set; }
    public uint Version { get; set; }
}

public record CreateTaskRequest(string Title, Priority Priority = Priority.Medium);