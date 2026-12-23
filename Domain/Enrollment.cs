namespace LessonRescheduler.Domain;

public sealed class Enrollment
{
    public string StudentId { get; set; } = "";
    public string GroupId { get; set; } = "";
    public string Discipline { get; set; } = "";
    public int Level { get; set; }
}