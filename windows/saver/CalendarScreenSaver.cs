// Salvapantallas de Windows: fondo negro, dos columnas con los eventos pendientes de hoy.
// Trabajo (rojo) a la izquierda, personal (azul tipo Google Calendar) a la derecha.
// Lee %LOCALAPPDATA%\CalendarScreenSaver\agenda.json, que escribe Get-Agenda.ps1 (Outlook COM).
//
// Compilar con build.ps1. Instalar: clic derecho sobre CalendarScreenSaver.scr -> Instalar.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0].Trim().ToLowerInvariant() : "/s";

        // /c: configuración (no hay opciones). /p: vista previa en miniatura (no soportada).
        if (mode.StartsWith("/c"))
        {
            MessageBox.Show(
                "Los eventos vienen de Outlook. Programa Get-Agenda.ps1 con Install-Task.ps1 (ver README).",
                "CalendarScreenSaver");
            return;
        }
        if (mode.StartsWith("/p"))
        {
            return;
        }

        Application.EnableVisualStyles();
        Application.Run(new SaverForm());
    }
}

class AgendaItem
{
    public string Time;
    public string Title;
    public bool AllDay;
    public DateTime End; // UTC
}

class SaverForm : Form
{
    private readonly Timer timer = new Timer();
    private readonly Color workColor = Color.FromArgb(255, 59, 48);       // rojo
    private readonly Color personalColor = Color.FromArgb(26, 115, 232);  // azul Google
    private List<AgendaItem> work = new List<AgendaItem>();
    private List<AgendaItem> personal = new List<AgendaItem>();
    private string statusMessage;
    private DateTime lastLoad = DateTime.MinValue;
    private Point? mouseOrigin;

    private static readonly string AgendaPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CalendarScreenSaver", "agenda.json");

    public SaverForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Color.Black;
        StartPosition = FormStartPosition.Manual;
        Bounds = Screen.PrimaryScreen.Bounds;
        TopMost = true;
        ShowInTaskbar = false;
        DoubleBuffered = true;

        KeyDown += delegate { Close(); };
        MouseDown += delegate { Close(); };
        MouseMove += delegate(object s, MouseEventArgs e)
        {
            // Cerrar solo si el ratón se mueve de verdad (no al aparecer).
            if (mouseOrigin == null) { mouseOrigin = e.Location; return; }
            if (Math.Abs(e.X - mouseOrigin.Value.X) > 10 || Math.Abs(e.Y - mouseOrigin.Value.Y) > 10)
            {
                Close();
            }
        };

        timer.Interval = 1000;
        timer.Tick += delegate
        {
            if ((DateTime.Now - lastLoad).TotalSeconds > 30) LoadAgenda();
            Invalidate();
        };
        timer.Start();

