using System.Drawing;
using System.Windows.Forms;

namespace LessonRescheduler.Forms;

public sealed class ImportErrorsForm : Form
{
    private readonly IReadOnlyList<string> _errors;

    public ListBox LstErrors { get; } = new();
    public Button BtnClose { get; } = new();
    public Button BtnCopy { get; } = new();
    public Label LblCount { get; } = new();

    public ImportErrorsForm(IReadOnlyList<string> errors)
    {
        _errors = errors ?? Array.Empty<string>();

        Text = "Ошибки импорта данных";
        Width = 1180;
        Height = 680;
        MinimumSize = new Size(1180, 680);
        StartPosition = FormStartPosition.CenterParent;

        BuildUi();
        Load += (_, _) => Reload();
    }

    private void BuildUi()
    {
        var topPanel = new Panel { Dock = DockStyle.Top, Height = 60 };

        LblCount.Left = 15; LblCount.Top = 18;
        LblCount.AutoSize = true;

        BtnCopy.Text = "Скопировать в буфер";
        BtnCopy.Left = 870; BtnCopy.Top = 12;
        BtnCopy.Width = 160; BtnCopy.Height = 32;

        BtnClose.Text = "Закрыть";
        BtnClose.Left = 1040; BtnClose.Top = 12;
        BtnClose.Width = 120; BtnClose.Height = 32;

        topPanel.Controls.AddRange(new Control[] { LblCount, BtnCopy, BtnClose });

        LstErrors.Dock = DockStyle.Fill;
        LstErrors.Font = new Font("Consolas", 9.5f);
        LstErrors.HorizontalScrollbar = true;

        Controls.Add(LstErrors);
        Controls.Add(topPanel);

        BtnClose.Click += (_, _) => Close();
        BtnCopy.Click += OnCopyClick;
    }

    private void Reload()
    {
        LstErrors.Items.Clear();
        foreach (var e in _errors)
            LstErrors.Items.Add(e);

        LblCount.Text = $"Ошибок: {_errors.Count}";
    }

    private void OnCopyClick(object? sender, EventArgs e)
    {
        try
        {
            Clipboard.SetText(string.Join(Environment.NewLine, _errors));
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось скопировать:\n" + ex.Message, "Ошибки импорта",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}