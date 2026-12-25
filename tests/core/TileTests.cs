using System;
using System.Collections.Generic;
using System.Linq;
using Earthflow.Core;
using Xunit;
using Xunit.Abstractions;

public class TileTests
{
    readonly ITestOutputHelper output;

    public TileTests(ITestOutputHelper output) => this.output = output;

    // Every place on a grid that the camera at this viewpoint can see.
    static IEnumerable<(double Lon, double Lat)> Visible(Viewpoint view, double step)
    {
        Vec3 below = Sphere.Point(view.Longitude, view.Latitude), eye = below * view.Distance;
        Vec3 right = Sphere.East(view.Longitude), up = Sphere.North(view.Longitude, view.Latitude);
        double tall = Math.Tan(Orbit.FieldOfView / 2 * Sphere.Degrees);
        for (double lat = -90 + step / 2; lat < 90; lat += step)
            for (double lon = -180 + step / 2; lon < 180; lon += step)
            {
                Vec3 point = Sphere.Point(lon, lat), line = point - eye;
                double ahead = -Vec3.Dot(line, below);
                if (Vec3.Dot(point, below) > 1 / view.Distance
                    && Math.Abs(Vec3.Dot(line, up)) < tall * ahead
                    && Math.Abs(Vec3.Dot(line, right)) < tall * view.Aspect * ahead)
                    yield return (lon, lat);
            }
    }

    static bool Contains(TileId id, double lon, double lat) =>
        lon >= id.West && lon < id.West + id.Span && lat <= id.North && lat > id.South;

    static IEnumerable<Viewpoint> Viewpoints()
    {
        foreach (double altitude in new[] { Orbit.Lowest, 0.3, 1, Orbit.Highest })
            foreach (double lat in new[] { -85.0, -40, 0, 23, 70, 85 })
                foreach (double lon in new[] { -180.0, -17, 100, 179 })
                    yield return new Viewpoint(lon, lat, 1 + altitude, 1.6, 1200);
    }

    static HashSet<TileId> LoadAll(TileSelector selector, Viewpoint view)
    {
        var loaded = new HashSet<TileId>();
        for (int round = 0; round < 10; round++)
        {
            selector.Select(view, id => loaded.Contains(id) ? 1 : 0);
            if (selector.Wanted.Count == 0)
                return loaded;
            loaded.UnionWith(selector.Wanted);
        }
        throw new Exception("Still wants tiles after ten rounds");
    }

    // The sizes of the "500m" grid in https://gibs.earthdata.nasa.gov/wmts/epsg4326/best/1.0.0/WMTSCapabilities.xml
    [Theory]
    [InlineData(3, 10, 5, 27954113.20143589)]
    [InlineData(4, 20, 10, 13977056.60071795)]
    [InlineData(5, 40, 20, 6988528.300358973)]
    [InlineData(6, 80, 40, 3494264.150179486)]
    [InlineData(7, 160, 80, 1747132.075089743)]
    public void GridMatchesNasa(int level, int columns, int rows, double scale)
    {
        Assert.Equal(columns, TileId.ColumnsAt(level));
        Assert.Equal(rows, TileId.RowsAt(level));
        // The map tile standard gives scale for dots of 0.28 mm on an Earth of radius 6378137 m.
        double degreesPerDot = scale * 0.00028 / (6378137 * Sphere.Degrees);
        Assert.Equal(TileId.SpanAt(level) / TileId.Pixels, degreesPerDot, 1e-6);
    }

    [Fact]
    public void ChildrenFillTheirParent()
    {
        var parent = new TileId(4, 3, 11);
        var children = Enumerable.Range(0, 4).Select(parent.Child).ToList();
        Assert.Equal(parent.West, children.Min(c => c.West));
        Assert.Equal(parent.North, children.Max(c => c.North));
        Assert.Equal(parent.South, children.Min(c => c.South));
        Assert.Equal(parent.West + parent.Span, children.Max(c => c.West + c.Span));
        Assert.Equal(4, children.Distinct().Count());
    }

