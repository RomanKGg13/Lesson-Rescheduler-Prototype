using System.IO;
using LessonRescheduler.Domain;

namespace LessonRescheduler.Services;

public sealed class ScheduleStore
{
    public string DataDir { get; }
    public ScheduleData? Data { get; private set; }
    public List<string> ImportErrors { get; private set; } = new();

    private readonly CsvImporter _importer = new();
    private readonly CsvExporter _exporter = new();
    private readonly LessonGenerator _generator = new();
    private readonly TransferService _transfer = new();

    public ScheduleStore(string dataDir)
    {
        DataDir = dataDir;
    }

    public bool Load()
    {
        var result = _importer.Import(DataDir);
        ImportErrors = result.Errors;
        if (!result.Success)
        {
            Data = null;
            return false;
        }
        Data = result.Data;
        NormalizePastLessons(Data);
        return true;
    }

    public void Save()
    {
        if (Data == null)
            throw new InvalidOperationException("Модель не загружена");
        _exporter.Export(Data, DataDir);
    }

    public int Generate()
    {
        if (Data == null)
            throw new InvalidOperationException("Модель не загружена");
        return _generator.Generate(Data, DateOnly.FromDateTime(DateTime.Today));
    }

    public TransferValidation ValidateTransfer(TransferRequest request, DateTime now)
    {
        if (Data == null)
            throw new InvalidOperationException("Модель не загружена");
        return _transfer.Validate(Data, request, now);
    }

    public TransferLogEntry ExecuteTransfer(TransferRequest request, DateTime now)
    {
        if (Data == null)
            throw new InvalidOperationException("Модель не загружена");
        var entry = _transfer.Execute(Data, request, now);
        Save();
        return entry;
    }

    // ---- помощники для форм ----

    public IEnumerable<string> GetDisciplines()
    {
        if (Data == null) return Enumerable.Empty<string>();
        return Data.Groups.Select(g => g.Discipline).Distinct().OrderBy(d => d);
    }

    public IEnumerable<Teacher> GetTeachers(string discipline)
    {
        if (Data == null) return Enumerable.Empty<Teacher>();
        var ids = Data.Groups
            .Where(g => g.Discipline == discipline)
            .Select(g => g.TeacherId)
            .Distinct()
            .ToHashSet();
        return Data.Teachers.Where(t => ids.Contains(t.Id)).OrderBy(t => t.Id);
    }

    public IEnumerable<Lesson> GetLessons(string discipline, string teacherId)
    {
        if (Data == null) return Enumerable.Empty<Lesson>();
        return Data.Lessons
            .Where(l => l.Discipline == discipline && l.TeacherId == teacherId)
            .OrderBy(l => l.Start);
    }

    public IEnumerable<Lesson> FindLessonsByStudent(string query)
    {
        if (Data == null || string.IsNullOrWhiteSpace(query))
            return Enumerable.Empty<Lesson>();

        var q = query.Trim();
        var studentIds = Data.Students
            .Where(s => s.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                     || s.Id.Contains(q, StringComparison.OrdinalIgnoreCase))
            .Select(s => s.Id)
            .ToHashSet();

        if (studentIds.Count == 0)
            return Enumerable.Empty<Lesson>();

        var groupIds = Data.Enrollments
            .Where(e => studentIds.Contains(e.StudentId))
            .Select(e => e.GroupId)
            .ToHashSet();

        return Data.Lessons
            .Where(l => groupIds.Contains(l.GroupId))
            .OrderBy(l => l.Start);
    }

    // ---- нормализация прошедших уроков ----

    private static void NormalizePastLessons(ScheduleData data)
    {
        var now = DateTime.Now;
        foreach (var l in data.Lessons)
        {
            if (l.Status == LessonStatus.Scheduled && l.End < now)
                l.Status = LessonStatus.Completed;
        }
    }
}