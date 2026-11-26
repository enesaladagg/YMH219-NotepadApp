using System.ComponentModel;
using System.Drawing.Drawing2D;
using YMH219.NotepadApp.Models;

namespace YMH219.NotepadApp.Controls;

/// <summary>
/// Yazım hatalarının altını kırmızı dalgalı çizgiyle gösteren metin kutusu.
/// </summary>
/// <remarks>
/// Standart TextBox kelimelerin altını çizemez. Bu sınıf, kutunun kendi çizimi bittikten
/// hemen sonra (WM_PAINT) her hatalı kelimenin ekrandaki konumunu sorar ve altına dalga çizer.
/// Metnin kendisine (biçim, geri al geçmişi) hiç dokunulmaz.
/// Yazarken hata konumları anlık olarak kaydırılır; böylece yeniden denetim gelene kadar
/// çizgiler kelimelerin altında kalır.
/// </remarks>
public sealed class SpellCheckTextBox : TextBox
{
    private const int WmPaint = 0x000F;

    private IReadOnlyList<SpellingIssue> _issues = Array.Empty<SpellingIssue>();
    private int _lastLength;

    /// <summary>Dalgalı çizgi rengi.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color SquiggleColor { get; set; } = Color.FromArgb(232, 72, 85);

    /// <summary>Tekrarlanan kelime gibi "silinmeli" türündeki sorunların çizgi rengi.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color SecondarySquiggleColor { get; set; } = Color.FromArgb(80, 140, 255);

    /// <summary>Gösterilecek yazım sorunları.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<SpellingIssue> Issues
    {
        get => _issues;
        set
        {
            _issues = value ?? Array.Empty<SpellingIssue>();
            _lastLength = TextLength;
            if (IsHandleCreated)
            {
                Invalidate();
            }
        }
    }

    /// <summary>Verilen karakter konumundaki sorunu döndürür.</summary>
    public SpellingIssue? IssueAt(int charIndex)
    {
        foreach (SpellingIssue issue in _issues)
        {
            if (charIndex >= issue.Start && charIndex <= issue.End)
            {
                return issue;
            }
        }

        return null;
    }

    /// <summary>Verilen konumdan sonraki ilk sorunu (yoksa baştakini) döndürür.</summary>
    public SpellingIssue? NextIssue(int fromIndex) =>
        _issues.Where(i => i.Start > fromIndex).MinBy(i => i.Start) ?? _issues.MinBy(i => i.Start);

    /// <inheritdoc />
    protected override void OnTextChanged(EventArgs e)
    {
        int delta = TextLength - _lastLength;
        _lastLength = TextLength;
        if (_issues.Count > 0 && delta != 0)
        {
            ShiftIssues(delta);
            InvalidateCurrentLine();
        }

        base.OnTextChanged(e);
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        base.OnMouseUp(mevent);
        if (_issues.Count > 0)
        {
            Invalidate(); // Seçim vurgusu çizgileri silmiş olabilir.
        }
    }

    /// <inheritdoc />
    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (_issues.Count > 0 && e.Shift)
        {
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == WmPaint && _issues.Count > 0)
        {
            DrawSquiggles();
        }
    }

    /// <summary>Düzenleme noktasından sonraki hataları kaydırır, düzenlenen kelimeyi listeden çıkarır.</summary>
    private void ShiftIssues(int delta)
    {
        int caret = SelectionStart;
        int editStart = delta > 0 ? caret - delta : caret;
        int oldEditEnd = delta > 0 ? editStart : caret - delta;

        var kept = new List<SpellingIssue>(_issues.Count);
        foreach (SpellingIssue issue in _issues)
        {
            if (issue.End < editStart)
            {
                kept.Add(issue);
            }
            else if (issue.Start > oldEditEnd)
            {
                kept.Add(issue with { Start = issue.Start + delta });
            }
        }

        _issues = kept;
    }

    private void InvalidateCurrentLine()
    {
        if (!IsHandleCreated || TextLength == 0)
        {
            return;
        }

        int lineStart = Math.Min(GetFirstCharIndexOfCurrentLine(), TextLength - 1);
        Point p = GetPositionFromCharIndex(Math.Max(0, lineStart));
        Invalidate(new Rectangle(0, p.Y, ClientSize.Width, Font.Height + 6));
    }

    private void DrawSquiggles()
    {
        string text = Text;
        int length = text.Length;
        float scale = DeviceDpi / 96f;
        int lineHeight = Font.Height;

        using Graphics g = CreateGraphics();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var primary = new Pen(SquiggleColor, 1.2f * scale);
        using var secondary = new Pen(SecondarySquiggleColor, 1.2f * scale);

        foreach (SpellingIssue issue in _issues)
        {
            if (issue.Length <= 0 || issue.End > length)
            {
                continue;
            }

            Point start = GetPositionFromCharIndex(issue.Start);
            if (start.Y < -lineHeight || start.Y > ClientSize.Height)
            {
                continue;
            }

            Point last = GetPositionFromCharIndex(issue.End - 1);
            if (last.Y != start.Y)
            {
                continue; // Satır sonunda bölünmüş kelime: atla.
            }

            int lastWidth = TextRenderer.MeasureText(g, text[issue.End - 1].ToString(), Font, Size.Empty,
                TextFormatFlags.NoPadding).Width;
            float y = start.Y + lineHeight - (1.5f * scale);
            DrawWave(g, issue.Action == SpellingAction.Delete ? secondary : primary, start.X, last.X + lastWidth, y, scale);
        }
    }

    private static void DrawWave(Graphics g, Pen pen, float x1, float x2, float y, float scale)
    {
        if (x2 - x1 < 3)
        {
            return;
        }

        float step = 2.2f * scale;
        float amplitude = 1.4f * scale;
        var points = new List<PointF>();
        bool up = true;
        for (float x = x1; x < x2; x += step)
        {
            points.Add(new PointF(x, y + (up ? -amplitude : amplitude)));
            up = !up;
        }

        points.Add(new PointF(x2, y + (up ? -amplitude : amplitude)));
        if (points.Count >= 2)
        {
            g.DrawLines(pen, points.ToArray());
        }
    }
}
