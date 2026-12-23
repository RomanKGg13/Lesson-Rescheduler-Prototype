namespace LessonRescheduler.Domain;

public enum LessonStatus
{
    Scheduled,
    Completed,
    Canceled,
    Missed
}

public sealed class Lesson
{
    public string Id { get; set; } = "";
    public string GroupId { get; set; } = "";
    public string TeacherId { get; set; } = "";
    public string Discipline { get; set; } = "";
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public LessonStatus Status { get; set; } = LessonStatus.Scheduled;
    public int Version { get; set; } = 1;
    public string OriginalSlotId { get; set; } = "";
    public DateOnly OriginalDate { get; set; }
    public DateTime UpdatedAt { get; set; }
}