using LessonRescheduler.Domain;

namespace LessonRescheduler.Services;

public sealed class TransferService
{
    public TransferValidation Validate(ScheduleData data, TransferRequest req, DateTime now)
    {
        var v = new TransferValidation();
        var lesson = data.Lessons.FirstOrDefault(l => l.Id == req.LessonId);
        if (lesson == null)
        {
            v.Conflicts.Add(new Conflict(Severity.Hard, "NotScheduled", "Урок не найден"));
            v.Allowed = false;
            return v;
        }

        if (lesson.Status != LessonStatus.Scheduled)
            v.Conflicts.Add(new Conflict(Severity.Hard, "NotScheduled",
                $"Статус урока: {lesson.Status}, перенос невозможен"));

        if (lesson.Version != req.ExpectedVersion)
            v.Conflicts.Add(new Conflict(Severity.Hard, "StaleVersion",
                $"Версия урока изменилась: ожидалась {req.ExpectedVersion}, текущая {lesson.Version}"));

        var newStart = req.NewStart;
        var duration = lesson.End - lesson.Start;
        var newEnd = newStart + duration;

        if (newStart < now)
            v.Conflicts.Add(new Conflict(Severity.Hard, "InPast", "Новое время в прошлом"));

        // --- TeacherBusy ---
        var teacherBusy = data.Lessons.Any(l =>
            l.Id != lesson.Id &&
            l.TeacherId == lesson.TeacherId &&
            l.Status == LessonStatus.Scheduled &&
            l.Start < newEnd && newStart < l.End);
        if (teacherBusy)
            v.Conflicts.Add(new Conflict(Severity.Hard, "TeacherBusy",
                "У преподавателя уже есть урок в это время"));

        // --- GroupBusy ---
        var groupBusy = data.Lessons.Any(l =>
            l.Id != lesson.Id &&
            l.GroupId == lesson.GroupId &&
            l.Status == LessonStatus.Scheduled &&
            l.Start < newEnd && newStart < l.End);
        if (groupBusy)
            v.Conflicts.Add(new Conflict(Severity.Hard, "GroupBusy",
                "У группы уже есть урок в это время"));

        // --- OutsideWorkingHours ---
        var teacher = data.Teachers.FirstOrDefault(t => t.Id == lesson.TeacherId);
        var dow = ToOurWeekDay(newStart);
        var startTime = TimeOnly.FromDateTime(newStart);
        var endTime = TimeOnly.FromDateTime(newEnd);
        var inWindow = teacher != null && teacher.WorkingWindows.Any(w =>
            (int)w.Day == dow && w.Start <= startTime && w.End >= endTime);
        if (!inWindow)
            v.Conflicts.Add(new Conflict(Severity.Hard, "OutsideWorkingHours",
                "Новое время вне рабочих часов преподавателя"));

        // --- GroupBlackout ---
        var group = data.Groups.FirstOrDefault(g => g.Id == lesson.GroupId);
        var newDate = DateOnly.FromDateTime(newStart);
        if (group != null && group.BlackoutDates.Contains(newDate))
            v.Conflicts.Add(new Conflict(Severity.Hard, "GroupBlackout",
                $"У группы blackout-дата {newDate:yyyy-MM-dd}"));

        // --- мягкие ---

        if (newStart >= now && newStart - now < TimeSpan.FromHours(24))
            v.Conflicts.Add(new Conflict(Severity.Soft, "LessThan24h",
                "До нового времени меньше 24 часов"));

        if (newStart.DayOfWeek == DayOfWeek.Saturday || newStart.DayOfWeek == DayOfWeek.Sunday)
            v.Conflicts.Add(new Conflict(Severity.Soft, "Weekend",
                "Новое время попадает на выходной"));

        var sameDayTeacherLessons = data.Lessons
            .Where(l => l.Id != lesson.Id &&
                        l.TeacherId == lesson.TeacherId &&
                        l.Status == LessonStatus.Scheduled &&
                        l.Start.Date == newStart.Date)
            .ToList();

        var tightGap = sameDayTeacherLessons.Any(l =>
        {
            if (l.End <= newStart) return newStart - l.End < TimeSpan.FromMinutes(10);
            if (newEnd <= l.Start) return l.Start - newEnd < TimeSpan.FromMinutes(10);
            return false;
        });
        if (tightGap)
            v.Conflicts.Add(new Conflict(Severity.Soft, "TeacherTightGap",
                "Между уроками преподавателя меньше 10 минут"));

        if (sameDayTeacherLessons.Count >= 4)
            v.Conflicts.Add(new Conflict(Severity.Soft, "TeacherDailyOverload",
                "У преподавателя в этот день будет больше 4 уроков"));

        var groupSameDay = data.Lessons.Any(l =>
            l.Id != lesson.Id &&
            l.GroupId == lesson.GroupId &&
            l.Status == LessonStatus.Scheduled &&
            l.Start.Date == newStart.Date);
        if (groupSameDay)
            v.Conflicts.Add(new Conflict(Severity.Soft, "GroupHasLessonSameDay",
                "У группы уже есть урок в этот день"));

        v.Allowed = !v.HasHard;
        return v;
    }

    public TransferLogEntry Execute(ScheduleData data, TransferRequest req, DateTime now)
    {
        var lesson = data.Lessons.First(l => l.Id == req.LessonId);
        var duration = lesson.End - lesson.Start;
        var newStart = req.NewStart;
        var newEnd = newStart + duration;

        var entry = new TransferLogEntry
        {
            LogId = NextLogId(data),
            LessonId = lesson.Id,
            OldStart = lesson.Start,
            OldEnd = lesson.End,
            NewStart = newStart,
            NewEnd = newEnd,
            Reason = req.Reason,
            Actor = "manager",
            CreatedAt = now
        };

        lesson.Start = newStart;
        lesson.End = newEnd;
        lesson.Version++;
        lesson.UpdatedAt = now;
        data.Log.Add(entry);

        return entry;
    }

    private static int ToOurWeekDay(DateTime dt)
    {
        var d = (int)dt.DayOfWeek;
        return d == 0 ? 7 : d; // воскресенье в DayOfWeek = 0, у нас = 7
    }

    private static string NextLogId(ScheduleData data)
    {
        var max = 0;
        foreach (var e in data.Log)
        {
            if (e.LogId.StartsWith("TL", StringComparison.Ordinal) &&
                int.TryParse(e.LogId.AsSpan(2), out var n) && n > max)
                max = n;
        }
        return "TL" + (max + 1);
    }
}