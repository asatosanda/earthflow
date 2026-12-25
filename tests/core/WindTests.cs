using System;
using System.Collections.Generic;
using System.Linq;
using Earthflow.Core;
using Xunit;
using Xunit.Abstractions;

/// <summary>
/// The made-up wind turns the whole globe like a solid ball around a tilted axis. Every particle must go around in
/// a circle and come back to where it started, so any difference is an error.
/// </summary>
public class WindTests
{
    const double Speed = 100, Radius = Sphere.RadiusKm * 1000, Turn = 2 * Math.PI * Radius / Speed;
    // One frame at 60 fps, seen from the starting height.
    static readonly double FrameSeconds = WindClock.SpeedUp(2.4) / 60;
    static readonly Vec3 Axis = Sphere.Point(20, 50);

    readonly ITestOutputHelper output;

    public WindTests(ITestOutputHelper output) => this.output = output;

    static Vec3 Ball(Vec3 p) => Vec3.Cross(Axis, p) * Speed;

    static IEnumerable<Vec3> Starts() =>
        from lat in new[] { -80, -45, -5, 30, 62, 89 }
        from lon in new[] { -170, -60, 10, 95 }
        select Sphere.Point(lon, lat);

    /// <summary>The largest distance from the start after one turn, in km.</summary>
    static double Error(WindPath.Step step, double seconds, Func<Vec3, Vec3> wind)
    {
        int steps = (int)Math.Ceiling(Turn / seconds);
        return Starts().Max(start =>
        {
            Vec3 p = start;
            for (int i = 0; i < steps; i++)
                p = step(p, Turn / steps, q => wind(q) * (1 / Radius));
            return (p - start).Length * Sphere.RadiusKm;
        });
    }

    [Fact]
    public void MidpointIsAccurateEnough()
    {
        foreach (double seconds in new[] { FrameSeconds, 6 * FrameSeconds, 60 * FrameSeconds })
            output.WriteLine($"Steps of {seconds / 60:0} min: Euler {Error(WindPath.Euler, seconds, Ball):0.0000} km, "
                + $"midpoint {Error(WindPath.Midpoint, seconds, Ball):0.0000} km, "
                + $"four looks {Error(WindPath.FourLooks, seconds, Ball):0.0000} km");
        Assert.True(Error(WindPath.Midpoint, FrameSeconds, Ball) < 0.1);
        // Even at 10 fps the error stays far below the 55 km between wind values.
        Assert.True(Error(WindPath.Midpoint, 6 * FrameSeconds, Ball) < 5);
    }

    [Fact]
    public void HalfTheStepGivesAQuarterOfTheError()
    {
        double ratio = Error(WindPath.Midpoint, 60 * FrameSeconds, Ball) / Error(WindPath.Midpoint, 30 * FrameSeconds, Ball);
        Assert.InRange(ratio, 3.5, 4.5);
    }

    [Fact]
    public void StoredMapGivesTheSameWind()
    {
        WindGrid grid = WindGrid.From(Ball, Speed);
        var random = new Random(1);
        double worst = 0;
        for (int i = 0; i < 20000; i++)
        {
            Vec3 p = Sphere.Point(random.NextDouble() * 360 - 180, Math.Asin(2 * random.NextDouble() - 1) / Sphere.Degrees);
            worst = Math.Max(worst, (grid.At(p) - Ball(p)).Length);
        }
        output.WriteLine($"Largest difference {worst:0.00} m/s of {Speed}");
        // Half a byte step each way, and a little for blending.
        Assert.True(worst < 0.6);
        // Across the date line and at both poles.
        foreach (Vec3 p in new[] { Sphere.Point(179.9, 10), Sphere.Point(-179.9, 10), new Vec3(0, 1, 0), new Vec3(0, -1, 0) })
            Assert.True((grid.At(p) - Ball(p)).Length < 0.6);
    }

    [Fact]
    public void PathsThroughAStoredMapComeBack()
    {
        WindGrid grid = WindGrid.From(Ball, Speed);
        double error = Error(WindPath.Midpoint, 6 * FrameSeconds, grid.At);
        output.WriteLine($"After {2 * Math.PI * Sphere.RadiusKm:0} km: {error:0} km off");
        Assert.True(error < 55);
    }

    [Fact]
    public void ClockPicksMapsAndStartsAgain()
    {
        var clock = new WindClock(new DateTime(2026, 1, 10), 6, 41);
        clock.Advance(9 * 3600);
        Assert.Equal(1, clock.Before);
        Assert.Equal(0.5, clock.Share, 1e-9);
        clock.Set(240);
        Assert.Equal(39, clock.Before);
        Assert.Equal(1, clock.Share, 1e-9);
        clock.Advance(3600);
        Assert.Equal(1, clock.Hours, 1e-9);
    }

    [Fact]
    public void CapReachesTheCornersOfTheScreen()
    {
        double aspect = 1.6, distance = 1 + Orbit.Lowest, cap = ViewCap.Radius(distance, aspect);
        // From the camera, the cap's edge is seen exactly at the angle of the corner.
        double corner = Math.Tan(Orbit.FieldOfView / 2 * Sphere.Degrees) * Math.Sqrt(1 + aspect * aspect);
        Assert.Equal(corner, Math.Sin(cap) / (distance - Math.Cos(cap)), 1e-9);
        Assert.Equal(Math.Acos(1 / 3.4), ViewCap.Radius(3.4, aspect), 1e-9);
    }

    [Fact]
    public void GrowingCapStaysEvenlyFilled()
    {
        double small = 0.2, large = 0.5;
        double left = 1 - ViewCap.Newcomers(small, large);
        // Those left behind are now as dense as an even spread over the large cap.
        Assert.Equal((1 - Math.Cos(small)) / (1 - Math.Cos(large)), left, 1e-12);
        Assert.Equal(0, ViewCap.Newcomers(large, small));
    }
}
