using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Earthflow.Core;
using Xunit;

public class TourTests
{
    static (double, double, double, double, double, double)[] Trips => new[]
    {
        (140.0, 35.0, 2.4, 139.7, 35.7, 0.5),
        (136, 33, 1.5, -178, 36, 1.6),
        (-88, 42, 1.7, -38, 48, 1.4),
        (-38, 48, 1.4, -25, -42, 1.6),
        (0, 0, 3.0, 0, 0, 0.3)
    };

    public static IEnumerable<object[]> Flights => Trips.Select(t =>
    {
        double perAltitude = 2 * Math.Tan(20 * Sphere.Degrees);
        return new object[] { Sphere.Point(t.Item1, t.Item2), t.Item3 * perAltitude, Sphere.Point(t.Item4, t.Item5), t.Item6 * perAltitude };
    });

    [Theory]
    [MemberData(nameof(Flights))]
    public void FlightStartsAndEndsExactly(Vec3 from, double startWidth, Vec3 to, double endWidth)
    {
        var flight = new Flight(from, startWidth, to, endWidth);
        Assert.True((flight.AtTime(0).Place - from).Length < 1e-9);
        Assert.True((flight.AtTime(1).Place - to).Length < 1e-9);
        Assert.Equal(startWidth, flight.AtTime(0).Width, 9);
        Assert.Equal(endWidth, flight.AtTime(1).Width, 9);
        Assert.InRange(flight.Seconds, 1, 6);
    }

    [Theory]
    [MemberData(nameof(Flights))]
    public void PictureMovesAtTheSameSpeedAllTheWay(Vec3 from, double startWidth, Vec3 to, double endWidth)
    {
        var flight = new Flight(from, startWidth, to, endWidth);
        const double step = 1e-4;
        for (int i = 1; i < 100; i++)
        {
            (Vec3 place, double width) = flight.At(flight.Length * i / 100);
            (Vec3 next, double nextWidth) = flight.At(flight.Length * i / 100 + step);
            double sideways = Flight.Climb * (next - place).Length / width, zoom = (nextWidth - width) / (Flight.Climb * width);
            Assert.Equal(1, Math.Sqrt(sideways * sideways + zoom * zoom) / step, 3);
        }
    }

    [Fact]
    public void FlightIsShorterThanStayingLow()
    {
        Vec3 from = Sphere.Point(-88, 42), to = Sphere.Point(-38, 48);
        const double width = 0.1;
        double angle = Math.Acos(Vec3.Dot(from, to));
        Assert.True(new Flight(from, width, to, width).Length < Flight.Climb * angle / width);
    }

    [Fact]
    public void OrbitFollowsAFlight()
    {
        var orbit = new Orbit(170, 30);
        Flight flight = orbit.To(-170, 40, 1);
        orbit.Set(flight.AtTime(1));
        orbit.Step(1);
        Assert.Equal(-170, orbit.Longitude, 6);
        Assert.Equal(40, orbit.Latitude, 6);
        Assert.Equal(1, orbit.Altitude, 6);
    }

    static string Root([CallerFilePath] string path = "") => Path.Combine(Path.GetDirectoryName(path), "..", "..");

    /// <summary>Catches mistakes in the tour's text file before they reach the page.</summary>
    [Fact]
    public void TourFileIsComplete()
    {
        using JsonDocument tour = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root(), "unity/Assets/View/Resources/Tour.json")));
        using JsonDocument wind = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root(), "tools/wind/config.json")));
        string[] heights = wind.RootElement.GetProperty("levels").EnumerateArray().Select(l => l.GetProperty("folder").GetString()).ToArray();
        DateTime start = Time(wind.RootElement.GetProperty("start").GetString());
        double last = wind.RootElement.GetProperty("hours").GetDouble() * (wind.RootElement.GetProperty("count").GetInt32() - 1);
        int number = 0;
        foreach (JsonElement stop in tour.RootElement.GetProperty("stops").EnumerateArray())
        {
            string name = $"Stop {++number}", text = stop.GetProperty("text").GetString();
            Assert.False(string.IsNullOrWhiteSpace(stop.GetProperty("title").GetString()), $"{name} needs a title");
            Assert.True(text.Length is > 0 and <= 320, $"{name}: the text has {text.Length} letters. Keep it between 1 and 320");
            Assert.True(!Regex.Replace(text, @"\{(speed|from)\}", "").Any(c => c is '{' or '}'), $"{name}: only {{speed}} and {{from}} can be in curly brackets");
            Assert.Contains(stop.GetProperty("height").GetString(), heights);
            double hours = (Time(stop.GetProperty("time").GetString()) - start).TotalHours;
            Assert.True(hours >= 0 && hours <= last, $"{name}: the time is outside the ten days of wind");
            JsonElement view = stop.GetProperty("view"), marker = stop.GetProperty("marker");
            double altitude = view.GetProperty("altitude").GetDouble();
            Assert.InRange(altitude, Orbit.Lowest, Orbit.Highest);
            Vec3 eye = Place(view) * (1 + altitude);
            Assert.True(Vec3.Dot(eye, Place(marker)) > 1, $"{name}: the marker is behind the globe");
        }
        Assert.True(number >= 2);
    }

    static DateTime Time(string text) => DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);

    static Vec3 Place(JsonElement at)
    {
        Assert.InRange(at.GetProperty("latitude").GetDouble(), -85, 85);
        return Sphere.Point(at.GetProperty("longitude").GetDouble(), at.GetProperty("latitude").GetDouble());
    }
}
