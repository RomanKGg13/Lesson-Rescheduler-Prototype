using LessonRescheduler.Forms;
using LessonRescheduler.Services;

namespace LessonRescheduler;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        var dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
        var store = new ScheduleStore(dataDir);

        Application.Run(new MainForm(store));
    }
}