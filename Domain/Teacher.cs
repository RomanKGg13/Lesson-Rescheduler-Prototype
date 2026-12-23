namespace LessonRescheduler.Domain;

public enum WeekDay
{
    Monday = 1,
    Tuesday = 2,
    Wednesday = 3,
    Thursday = 4,
    Friday = 5,
    Saturday = 6,
    Sunday = 7
}

public sealed class WorkingWindow
{
    public WeekDay Day { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }
}

public sealed class Teacher
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public List<WorkingWindow> WorkingWindows { get; } = new();
}