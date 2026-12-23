using System.Globalization;
using System.IO;
using System.Text;
using LessonRescheduler.Domain;

namespace LessonRescheduler.Services;

public sealed class CsvExporter
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

    public void Export(ScheduleData data, string dataDir)
    {
        Directory.CreateDirectory(dataDir);

        WriteWorkingWindows(Path.Combine(dataDir, "WorkingWindows.csv"), data);
        WriteGroups(Path.Combine(dataDir, "Groups.csv"), data);
        WriteBlackouts(Path.Combine(dataDir, "GroupBlackoutDates.csv"), data);

        foreach (var grp in data.Slots.GroupBy(s => new { s.TeacherId, s.Discipline }))
        {
            var fileName = $"Teacher_{grp.Key.TeacherId}_{grp.Key.Discipline}.csv";
            WriteTeacherFile(Path.Combine(dataDir, fileName), grp);
        }

        foreach (var grp in data.Enrollments.GroupBy(e => e.Discipline))
        {
            var fileName = $"Students_{grp.Key}.csv";
            WriteStudentsFile(Path.Combine(dataDir, fileName), grp, data);
        }

        WriteLessons(Path.Combine(dataDir, "Lessons.csv"), data);
        WriteTransferLog(Path.Combine(dataDir, "TransferLog.csv"), data);
    }

    // ---------- файлы ----------

    private static void WriteWorkingWindows(string path, ScheduleData data)
    {
        var sb = new StringBuilder();
        sb.AppendLine("teacher_id;day_of_week;start;end");
        foreach (var t in data.Teachers)
            foreach (var w in t.WorkingWindows)
                sb.AppendLine(string.Join(';',
                    t.Id, ((int)w.Day).ToString(Inv),
                    w.Start.ToString("HH:mm", Inv),
                    w.End.ToString("HH:mm", Inv)));
        WriteWithBackup(path, sb.ToString());
    }

    private static void WriteGroups(string path, ScheduleData data)
    {
        var sb = new StringBuilder();
        sb.AppendLine("group_id;name;discipline;class;teacher_id");
        foreach (var g in data.Groups)
            sb.AppendLine(string.Join(';',
                g.Id, g.Name, g.Discipline, g.Class, g.TeacherId));
        WriteWithBackup(path, sb.ToString());
    }

    private static void WriteBlackouts(string path, ScheduleData data)
    {
        var sb = new StringBuilder();
        sb.AppendLine("group_id;date");
        foreach (var g in data.Groups)
            foreach (var d in g.BlackoutDates)
                sb.AppendLine(string.Join(';', g.Id, d.ToString("yyyy-MM-dd", Inv)));
        WriteWithBackup(path, sb.ToString());
    }

    private static void WriteTeacherFile(string path, IEnumerable<Slot> slots)
    {
        var sb = new StringBuilder();
        sb.AppendLine("slot_id;day_of_week;start;duration;group_id");
        foreach (var s in slots)
            sb.AppendLine(string.Join(';',
                s.Id,
                ((int)s.Day).ToString(Inv),
                s.Start.ToString("HH:mm", Inv),
                s.DurationMinutes.ToString(Inv),
                s.GroupId));
        WriteWithBackup(path, sb.ToString());
    }

    private static void WriteStudentsFile(string path, IEnumerable<Enrollment> enrollments, ScheduleData data)
    {
        var sb = new StringBuilder();
        sb.AppendLine("student_id;name;group_id;level;contacts");
        foreach (var e in enrollments)
        {
            var student = data.Students.FirstOrDefault(s => s.Id == e.StudentId);
            var name = student?.Name ?? "";
            var contacts = student?.Contacts ?? "";
            sb.AppendLine(string.Join(';',
                e.StudentId, name, e.GroupId,
                e.Level.ToString(Inv), contacts));
        }
        WriteWithBackup(path, sb.ToString());
    }

    private static void WriteLessons(string path, ScheduleData data)
    {
        var sb = new StringBuilder();
        sb.AppendLine("lesson_id;group_id;teacher_id;discipline;start;end;status;version;original_slot_id;original_date;updated_at");
        foreach (var l in data.Lessons)
            sb.AppendLine(string.Join(';',
                l.Id, l.GroupId, l.TeacherId, l.Discipline,
                l.Start.ToString("yyyy-MM-dd HH:mm", Inv),
                l.End.ToString("yyyy-MM-dd HH:mm", Inv),
                l.Status.ToString(),
                l.Version.ToString(Inv),
                l.OriginalSlotId,
                l.OriginalDate.ToString("yyyy-MM-dd", Inv),
                l.UpdatedAt.ToString("yyyy-MM-dd HH:mm", Inv)));
        WriteWithBackup(path, sb.ToString());
    }

    private static void WriteTransferLog(string path, ScheduleData data)
    {
        var sb = new StringBuilder();
        sb.AppendLine("log_id;lesson_id;old_start;old_end;new_start;new_end;reason;actor;created_at");
        foreach (var e in data.Log)
            sb.AppendLine(string.Join(';',
                e.LogId, e.LessonId,
                e.OldStart.ToString("yyyy-MM-dd HH:mm", Inv),
                e.OldEnd.ToString("yyyy-MM-dd HH:mm", Inv),
                e.NewStart.ToString("yyyy-MM-dd HH:mm", Inv),
                e.NewEnd.ToString("yyyy-MM-dd HH:mm", Inv),
                e.Reason, e.Actor,
                e.CreatedAt.ToString("yyyy-MM-dd HH:mm", Inv)));
        WriteWithBackup(path, sb.ToString());
    }

    // ---------- запись с .bak ----------

    private static void WriteWithBackup(string path, string content)
    {
        if (File.Exists(path))
            File.Copy(path, path + ".bak", overwrite: true);
        File.WriteAllText(path, content, Utf8NoBom);
    }
}