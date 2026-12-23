namespace LessonRescheduler.Domain;

public sealed class TransferValidation
{
    public bool Allowed { get; set; }
    public List<Conflict> Conflicts { get; } = new();

    public bool HasHard => Conflicts.Any(c => c.Severity == Severity.Hard);
    public bool HasSoft => Conflicts.Any(c => c.Severity == Severity.Soft);
}