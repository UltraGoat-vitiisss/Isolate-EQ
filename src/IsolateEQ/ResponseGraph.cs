using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace IsolateEQ;

public sealed class ResponseGraph : FrameworkElement
{
    private EqSettings settings = new(new float[13], -6);
    private int rate = 48000;
    private static readonly Brush Muted = Frozen("#96A4AF");
    private static readonly Brush Accent = Frozen("#67DAC5");
    private static readonly Brush GridLine = Frozen("#28333B");
    private static readonly Brush ZeroLine = Frozen("#4E626C");
    private static readonly Brush Fill = Frozen("#153B36");
    private static readonly Typeface Typeface = new("Segoe UI");
    private static readonly double[] Ticks = [20, 50, 100, 200, 500, 1000, 2000, 5000, 10000, 20000];

    private static Brush Frozen(string color)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        b.Freeze();
        return b;
    }
    public void SetResponse(EqSettings value, int sampleRate)
    {
        settings = value;
        rate = sampleRate is >= 44100 and <= 192000 ? sampleRate : 48000;
        InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if (ActualWidth < 140 || ActualHeight < 75) return;
        var plot = new Rect(42, 18, ActualWidth - 57, ActualHeight - 47);
        double maxF = Math.Min(20000, rate / 2.0 - 1);
        double X(double f) => plot.Left + Math.Log(f / 20) / Math.Log(maxF / 20) * plot.Width;
        var gains = settings.Gains;
        const int n = 320;
        double[] response = new double[n + 1];
        for (int i = 0; i <= n; i++)
        {
            double f = 20 * Math.Pow(maxF / 20, (double)i / n);
            response[i] = ResponseMath.GainDb(gains, settings.Preamp, settings.Enabled, rate, f);
        }
        double low = Math.Min(-12, Math.Floor(response.Min() / 6) * 6);
        double high = Math.Max(12, Math.Ceiling(response.Max() / 6) * 6);
        double Y(double db) => plot.Top + (high - db) / (high - low) * plot.Height;
        var pen = new Pen(GridLine, 1);
        double step = high - low <= 36 ? 6 : high - low <= 72 ? 12 : 24;
        for (double d = Math.Ceiling(low / step) * step; d <= high; d += step)
        {
            double y = Y(d);
            dc.DrawLine(d == 0 ? new Pen(ZeroLine, 1.2) : pen, new Point(plot.Left, y), new Point(plot.Right, y));
            Text(dc, d > 0 ? "+" + d.ToString("0") : d.ToString("0"), plot.Left - 9, y - 6, 10, true);
        }
        foreach (double f in Ticks)
        {
            if (f > maxF) continue;
            double x = X(f);
            dc.DrawLine(pen, new Point(x, plot.Top), new Point(x, plot.Bottom));
            Text(dc, f >= 1000 ? $"{f / 1000:0}k" : $"{f:0}", x, plot.Bottom + 9, 10, center: true);
        }
        Text(dc, "dB", plot.Left - 9, 1, 10, true);
        var points = Enumerable.Range(0,n+1).Select(i => new Point(plot.Left + i * plot.Width/n, Y(response[i]))).ToArray();
        var area = new StreamGeometry();
        using (var ctx = area.Open())
        {
            ctx.BeginFigure(new Point(plot.Left,Y(0)), true, true);
            ctx.PolyLineTo(points,true,false);
            ctx.LineTo(new Point(plot.Right,Y(0)),true,false);
        }
        area.Freeze();
        var line = new StreamGeometry();
        using (var ctx = line.Open())
        {
            ctx.BeginFigure(points[0],false,false);
            ctx.PolyLineTo(points.Skip(1).ToArray(),true,false);
        }
        line.Freeze();
        dc.PushClip(new RectangleGeometry(plot));
        if (settings.Enabled) dc.DrawGeometry(Fill,null,area);
        dc.DrawGeometry(null,new Pen(settings.Enabled ? Accent : Muted,2),line);
        foreach (int f in EqSettings.Frequencies)
        {
            var pt = new Point(X(f),Y(ResponseMath.GainDb(gains,settings.Preamp,settings.Enabled,rate,f)));
            dc.DrawEllipse(settings.Enabled ? Accent : Muted, new Pen(Frozen("#11161B"),1.2),pt,3.2,3.2);
        }
        dc.Pop();
        Text(dc, settings.Enabled ? L.Bi($"Réponse théorique · {rate/1000.0:0.#} kHz",$"Theoretical response · {rate/1000.0:0.#} kHz") : L.Bi("Bypass · réponse neutre","Bypass · flat response"), plot.Right, 1, 10, true);
    }
    private void Text(DrawingContext dc, string text, double x,double y, double size,bool right=false,bool center=false)
    {
        var ft = new FormattedText(text,CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,Typeface,size,Muted,VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(ft,new Point(x - (right ? ft.Width : center ? ft.Width/2 : 0),y));
    }
}
