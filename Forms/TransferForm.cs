using System.Drawing;
using System.Windows.Forms;
using LessonRescheduler.Domain;
using LessonRescheduler.Services;

namespace LessonRescheduler.Forms;

public sealed class TransferForm : Form
{
    private readonly ScheduleStore _store;
    private readonly Lesson _lesson;
    private TransferValidation? _validation;

    public DateTimePicker DtpDate { get; } = new();
    public DateTimePicker DtpTime { get; } = new();
    public DataGridView DgvConflicts { get; } = new();
    public TextBox TxtReason { get; } = new();
    public Button BtnConfirm { get; } = new();
    public Button BtnCancel { get; } = new();
    public Button BtnReset { get; } = new();
    public Label LblValidation { get; } = new();

    public TransferForm(ScheduleStore store, Lesson lesson)
    {
        _store = store;
        _lesson = lesson;
        if (_store.Data == null)
            throw new InvalidOperationException("Модель не загружена");

        Text = $"Перенос урока {_lesson.Id}";
        Width = 980;
        Height = 660;
        MinimumSize = new Size(980, 660);
        StartPosition = FormStartPosition.CenterParent;

        BuildUi();
        Load += (_, _) => InitializeValues();
    }

    private void BuildUi()
    {
        var lblInfo = new Label
        {
            Left = 15,
            Top = 15,
            Width = 930,
            Height = 48,
            AutoSize = false,
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = ContentAlignment.MiddleLeft
        };
        lblInfo.Text =
            $"Урок {_lesson.Id}: {_lesson.Discipline}, группа {_lesson.GroupId}, преподаватель {_lesson.TeacherId}\r\n" +
            $"Сейчас: {_lesson.Start:yyyy-MM-dd HH:mm} — {_lesson.End:HH:mm}, статус {_lesson.Status}, версия {_lesson.Version}";

        var lblDate = new Label { Text = "Новая дата:", Left = 15, Top = 80, AutoSize = true };
        DtpDate.Left = 130; DtpDate.Top = 76; DtpDate.Width = 170;
        DtpDate.Format = DateTimePickerFormat.Short;

        var lblTime = new Label { Text = "Новое время:", Left = 320, Top = 80, AutoSize = true };
        DtpTime.Left = 440; DtpTime.Top = 76; DtpTime.Width = 110;
        DtpTime.Format = DateTimePickerFormat.Time;
        DtpTime.ShowUpDown = true;

        BtnReset.Text = "Сбросить";
        BtnReset.Left = 570; BtnReset.Top = 74;
        BtnReset.Width = 110; BtnReset.Height = 30;

        var lblStatus = new Label { Text = "Проверка:", Left = 15, Top = 116, AutoSize = true };
        LblValidation.Left = 130; LblValidation.Top = 112;
        LblValidation.Width = 815; LblValidation.Height = 26;
        LblValidation.AutoSize = false;
        LblValidation.BorderStyle = BorderStyle.FixedSingle;
        LblValidation.TextAlign = ContentAlignment.MiddleLeft;

        var lblConflicts = new Label { Text = "Конфликты:", Left = 15, Top = 150, AutoSize = true };
        DgvConflicts.Left = 15; DgvConflicts.Top = 175;
        DgvConflicts.Width = 930; DgvConflicts.Height = 200;
        DgvConflicts.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        DgvConflicts.ReadOnly = true;
        DgvConflicts.AllowUserToAddRows = false;
        DgvConflicts.AllowUserToDeleteRows = false;
        DgvConflicts.RowHeadersVisible = false;
        DgvConflicts.AutoGenerateColumns = false;
        DgvConflicts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        DgvConflicts.Columns.Add(new DataGridViewTextBoxColumn
        { Name = "Severity", HeaderText = "Тип", Width = 80 });
        DgvConflicts.Columns.Add(new DataGridViewTextBoxColumn
        { Name = "Code", HeaderText = "Код", Width = 170 });
        DgvConflicts.Columns.Add(new DataGridViewTextBoxColumn
        { Name = "Message", HeaderText = "Сообщение", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });

        var lblReason = new Label
        { Text = "Причина (обязательна при мягких конфликтах):", Left = 15, Top = 390, AutoSize = true };
        TxtReason.Left = 15; TxtReason.Top = 415;
        TxtReason.Width = 930; TxtReason.Height = 60;
        TxtReason.Multiline = true;
        TxtReason.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        BtnConfirm.Text = "Перенести";
        BtnConfirm.Left = 15; BtnConfirm.Top = 495;
        BtnConfirm.Width = 150; BtnConfirm.Height = 36;
        BtnConfirm.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        BtnCancel.Text = "Отмена";
        BtnCancel.Left = 180; BtnCancel.Top = 495;
        BtnCancel.Width = 120; BtnCancel.Height = 36;
        BtnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        Controls.AddRange(new Control[]
        {
            lblInfo,
            lblDate, DtpDate,
            lblTime, DtpTime,
            BtnReset,
            lblStatus, LblValidation,
            lblConflicts, DgvConflicts,
            lblReason, TxtReason,
            BtnConfirm, BtnCancel
        });

        DtpDate.ValueChanged += (_, _) => RefreshValidation();
        DtpTime.ValueChanged += (_, _) => RefreshValidation();
        TxtReason.TextChanged += (_, _) => UpdateConfirmState();
        BtnConfirm.Click += OnConfirmClick;
        BtnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        BtnReset.Click += (_, _) => ResetToOriginal();
    }