        Cursor.Hide();
        LoadAgenda();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Stop();
        Cursor.Show();
        base.OnFormClosed(e);
    }

    // MARK: datos

    private void LoadAgenda()
    {
        lastLoad = DateTime.Now;
        if (!File.Exists(AgendaPath))
        {
            statusMessage = "Ejecuta Get-Agenda.ps1 para cargar los eventos";
            work = new List<AgendaItem>();
            personal = new List<AgendaItem>();
            return;
        }

        try
        {
            string json = File.ReadAllText(AgendaPath, Encoding.UTF8);
            var root = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);

            object error;
            if (root.TryGetValue("error", out error) && error != null)
            {
                statusMessage = "Outlook no está disponible";
                work = new List<AgendaItem>();
                personal = new List<AgendaItem>();
                return;
            }

            statusMessage = null;
            work = Parse(root, "work");
            personal = Parse(root, "personal");
        }
        catch (Exception)
        {
            statusMessage = "Error al leer agenda.json";
        }
    }

    private static List<AgendaItem> Parse(Dictionary<string, object> root, string key)
    {
        var result = new List<AgendaItem>();
        object list;
        if (!root.TryGetValue(key, out list) || list == null) return result;

        foreach (object o in (IEnumerable)list)
        {
            var d = o as Dictionary<string, object>;
            if (d == null) continue;

            var item = new AgendaItem();
            object v;
            item.Time = d.TryGetValue("time", out v) && v != null ? v.ToString() : "";
            item.Title = d.TryGetValue("title", out v) && v != null ? v.ToString() : "(sin título)";
            item.AllDay = d.TryGetValue("allDay", out v) && v is bool && (bool)v;
            DateTime end;
            if (d.TryGetValue("end", out v) && v != null &&
                DateTime.TryParse(v.ToString(), CultureInfo.InvariantCulture,
                                  DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out end))
            {
                item.End = end;
            }
            else
            {
                item.End = DateTime.MaxValue;
            }
            result.Add(item);
        }
        return result;
    }

    // Solo los eventos que aún no han terminado (los de todo el día siempre se muestran).
    private static List<AgendaItem> Upcoming(List<AgendaItem> items)
    {
        DateTime nowUtc = DateTime.UtcNow;
        return items.Where(i => i.AllDay || i.End > nowUtc).ToList();
    }

    // MARK: dibujo

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Color.Black);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        float w = ClientSize.Width;
        float h = ClientSize.Height;

        if (statusMessage != null)
        {
            using (Font f = new Font("Segoe UI", h * 0.028f, GraphicsUnit.Pixel))
            {
                DrawCentered(g, statusMessage, f, Color.White, w / 2, h / 2);
            }
            return;
        }

        // Separador vertical entre columnas.
        using (var pen = new Pen(Color.FromArgb(51, 255, 255, 255)))
        {
            g.DrawLine(pen, w / 2, h * 0.06f, w / 2, h * 0.94f);
        }

        DateTime nowUtc = DateTime.UtcNow;
        float columnWidth = w * 0.40f;
        DrawColumn(g, "Trabajo", Upcoming(work), workColor, w * 0.05f, columnWidth, h);
        DrawColumn(g, "Personal", Upcoming(personal), personalColor, w * 0.55f, columnWidth, h);
    }

    private void DrawColumn(Graphics g, string title, List<AgendaItem> items, Color color,
                            float left, float width, float h)
    {
        // Coordenadas en píxeles desde arriba (en el Mac son desde abajo; mismas posiciones relativas).
        float headerY = h * (1f - 0.705f);
        float firstRowY = headerY + h * 0.085f;
        float bottomY = h * 0.94f;
        float rowHeight = h * 0.07f;

        using (Font headerFont = new Font("Segoe UI", h * 0.04f, FontStyle.Bold, GraphicsUnit.Pixel))
        {
            DrawLeft(g, title, headerFont, color, left, headerY);
        }

        int rowsFit = Math.Max(1, (int)((bottomY - firstRowY) / rowHeight) + 1);

        using (Font eventFont = new Font("Segoe UI", h * 0.03f, GraphicsUnit.Pixel))
        using (Font emptyFont = new Font("Segoe UI", h * 0.028f, GraphicsUnit.Pixel))
        {
            if (items.Count == 0)
            {
                Color dim = Color.FromArgb(150, color);
                DrawLeft(g, "No quedan eventos hoy", emptyFont, dim, left, firstRowY);
                return;
            }

            for (int row = 0; row < Math.Min(rowsFit, items.Count); row++)
            {
                float y = firstRowY + row * rowHeight;
                DrawEntry(g, items[row], eventFont, color, left, width, y, h);
            }
        }
    }

    private void DrawEntry(Graphics g, AgendaItem item, Font font, Color color,
                           float x, float width, float centerY, float h)
    {
        float barWidth = Math.Max(3f, h * 0.005f);
        float barHeight = h * 0.045f;
        using (var brush = new SolidBrush(color))
        {
            g.FillRectangle(brush, x, centerY - barHeight / 2, barWidth, barHeight);
        }

        float textX = x + barWidth + h * 0.015f;
        string text = string.IsNullOrEmpty(item.Time) ? item.Title : item.Time + "  " + item.Title;
        string fitted = Fit(g, text, font, width - barWidth - h * 0.015f);
        DrawLeft(g, fitted, font, Color.White, textX, centerY);
    }

    // Recorta con "…" hasta que quepa en maxWidth.
    private static string Fit(Graphics g, string text, Font font, float maxWidth)
    {
        if (g.MeasureString(text, font).Width <= maxWidth) return text;
        string result = text;
        while (result.Length > 0)
        {
            result = result.Substring(0, result.Length - 1);
            string candidate = result + "…";
            if (g.MeasureString(candidate, font).Width <= maxWidth) return candidate;
        }
        return "…";
    }

    // Texto alineado a la izquierda, centrado verticalmente en centerY.
    private static void DrawLeft(Graphics g, string text, Font font, Color color, float x, float centerY)
    {
        SizeF size = g.MeasureString(text, font);
        using (var brush = new SolidBrush(color))
        {
            g.DrawString(text, font, brush, x, centerY - size.Height / 2);
        }
    }

    private static void DrawCentered(Graphics g, string text, Font font, Color color, float centerX, float centerY)
    {
        SizeF size = g.MeasureString(text, font);
        using (var brush = new SolidBrush(color))
        {
            g.DrawString(text, font, brush, centerX - size.Width / 2, centerY - size.Height / 2);
        }
    }
}
