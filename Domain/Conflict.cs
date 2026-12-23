namespace LessonRescheduler.Domain;

public enum Severity
{
    Hard,
    Soft
}

public sealed class Conflict
{
    public Severity Severity { get; set; }
    public string Code { get; set; } = "";
    public string Message { get; set; } = "";

    public Conflict() { }

    public Conflict(Severity severity, string code, string message)
    {
        Severity = severity;
        Code = code;
        Message = message;
    }
}