    [Fact]
    public void EveryVisiblePlaceIsDrawnOnce()
    {
        var selector = new TileSelector();
        foreach (Viewpoint view in Viewpoints())
        {
            LoadAll(selector, view);
            foreach ((double lon, double lat) in Visible(view, 1.7))
                Assert.Single(selector.Draw, id => Contains(id, lon, lat));
        }
    }

    [Fact]
    public void EveryViewFitsInMemory()
    {
        var selector = new TileSelector();
        int most = 0;
        for (double altitude = Orbit.Lowest; altitude < Orbit.Highest; altitude *= 1.25)
            for (double lat = -85; lat <= 85; lat += 5)
                foreach (double lon in new[] { 0.0, 7, 33 })
                {
                    var view = new Viewpoint(lon, lat, 1 + altitude, 1.6, TileSelector.SharpestScreen);
                    most = Math.Max(most, LoadAll(selector, view).Count);
                }
        output.WriteLine($"Most tiles needed at once: {most}");
        // Below the number the app keeps, so nothing in use is dropped and downloaded again.
        Assert.InRange(most, 10, TileSelector.KeptTiles);
    }

    [Fact]
    public void SharpestPicturesAreUsedUpClose()
    {
        var selector = new TileSelector();
        LoadAll(selector, new Viewpoint(140, 36, 1 + Orbit.Lowest, 1.6, 1200));
        Assert.Contains(selector.Draw, id => id.Level == TileId.LastLevel && Contains(id, 140, 36));
    }

    [Fact]
    public void ParentStaysUntilAllItsChildrenHaveFadedIn()
    {
        var selector = new TileSelector();
        var view = new Viewpoint(140, 36, 1.3, 1.6, 1200);
        HashSet<TileId> loaded = LoadAll(selector, view);
        TileId child = selector.Draw.First(id => Contains(id, 140, 36));
        TileId parent = loaded.Single(id => id.Level == child.Level - 1 && Contains(id, 140, 36));
        Assert.DoesNotContain(parent, selector.Draw);

        selector.Select(view, id => id.Equals(child) ? 0.5f : loaded.Contains(id) ? 1 : 0);
        Assert.Contains(child, selector.Draw);
        Assert.True(selector.Draw.IndexOf(parent) >= 0 && selector.Draw.IndexOf(parent) < selector.Draw.IndexOf(child));

        selector.Select(view, id => id.Equals(child) || !loaded.Contains(id) ? 0 : 1);
        Assert.Contains(parent, selector.Draw);
        Assert.Equal(child, Assert.Single(selector.Wanted));
    }

    [Fact]
    public void QueueRetriesWithGrowingWaits()
    {
        var queue = new DownloadQueue();
        var wanted = new List<TileId> { new TileId(3, 0, 0) };
        Assert.True(queue.TryStart(wanted, 0, out TileId id));
        Assert.False(queue.TryStart(wanted, 0, out _));
        queue.Failed(id, 0);
        Assert.False(queue.TryStart(wanted, 0.9, out _));
        Assert.True(queue.TryStart(wanted, 1, out _));
        queue.Failed(id, 1);
        Assert.False(queue.TryStart(wanted, 2.9, out _));
        Assert.True(queue.TryStart(wanted, 3, out _));
    }

    [Fact]
    public void QueueNoticesAnOutageAndRecovers()
    {
        var queue = new DownloadQueue();
        var wanted = Enumerable.Range(0, 10).Select(c => new TileId(3, 0, c)).ToList();
        var started = new List<TileId>();
        while (queue.TryStart(wanted, 0, out TileId id))
            started.Add(id);
        Assert.Equal(8, started.Count);
        foreach (TileId id in started)
            queue.Failed(id, 0);
        Assert.True(queue.ServiceDown);

        // One careful request, and then everything again as soon as it works.
        Assert.True(queue.TryStart(wanted, 0, out TileId probe));
        Assert.False(queue.TryStart(wanted, 0, out _));
        queue.Finished(probe);
        Assert.False(queue.ServiceDown);
        wanted.Remove(probe);
        Assert.True(queue.TryStart(wanted, 0, out TileId again));
        Assert.Contains(again, started);
    }
}
