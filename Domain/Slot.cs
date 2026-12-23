namespace LessonRescheduler.Domain;

public sealed class Slot
{
    public string Id { get; set; } = "";
    public string TeacherId { get; set; } = "";
    public string Discipline { get; set; } = "";
    public string GroupId { get; set; } = "";
    public WeekDay Day { get; set; }
    public TimeOnly Start { get; set; }
    public int DurationMinutes { get; set; }
}