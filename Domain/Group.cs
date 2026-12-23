namespace LessonRescheduler.Domain;

public sealed class Group
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Discipline { get; set; } = "";
    public string Class { get; set; } = "";
    public string TeacherId { get; set; } = "";
    public List<DateOnly> BlackoutDates { get; } = new();
}