    private void InitializeValues()
    {
        ResetToOriginal();
    }

    private void ResetToOriginal()
    {
        DtpDate.Value = _lesson.Start.Date;
        DtpTime.Value = DateTime.Today.Add(_lesson.Start.TimeOfDay);
        RefreshValidation();
    }

    private DateTime GetNewStart()
    {
        var d = DtpDate.Value.Date;
        var t = DtpTime.Value;
        return new DateTime(d.Year, d.Month, d.Day, t.Hour, t.Minute, 0);
    }

    private void RefreshValidation()
    {
        var newStart = GetNewStart();
        var req = new TransferRequest
        {
            LessonId = _lesson.Id,
            NewStart = newStart,
            Reason = TxtReason.Text,
            ExpectedVersion = _lesson.Version
        };
        _validation = _store.ValidateTransfer(req, DateTime.Now);

        DgvConflicts.Rows.Clear();
        foreach (var c in _validation.Conflicts)
        {
            var idx = DgvConflicts.Rows.Add(c.Severity.ToString(), c.Code, c.Message);
            DgvConflicts.Rows[idx].DefaultCellStyle.BackColor =
                c.Severity == Severity.Hard ? Color.MistyRose : Color.LemonChiffon;
        }

        var hardCount = _validation.Conflicts.Count(c => c.Severity == Severity.Hard);
        var softCount = _validation.Conflicts.Count(c => c.Severity == Severity.Soft);

        if (!_validation.Allowed)
            LblValidation.Text = $"Перенос запрещён: жёстких конфликтов — {hardCount}" +
                                 (softCount > 0 ? $", мягких — {softCount}" : "");
        else if (softCount > 0)
            LblValidation.Text = $"Перенос разрешён, но есть мягкие конфликты ({softCount}) — укажите причину";
        else
            LblValidation.Text = "Перенос разрешён, конфликтов нет";

        LblValidation.ForeColor = _validation.Allowed ? Color.DarkGreen : Color.DarkRed;

        TxtReason.Enabled = _validation.HasSoft;
        UpdateConfirmState();
    }

    private void UpdateConfirmState()
    {
        var allowed = _validation?.Allowed == true;
        var needsReason = _validation?.HasSoft == true;
        var reasonMissing = needsReason && string.IsNullOrWhiteSpace(TxtReason.Text);

        BtnConfirm.Enabled = allowed && !reasonMissing;

        // подсветка поля причины, если она нужна, но не заполнена
        TxtReason.BackColor = (needsReason && reasonMissing) ? Color.MistyRose : SystemColors.Window;
    }

    private void OnConfirmClick(object? sender, EventArgs e)
    {
        if (_validation == null || !_validation.Allowed) return;
        if (_validation.HasSoft && string.IsNullOrWhiteSpace(TxtReason.Text))
        {
            MessageBox.Show("При мягких конфликтах нужно указать причину.", "Перенос",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var req = new TransferRequest
        {
            LessonId = _lesson.Id,
            NewStart = GetNewStart(),
            Reason = _validation.HasSoft ? TxtReason.Text.Trim() : "",
            ExpectedVersion = _lesson.Version
        };

        var check = _store.ValidateTransfer(req, DateTime.Now);
        if (!check.Allowed)
        {
            RefreshValidation();
            MessageBox.Show("Конфликты изменились, перенос невозможен. Проверьте список.", "Перенос",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (check.HasSoft && string.IsNullOrWhiteSpace(req.Reason))
        {
            MessageBox.Show("При мягких конфликтах нужно указать причину.", "Перенос",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            _store.ExecuteTransfer(req, DateTime.Now);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось выполнить перенос:\n" + ex.Message, "Перенос",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}