namespace LessonRescheduler.Domain;

public sealed class TransferLogEntry
{
    public string LogId { get; set; } = "";
    public string LessonId { get; set; } = "";
    public DateTime OldStart { get; set; }
    public DateTime OldEnd { get; set; }
    public DateTime NewStart { get; set; }
    public DateTime NewEnd { get; set; }
    public string Reason { get; set; } = "";
    public string Actor { get; set; } = "manager";
    public DateTime CreatedAt { get; set; }
}