namespace LessonRescheduler.Domain;

public sealed class TransferRequest
{
    public string LessonId { get; set; } = "";
    public DateTime NewStart { get; set; }
    public string Reason { get; set; } = "";
    public int ExpectedVersion { get; set; }
}