using System.Globalization;
using System.IO;
using LessonRescheduler.Domain;

namespace LessonRescheduler.Services;

public sealed class ScheduleData
{
    public List<Teacher> Teachers { get; } = new();
    public List<Group> Groups { get; } = new();
    public List<Student> Students { get; } = new();
    public List<Enrollment> Enrollments { get; } = new();
    public List<Slot> Slots { get; } = new();
    public List<Lesson> Lessons { get; } = new();
    public List<TransferLogEntry> Log { get; } = new();
}

public sealed class ImportResult
{
    public bool Success { get; set; }
    public List<string> Errors { get; } = new();
    public ScheduleData? Data { get; set; }
}

public sealed class CsvImporter
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public ImportResult Import(string dataDir)
    {
        var result = new ImportResult();
        var data = new ScheduleData();
        var errors = result.Errors;

        ImportWorkingWindows(Path.Combine(dataDir, "WorkingWindows.csv"), data, errors);
        ImportGroups(Path.Combine(dataDir, "Groups.csv"), data, errors);
        ImportBlackouts(Path.Combine(dataDir, "GroupBlackoutDates.csv"), data, errors);

        if (Directory.Exists(dataDir))
        {
            foreach (var file in Directory.GetFiles(dataDir, "Teacher_*_*.csv"))
                ImportTeacherFile(file, data, errors);
            foreach (var file in Directory.GetFiles(dataDir, "Students_*.csv"))
                ImportStudentsFile(file, data, errors);
        }

        ImportLessons(Path.Combine(dataDir, "Lessons.csv"), data, errors);
        ImportTransferLog(Path.Combine(dataDir, "TransferLog.csv"), data, errors);

        if (errors.Count == 0)
        {
            result.Success = true;
            result.Data = data;
        }
        return result;
    }

    // ---------- рабочие окна ----------

    private void ImportWorkingWindows(string path, ScheduleData data, List<string> errors)
    {
        if (!File.Exists(path)) { errors.Add($"Файл не найден: {path}"); return; }
        var lines = File.ReadAllLines(path);
        for (int i = 1; i < lines.Length; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line)) continue;
            var p = line.Split(';');
            if (p.Length < 4) { errors.Add($"WorkingWindows.csv:{i + 1}: мало колонок"); continue; }
            var teacherId = p[0].Trim();
            if (teacherId.Length == 0) { errors.Add($"WorkingWindows.csv:{i + 1}: пустой teacher_id"); continue; }
            if (!int.TryParse(p[1].Trim(), out int dayNum) || dayNum < 1 || dayNum > 7)
            { errors.Add($"WorkingWindows.csv:{i + 1}: неверный day_of_week '{p[1]}'"); continue; }
            if (!TryParseTime(p[2], out var start) || !TryParseTime(p[3], out var end))
            { errors.Add($"WorkingWindows.csv:{i + 1}: неверное время"); continue; }
            if (start >= end)
            { errors.Add($"WorkingWindows.csv:{i + 1}: start >= end"); continue; }

            var teacher = data.Teachers.FirstOrDefault(t => t.Id == teacherId);
            if (teacher == null)
            {
                teacher = new Teacher { Id = teacherId, Name = teacherId };
                data.Teachers.Add(teacher);
            }
            teacher.WorkingWindows.Add(new WorkingWindow { Day = (WeekDay)dayNum, Start = start, End = end });
        }
    }

    // ---------- группы + blackout ----------

    private void ImportGroups(string path, ScheduleData data, List<string> errors)
    {
        if (!File.Exists(path)) { errors.Add($"Файл не найден: {path}"); return; }
        var lines = File.ReadAllLines(path);
        for (int i = 1; i < lines.Length; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line)) continue;
            var p = line.Split(';');
            if (p.Length < 5) { errors.Add($"Groups.csv:{i + 1}: мало колонок"); continue; }
            var id = p[0].Trim();
            if (id.Length == 0) { errors.Add($"Groups.csv:{i + 1}: пустой group_id"); continue; }
            if (data.Groups.Any(g => g.Id == id))
            { errors.Add($"Groups.csv:{i + 1}: дубликат group_id '{id}'"); continue; }
            var teacherId = p[4].Trim();
            if (data.Teachers.All(t => t.Id != teacherId))
            { errors.Add($"Groups.csv:{i + 1}: teacher_id '{teacherId}' не найден в WorkingWindows.csv"); continue; }
            data.Groups.Add(new Group
            {
                Id = id,
                Name = p[1].Trim(),
                Discipline = p[2].Trim(),
                Class = p[3].Trim(),
                TeacherId = teacherId
            });
        }
    }

    private void ImportBlackouts(string path, ScheduleData data, List<string> errors)
    {
        if (!File.Exists(path)) { errors.Add($"Файл не найден: {path}"); return; }
        var lines = File.ReadAllLines(path);
        for (int i = 1; i < lines.Length; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line)) continue;
            var p = line.Split(';');
            if (p.Length < 2) { errors.Add($"GroupBlackoutDates.csv:{i + 1}: мало колонок"); continue; }
            var gid = p[0].Trim();
            var group = data.Groups.FirstOrDefault(g => g.Id == gid);
            if (group == null) { errors.Add($"GroupBlackoutDates.csv:{i + 1}: группа '{gid}' не найдена"); continue; }
            if (!TryParseDate(p[1], out var date))
            { errors.Add($"GroupBlackoutDates.csv:{i + 1}: неверная дата '{p[1]}'"); continue; }
            group.BlackoutDates.Add(date);
        }
    }

    // ---------- Teacher_<T>_<D>.csv ----------

    private void ImportTeacherFile(string filePath, ScheduleData data, List<string> errors)
    {
        var fileName = Path.GetFileName(filePath);
        var nameNoExt = Path.GetFileNameWithoutExtension(filePath);
        var parts = nameNoExt.Split('_');
        if (parts.Length < 3)
        { errors.Add($"{fileName}: имя файла должно быть Teacher_<T>_<D>.csv"); return; }
        var teacherId = parts[1];
        var discipline = string.Join("_", parts.Skip(2));

        if (data.Teachers.All(t => t.Id != teacherId))
        { errors.Add($"{fileName}: teacher_id '{teacherId}' не найден в WorkingWindows.csv"); return; }

        var lines = File.ReadAllLines(filePath);
        for (int i = 1; i < lines.Length; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line)) continue;
            var p = line.Split(';');
            if (p.Length < 5) { errors.Add($"{fileName}:{i + 1}: мало колонок"); continue; }

            var slotId = p[0].Trim();
            if (slotId.Length == 0) { errors.Add($"{fileName}:{i + 1}: пустой slot_id"); continue; }
            if (data.Slots.Any(s => s.Id == slotId))
            { errors.Add($"{fileName}:{i + 1}: дубликат slot_id '{slotId}'"); continue; }
            if (!int.TryParse(p[1].Trim(), out int dayNum) || dayNum < 1 || dayNum > 7)
            { errors.Add($"{fileName}:{i + 1}: неверный day_of_week"); continue; }
            if (!TryParseTime(p[2], out var start))
            { errors.Add($"{fileName}:{i + 1}: неверное время"); continue; }
            if (!int.TryParse(p[3].Trim(), out int dur) || dur <= 0)
            { errors.Add($"{fileName}:{i + 1}: неверная duration"); continue; }

            var groupId = p[4].Trim();
            var group = data.Groups.FirstOrDefault(g => g.Id == groupId);
            if (group == null) { errors.Add($"{fileName}:{i + 1}: группа '{groupId}' не найдена"); continue; }
            if (group.Discipline != discipline)
            { errors.Add($"{fileName}:{i + 1}: дисциплина группы '{group.Discipline}' != '{discipline}'"); continue; }
            if (group.TeacherId != teacherId)
            { errors.Add($"{fileName}:{i + 1}: teacher_id группы '{group.TeacherId}' != '{teacherId}'"); continue; }

            var slot = new Slot
            {
                Id = slotId,
                TeacherId = teacherId,
                Discipline = discipline,
                GroupId = groupId,
                Day = (WeekDay)dayNum,
                Start = start,
                DurationMinutes = dur
            };

            if (!IsWithinWorkingHours(data, slot))
            { errors.Add($"{fileName}:{i + 1}: слот '{slotId}' вне рабочих часов преподавателя '{teacherId}'"); continue; }
            if (OverlapsExistingSlot(data, slot))
            { errors.Add($"{fileName}:{i + 1}: слот '{slotId}' пересекается с другим слотом преподавателя '{teacherId}'"); continue; }

            data.Slots.Add(slot);
        }
    }

    private static bool IsWithinWorkingHours(ScheduleData data, Slot slot)
    {
        var end = slot.Start.AddMinutes(slot.DurationMinutes);
        var teacher = data.Teachers.First(t => t.Id == slot.TeacherId);
        return teacher.WorkingWindows.Any(w =>
            w.Day == slot.Day && w.Start <= slot.Start && w.End >= end);
    }

    private static bool OverlapsExistingSlot(ScheduleData data, Slot slot)
    {
        var start = slot.Start;
        var end = slot.Start.AddMinutes(slot.DurationMinutes);
        return data.Slots.Any(s =>
            s.TeacherId == slot.TeacherId &&
            s.Day == slot.Day &&
            s.Start < end && start < s.Start.AddMinutes(s.DurationMinutes));
    }

    // ---------- Students_<D>.csv ----------

    private void ImportStudentsFile(string filePath, ScheduleData data, List<string> errors)
    {
        var fileName = Path.GetFileName(filePath);
        var nameNoExt = Path.GetFileNameWithoutExtension(filePath);
        var parts = nameNoExt.Split('_');
        if (parts.Length < 2)
        { errors.Add($"{fileName}: имя файла должно быть Students_<D>.csv"); return; }
        var discipline = string.Join("_", parts.Skip(1));

        var lines = File.ReadAllLines(filePath);
        for (int i = 1; i < lines.Length; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line)) continue;
            var p = line.Split(';');
            if (p.Length < 5) { errors.Add($"{fileName}:{i + 1}: мало колонок"); continue; }

            var studentId = p[0].Trim();
            var name = p[1].Trim();
            var groupId = p[2].Trim();
            var levelStr = p[3].Trim();
            var contacts = p[4].Trim();

            if (studentId.Length == 0) { errors.Add($"{fileName}:{i + 1}: пустой student_id"); continue; }
            if (!int.TryParse(levelStr, out int level) || level < 1 || level > 3)
            { errors.Add($"{fileName}:{i + 1}: level должен быть 1..3, получено '{levelStr}'"); continue; }

            var group = data.Groups.FirstOrDefault(g => g.Id == groupId);
            if (group == null) { errors.Add($"{fileName}:{i + 1}: группа '{groupId}' не найдена"); continue; }
            if (group.Discipline != discipline)
            { errors.Add($"{fileName}:{i + 1}: дисциплина группы '{group.Discipline}' != '{discipline}'"); continue; }

            if (data.Students.All(s => s.Id != studentId))
                data.Students.Add(new Student { Id = studentId, Name = name, Contacts = contacts });

            data.Enrollments.Add(new Enrollment
            {
                StudentId = studentId,
                GroupId = groupId,
                Discipline = discipline,
                Level = level
            });
        }
    }

    // ---------- Lessons.csv ----------

    private void ImportLessons(string path, ScheduleData data, List<string> errors)
    {
        if (!File.Exists(path)) { errors.Add($"Файл не найден: {path}"); return; }
        var lines = File.ReadAllLines(path);
        for (int i = 1; i < lines.Length; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line)) continue;
            var p = line.Split(';');
            if (p.Length < 11) { errors.Add($"Lessons.csv:{i + 1}: мало колонок ({p.Length}, нужно 11)"); continue; }
            try
            {
                data.Lessons.Add(new Lesson
                {
                    Id = p[0].Trim(),
                    GroupId = p[1].Trim(),
                    TeacherId = p[2].Trim(),
                    Discipline = p[3].Trim(),
                    Start = DateTime.ParseExact(p[4].Trim(), "yyyy-MM-dd HH:mm", Inv),
                    End = DateTime.ParseExact(p[5].Trim(), "yyyy-MM-dd HH:mm", Inv),
                    Status = Enum.Parse<LessonStatus>(p[6].Trim()),
                    Version = int.Parse(p[7].Trim(), Inv),
                    OriginalSlotId = p[8].Trim(),
                    OriginalDate = DateOnly.ParseExact(p[9].Trim(), "yyyy-MM-dd", Inv),
                    UpdatedAt = DateTime.ParseExact(p[10].Trim(), "yyyy-MM-dd HH:mm", Inv)
                });
            }
            catch (Exception ex)
            {
                errors.Add($"Lessons.csv:{i + 1}: не удалось разобрать строку ({ex.Message})");
            }
        }
    }

    // ---------- TransferLog.csv ----------

    private void ImportTransferLog(string path, ScheduleData data, List<string> errors)
    {
        if (!File.Exists(path)) { errors.Add($"Файл не найден: {path}"); return; }
        var lines = File.ReadAllLines(path);
        for (int i = 1; i < lines.Length; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line)) continue;
            var p = line.Split(';');
            if (p.Length < 9) { errors.Add($"TransferLog.csv:{i + 1}: мало колонок ({p.Length}, нужно 9)"); continue; }
            try
            {
                data.Log.Add(new TransferLogEntry
                {
                    LogId = p[0].Trim(),
                    LessonId = p[1].Trim(),
                    OldStart = DateTime.ParseExact(p[2].Trim(), "yyyy-MM-dd HH:mm", Inv),
                    OldEnd = DateTime.ParseExact(p[3].Trim(), "yyyy-MM-dd HH:mm", Inv),
                    NewStart = DateTime.ParseExact(p[4].Trim(), "yyyy-MM-dd HH:mm", Inv),
                    NewEnd = DateTime.ParseExact(p[5].Trim(), "yyyy-MM-dd HH:mm", Inv),
                    Reason = p[6].Trim(),
                    Actor = p[7].Trim(),
                    CreatedAt = DateTime.ParseExact(p[8].Trim(), "yyyy-MM-dd HH:mm", Inv)
                });
            }
            catch (Exception ex)
            {
                errors.Add($"TransferLog.csv:{i + 1}: не удалось разобрать строку ({ex.Message})");
            }
        }
    }

    // ---------- вспомогательные ----------

    private static bool TryParseTime(string s, out TimeOnly t)
        => TimeOnly.TryParseExact(s.Trim(), "HH:mm", Inv, DateTimeStyles.None, out t);

    private static bool TryParseDate(string s, out DateOnly d)
        => DateOnly.TryParseExact(s.Trim(), "yyyy-MM-dd", Inv, DateTimeStyles.None, out d);
}