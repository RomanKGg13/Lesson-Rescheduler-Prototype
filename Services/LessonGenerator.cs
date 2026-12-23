using LessonRescheduler.Domain;

namespace LessonRescheduler.Services;

public sealed class LessonGenerator
{
    public int Generate(ScheduleData data, DateOnly today)
    {
        var rangeStart = today.AddDays(-14);
        var end = today.AddDays(13); // 28 дней: today-14 .. today+13
        var nextNum = NextLessonNumber(data);
        var created = 0;
        var now = DateTime.Now;

        foreach (var slot in data.Slots)
        {
            var group = data.Groups.FirstOrDefault(g => g.Id == slot.GroupId);
            if (group == null) continue;

            for (var date = rangeStart; date <= end; date = date.AddDays(1))
            {
                if (!DayMatches(date, slot.Day)) continue;
                if (group.BlackoutDates.Contains(date)) continue;
                if (ExistsWithSameKey(data, slot, date)) continue;

                var start = date.ToDateTime(slot.Start);
                var lessonEnd = start.AddMinutes(slot.DurationMinutes);
                var status = lessonEnd < now
                    ? LessonStatus.Completed
                    : LessonStatus.Scheduled;

                var lesson = new Lesson
                {
                    Id = "L" + nextNum++,
                    GroupId = slot.GroupId,
                    TeacherId = slot.TeacherId,
                    Discipline = slot.Discipline,
                    Start = start,
                    End = lessonEnd,
                    Status = status,
                    Version = 1,
                    OriginalSlotId = slot.Id,
                    OriginalDate = date,
                    UpdatedAt = now
                };
                data.Lessons.Add(lesson);
                created++;
            }
        }
        return created;
    }

    private static bool DayMatches(DateOnly date, WeekDay day)
    {
        var dotnet = ((int)date.DayOfWeek == 0) ? 7 : (int)date.DayOfWeek;
        return dotnet == (int)day;
    }

    private static bool ExistsWithSameKey(ScheduleData data, Slot slot, DateOnly date)
    {
        return data.Lessons.Any(l =>
            l.GroupId == slot.GroupId &&
            l.TeacherId == slot.TeacherId &&
            l.Discipline == slot.Discipline &&
            l.OriginalSlotId == slot.Id &&
            l.OriginalDate == date);
    }

    private static int NextLessonNumber(ScheduleData data)
    {
        var max = 0;
        foreach (var l in data.Lessons)
        {
            if (l.Id.StartsWith("L", StringComparison.Ordinal) &&
                int.TryParse(l.Id.AsSpan(1), out var n) && n > max)
                max = n;
        }
        return max + 1;
    }
}