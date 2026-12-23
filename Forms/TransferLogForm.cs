using System.Drawing;
using System.Windows.Forms;
using LessonRescheduler.Domain;
using LessonRescheduler.Services;

namespace LessonRescheduler.Forms;

public sealed class TransferLogForm : Form
{
    private readonly ScheduleStore _store;

    public DataGridView DgvLog { get; } = new();
    public Button BtnRefresh { get; } = new();
    public Button BtnCopy { get; } = new();
    public Button BtnClose { get; } = new();
    public Label LblCount { get; } = new();

    public TransferLogForm(ScheduleStore store)
    {
        _store = store;

        Text = "Журнал переносов";
        Width = 1280;
        Height = 720;
        MinimumSize = new Size(1280, 720);
        StartPosition = FormStartPosition.CenterParent;

        BuildUi();
        Load += (_, _) => Reload();
    }

    private void BuildUi()
    {
        var topPanel = new Panel { Dock = DockStyle.Top, Height = 60 };

        LblCount.Left = 15; LblCount.Top = 18;
        LblCount.AutoSize = true;
        LblCount.Text = "Записей: 0";

        BtnCopy.Text = "Копировать";
        BtnCopy.Left = 900; BtnCopy.Top = 12;
        BtnCopy.Width = 120; BtnCopy.Height = 32;

        BtnRefresh.Text = "Обновить";
        BtnRefresh.Left = 1030; BtnRefresh.Top = 12;
        BtnRefresh.Width = 110; BtnRefresh.Height = 32;

        BtnClose.Text = "Закрыть";
        BtnClose.Left = 1150; BtnClose.Top = 12;
        BtnClose.Width = 110; BtnClose.Height = 32;

        topPanel.Controls.AddRange(new Control[] { LblCount, BtnCopy, BtnRefresh, BtnClose });

        DgvLog.Dock = DockStyle.Fill;
        DgvLog.ReadOnly = true;
        DgvLog.AllowUserToAddRows = false;
        DgvLog.AllowUserToDeleteRows = false;
        DgvLog.RowHeadersVisible = false;
        DgvLog.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        DgvLog.MultiSelect = false;
        DgvLog.AutoGenerateColumns = false;
        DgvLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "LogId", HeaderText = "Лог", Width = 80 });
        DgvLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "LessonId", HeaderText = "Урок", Width = 80 });
        DgvLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "OldStart", HeaderText = "Было (начало)", Width = 150 });
        DgvLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "OldEnd", HeaderText = "Было (конец)", Width = 150 });
        DgvLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "NewStart", HeaderText = "Стало (начало)", Width = 150 });
        DgvLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "NewEnd", HeaderText = "Стало (конец)", Width = 150 });
        DgvLog.Columns.Add(new DataGridViewTextBoxColumn
        { Name = "Reason", HeaderText = "Причина", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        DgvLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "Actor", HeaderText = "Кто", Width = 90 });
        DgvLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "CreatedAt", HeaderText = "Когда", Width = 150 });

        Controls.Add(DgvLog);
        Controls.Add(topPanel);

        BtnRefresh.Click += (_, _) => Reload();
        BtnCopy.Click += OnCopyClick;
        BtnClose.Click += (_, _) => Close();
    }

    public void Reload()
    {
        DgvLog.Rows.Clear();

        var entries = _store.Data?.Log ?? new List<TransferLogEntry>();
        foreach (var e in entries.OrderByDescending(x => x.CreatedAt))
        {
            DgvLog.Rows.Add(
                e.LogId,
                e.LessonId,
                e.OldStart.ToString("yyyy-MM-dd HH:mm"),
                e.OldEnd.ToString("HH:mm"),
                e.NewStart.ToString("yyyy-MM-dd HH:mm"),
                e.NewEnd.ToString("HH:mm"),
                e.Reason,
                e.Actor,
                e.CreatedAt.ToString("yyyy-MM-dd HH:mm"));
        }

        LblCount.Text = "Записей: " + entries.Count;
    }

    private void OnCopyClick(object? sender, EventArgs e)
    {
        if (DgvLog.SelectedRows.Count == 0)
        {
            MessageBox.Show("Выберите строку журнала.", "Журнал",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var cells = DgvLog.SelectedRows[0].Cells;
        var line = string.Join("\t",
            cells.Cast<DataGridViewCell>().Select(c => c.Value?.ToString() ?? ""));

        try
        {
            Clipboard.SetText(line);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось скопировать:\n" + ex.Message, "Журнал",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}