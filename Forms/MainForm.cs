using System.Drawing;
using System.Windows.Forms;
using LessonRescheduler.Domain;
using LessonRescheduler.Services;

namespace LessonRescheduler.Forms;

public sealed class MainForm : Form
{
    private readonly ScheduleStore _store;
    private bool _suppress;
    private bool _searchMode;
    private string _lastQuery = "";

    public ComboBox CbDiscipline { get; } = new();
    public ComboBox CbTeacher { get; } = new();
    public DataGridView DgvSchedule { get; } = new();
    public TextBox TxtStudentSearch { get; } = new();
    public Button BtnSearch { get; } = new();
    public Button BtnGenerate { get; } = new();
    public Button BtnSave { get; } = new();
    public Button BtnLog { get; } = new();
    public Button BtnTransfer { get; } = new();
    public Label LblStatus { get; } = new();

    public MainForm(ScheduleStore store)
    {
        _store = store;

        Text = "LessonRescheduler — расписание";
        Width = 1320;
        Height = 820;
        MinimumSize = new Size(1320, 820);
        StartPosition = FormStartPosition.CenterScreen;

        BuildUi();
        Load += OnLoad;
    }

    private void BuildUi()
    {
        var topPanel = new Panel { Dock = DockStyle.Top, Height = 115 };

        var lblDiscipline = new Label { Text = "Дисциплина:", Left = 15, Top = 18, AutoSize = true };
        CbDiscipline.Left = 140; CbDiscipline.Top = 14; CbDiscipline.Width = 240;
        CbDiscipline.DropDownStyle = ComboBoxStyle.DropDownList;

        var lblTeacher = new Label { Text = "Преподаватель:", Left = 15, Top = 64, AutoSize = true };
        CbTeacher.Left = 140; CbTeacher.Top = 60; CbTeacher.Width = 240;
        CbTeacher.DropDownStyle = ComboBoxStyle.DropDownList;

        BtnGenerate.Text = "Сгенерировать";
        BtnGenerate.Left = 400; BtnGenerate.Top = 12; BtnGenerate.Width = 150; BtnGenerate.Height = 30;

        BtnSave.Text = "Сохранить";
        BtnSave.Left = 400; BtnSave.Top = 58; BtnSave.Width = 150; BtnSave.Height = 30;

        BtnLog.Text = "Журнал";
        BtnLog.Left = 560; BtnLog.Top = 12; BtnLog.Width = 150; BtnLog.Height = 30;

        BtnTransfer.Text = "Перенести";
        BtnTransfer.Left = 560; BtnTransfer.Top = 58; BtnTransfer.Width = 150; BtnTransfer.Height = 30;

        var lblStudent = new Label { Text = "Ученик:", Left = 730, Top = 18, AutoSize = true };
        TxtStudentSearch.Left = 810; TxtStudentSearch.Top = 14; TxtStudentSearch.Width = 210;

        BtnSearch.Text = "Найти";
        BtnSearch.Left = 1030; BtnSearch.Top = 12; BtnSearch.Width = 120; BtnSearch.Height = 30;

        LblStatus.Left = 730; LblStatus.Top = 64; LblStatus.Width = 500; LblStatus.Height = 26;
        LblStatus.AutoSize = false;
        LblStatus.Text = "Готово";
        LblStatus.TextAlign = ContentAlignment.MiddleLeft;
        LblStatus.BorderStyle = BorderStyle.FixedSingle;

        topPanel.Controls.AddRange(new Control[]
        {
            lblDiscipline, CbDiscipline,
            lblTeacher, CbTeacher,
            BtnGenerate, BtnSave, BtnLog, BtnTransfer,
            lblStudent, TxtStudentSearch, BtnSearch,
            LblStatus
        });

        DgvSchedule.Dock = DockStyle.Fill;
        DgvSchedule.ReadOnly = true;
        DgvSchedule.AllowUserToAddRows = false;
        DgvSchedule.AllowUserToDeleteRows = false;
        DgvSchedule.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        DgvSchedule.MultiSelect = false;
        DgvSchedule.AutoGenerateColumns = false;
        DgvSchedule.RowHeadersVisible = false;
        DgvSchedule.Columns.Add(new DataGridViewTextBoxColumn { Name = "Id", HeaderText = "Id", Width = 70 });
        DgvSchedule.Columns.Add(new DataGridViewTextBoxColumn { Name = "Start", HeaderText = "Начало", Width = 150 });
        DgvSchedule.Columns.Add(new DataGridViewTextBoxColumn { Name = "End", HeaderText = "Конец", Width = 150 });
        DgvSchedule.Columns.Add(new DataGridViewTextBoxColumn { Name = "GroupId", HeaderText = "Группа", Width = 90 });
        DgvSchedule.Columns.Add(new DataGridViewTextBoxColumn { Name = "Discipline", HeaderText = "Дисциплина", Width = 160 });
        DgvSchedule.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "Статус", Width = 110 });
        DgvSchedule.Columns.Add(new DataGridViewTextBoxColumn { Name = "Version", HeaderText = "Версия", Width = 90 });

        Controls.Add(DgvSchedule);
        Controls.Add(topPanel);

        CbDiscipline.SelectedIndexChanged += OnDisciplineChanged;
        CbTeacher.SelectedIndexChanged += OnTeacherChanged;
        BtnSearch.Click += OnSearchClick;
        BtnGenerate.Click += OnGenerateClick;
        BtnSave.Click += OnSaveClick;
        BtnLog.Click += OnLogClick;
        BtnTransfer.Click += OnTransferClick;
        DgvSchedule.CellDoubleClick += (s, e) =>
        {
            if (e.RowIndex >= 0) OnTransferClick(s, e);
        };
    }

    private void OnLoad(object? sender, EventArgs e)
    {
        if (!_store.Load())
        {
            using var f = new ImportErrorsForm(_store.ImportErrors);
            f.ShowDialog();
            Close();
            return;
        }

        var created = _store.Generate();
        FillDisciplines();
        RefreshGrid();

        LblStatus.Text = created > 0
            ? $"Сгенерировано {created} уроков (не сохранено)"
            : "Готово";
    }

    private void FillDisciplines()
    {
        _suppress = true;
        CbDiscipline.Items.Clear();
        foreach (var d in _store.GetDisciplines())
            CbDiscipline.Items.Add(d);
        if (CbDiscipline.Items.Count > 0)
            CbDiscipline.SelectedIndex = 0;
        _suppress = false;

        FillTeachers();
    }

    private void FillTeachers()
    {
        _suppress = true;
        CbTeacher.Items.Clear();
        var discipline = CbDiscipline.SelectedItem as string;
        if (!string.IsNullOrEmpty(discipline))
        {
            foreach (var t in _store.GetTeachers(discipline))
                CbTeacher.Items.Add(t.Id);
        }
        if (CbTeacher.Items.Count > 0)
            CbTeacher.SelectedIndex = 0;
        _suppress = false;
    }

    private void RefreshGrid()
    {
        var lessons = GetCurrentLessons();
        FillGrid(lessons);
        LblStatus.Text = $"Показано: {lessons.Count}";
    }

    private List<Lesson> GetCurrentLessons()
    {
        if (_searchMode)
            return _store.FindLessonsByStudent(_lastQuery).ToList();

        var discipline = CbDiscipline.SelectedItem as string;
        var teacherId = CbTeacher.SelectedItem as string;
        if (string.IsNullOrEmpty(discipline) || string.IsNullOrEmpty(teacherId))
            return new List<Lesson>();

        return _store.GetLessons(discipline, teacherId).ToList();
    }

    private void FillGrid(IEnumerable<Lesson> lessons)
    {
        DgvSchedule.Rows.Clear();
        foreach (var l in lessons)
        {
            DgvSchedule.Rows.Add(
                l.Id,
                l.Start.ToString("yyyy-MM-dd HH:mm"),
                l.End.ToString("yyyy-MM-dd HH:mm"),
                l.GroupId,
                l.Discipline,
                l.Status.ToString(),
                l.Version);
        }
    }

    private void OnDisciplineChanged(object? sender, EventArgs e)
    {
        if (_suppress) return;
        FillTeachers();
        _searchMode = false;
        RefreshGrid();
    }

    private void OnTeacherChanged(object? sender, EventArgs e)
    {
        if (_suppress) return;
        _searchMode = false;
        RefreshGrid();
    }

    private void OnSearchClick(object? sender, EventArgs e)
    {
        var q = TxtStudentSearch.Text.Trim();
        if (string.IsNullOrEmpty(q))
        {
            _searchMode = false;
            RefreshGrid();
            return;
        }

        _searchMode = true;
        _lastQuery = q;
        var lessons = _store.FindLessonsByStudent(q).ToList();
        FillGrid(lessons);
        LblStatus.Text = $"Найдено: {lessons.Count}";
    }

    private void OnGenerateClick(object? sender, EventArgs e)
    {
        var created = _store.Generate();
        RefreshGrid();
        LblStatus.Text = created > 0
            ? $"Сгенерировано {created} уроков (нажмите Сохранить)"
            : "Новых уроков нет";
    }

    private void OnSaveClick(object? sender, EventArgs e)
    {
        try
        {
            _store.Save();
            LblStatus.Text = "Сохранено";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось сохранить:\n" + ex.Message, "Сохранение",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OnLogClick(object? sender, EventArgs e)
    {
        using var f = new TransferLogForm(_store);
        f.ShowDialog(this);
    }

    private void OnTransferClick(object? sender, EventArgs e)
    {
        if (DgvSchedule.SelectedRows.Count == 0)
        {
            MessageBox.Show("Выберите урок в таблице.", "Перенос",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var id = DgvSchedule.SelectedRows[0].Cells["Id"].Value?.ToString();
        var lesson = _store.Data?.Lessons.FirstOrDefault(l => l.Id == id);
        if (lesson == null)
        {
            MessageBox.Show("Урок не найден в модели.", "Перенос",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var f = new TransferForm(_store, lesson);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            RefreshGrid();
            LblStatus.Text = "Перенос выполнен";
        }
    }
}