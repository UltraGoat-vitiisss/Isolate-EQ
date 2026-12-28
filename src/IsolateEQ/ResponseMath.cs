using System.Numerics;

namespace IsolateEQ;

/// <summary>Steady-state theoretical response of the unchanged v0.1 DSP (RBJ, Q=1.4).</summary>
public static class ResponseMath
{
    public static double GainDb(EqSettings settings, int rate, double frequency)
        => GainDb(settings.Gains, settings.Preamp, settings.Enabled, rate, frequency);

    public static double GainDb(float[] gains, double preamp, bool enabled, int rate, double frequency)
    {
        if (!enabled) return 0;
        double db = preamp;
        double w = 2 * Math.PI * frequency / rate;
        Complex z = Complex.FromPolarCoordinates(1, -w);
        Complex z2 = z * z;
        for (int i = 0; i < gains.Length; i++)
        {
            if (gains[i] == 0) continue;
            double a = Math.Pow(10, gains[i] / 40.0);
            double center = 2 * Math.PI * EqSettings.Frequencies[i] / rate;
            double alpha = Math.Sin(center) / (2 * 1.4);
            double c = -2 * Math.Cos(center);
            Complex numerator = (1 + alpha * a) + c * z + (1 - alpha * a) * z2;
            Complex denominator = (1 + alpha / a) + c * z + (1 - alpha / a) * z2;
            db += 20 * Math.Log10(numerator.Magnitude / denominator.Magnitude);
        }
        return db;
    }
}
