using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Earthflow.Core;
using Xunit;
using Xunit.Abstractions;

public class SunAndAirTests
{
    static readonly Vec3[] Table = Air.MakeTable(256);

    readonly ITestOutputHelper output;

    public SunAndAirTests(ITestOutputHelper output) => this.output = output;

    static string Folder([CallerFilePath] string path = "") => Path.GetDirectoryName(path);

    [Fact]
    public void SunMatchesNasaJpl()
    {
        double worst = 0;
        foreach (string line in File.ReadLines(Path.Combine(Folder(), "sun-cases.csv")).Skip(1))
        {
            string[] parts = line.Split(',');
            DateTime when = DateTime.Parse(parts[0], CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);
            Vec3 jpl = Sphere.Point(double.Parse(parts[1], CultureInfo.InvariantCulture), double.Parse(parts[2], CultureInfo.InvariantCulture));
            worst = Math.Max(worst, (Sun.Direction(when) - jpl).Length / Sphere.Degrees);
        }
        output.WriteLine($"Largest difference {worst:0.0000} degrees");
        Assert.True(worst < 0.02);
    }

    static double Largest(Vec3 v) => Math.Max(Math.Abs(v.X), Math.Max(Math.Abs(v.Y), Math.Abs(v.Z)));

    [Fact]
    public void StraightUpMatchesTheExactAnswer()
    {
        // Straight up, each layer has a formula: thickness x scale height. The ozone tent has an area of 15 km.
        Vec3 depth = Air.Gas * (Air.GasHeight * (1 - Math.Exp(-100 / Air.GasHeight)))
            + new Vec3(1, 1, 1) * (Air.HazeLoss * Air.HazeHeight) + Air.Ozone * 15;
        var exact = new Vec3(Math.Exp(-depth.X), Math.Exp(-depth.Y), Math.Exp(-depth.Z));
        Assert.True(Largest(Air.ToSpace(Air.Ground, 1, 4000) - exact) < 1e-4);
        output.WriteLine($"Light that reaches the ground from overhead: red {exact.X:0.00}, green {exact.Y:0.00}, blue {exact.Z:0.00}");
    }

    [Fact]
    public void TableIsAccurate()
    {
        var random = new Random(2);
        double worst = 0;
        for (int i = 0; i < 2000; i++)
        {
            double height = 100 * Math.Pow(random.NextDouble(), 2), radius = Air.Ground + height;
            double lowest = -Math.Sqrt(1 - Math.Pow(Air.Ground / radius, 2)), cosine = lowest + (1 - lowest) * Math.Pow(random.NextDouble(), 3);
            worst = Math.Max(worst, Largest(Air.Lookup(Table, radius, cosine) - Air.ToSpace(radius, cosine, 4000)));
        }
        output.WriteLine($"Largest table error {worst:0.0000}");
        Assert.True(worst < 0.01);
    }

    [Theory]
    [InlineData(3.4)]
    [InlineData(1.12)]
    public void FastGlowMatchesTheSlowOne(double distance)
    {
        Vec3 eye = Sphere.Point(0, 0) * (distance * Air.Ground), sideways = Sphere.East(0);
        var close = Enumerable.Range(0, 12).Select(i => i / 12.0 * Air.Ground);
        var edge = new[] { -300.0, -100, -30, -10, 2, 5, 10, 20, 40, 60, 90 }.Select(h => Air.Ground + h);
        double brightest = 0;
        foreach (int steps in new[] { 6, 8, 12, 16, 24 })
        {
            double worst = 0, total = 0;
            int count = 0;
            string where = "";
            foreach (double miss in close.Concat(edge))
                foreach (double sunAngle in new[] { 0.0, 60, 85, 100, 150 })
                {
                    // A line that passes the center of Earth at this distance.
                    double tilt = Math.Asin(miss / (distance * Air.Ground));
                    Vec3 look = (Sphere.Point(0, 0) * -Math.Cos(tilt) + sideways * Math.Sin(tilt)).Normalized;
                    Vec3 sun = (Sphere.Point(0, 0) * Math.Cos(sunAngle * Sphere.Degrees) + sideways * Math.Sin(sunAngle * Sphere.Degrees)).Normalized;
                    Vec3 slow = Slow(eye, look, sun, miss, sunAngle, distance);
                    double off = Largest(Air.Glow(eye, look, sun, steps, (r, c) => Air.Lookup(Table, r, c)) - slow);
                    brightest = Math.Max(brightest, Largest(slow));
                    total += off;
                    count++;
                    if (off > worst)
                        (worst, where) = (off, $"{miss - Air.Ground:0} km, Sun {sunAngle}, true value {Largest(slow):0.000}");
                }
            output.WriteLine($"{steps} steps: average {total / count:0.0000}, largest {worst:0.0000} at {where}");
            if (steps == Air.Steps)
                Assert.True(worst < 0.01);
        }
        output.WriteLine($"Brightest {brightest:0.00}");
    }

    static readonly System.Collections.Generic.Dictionary<(double, double, double), Vec3> Known = new();

    static Vec3 Slow(Vec3 eye, Vec3 look, Vec3 sun, double miss, double sunAngle, double distance)
    {
        lock (Known)
        {
            if (!Known.TryGetValue((miss, sunAngle, distance), out Vec3 value))
                Known[(miss, sunAngle, distance)] = value = Air.Glow(eye, look, sun, 600, (r, c) => Air.ToSpace(r, c, 600));
            return value;
        }
    }
}
