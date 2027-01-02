using System;
using Earthflow.Core;
using Xunit;

public class ProbeTests
{
    [Fact]
    public void LineOfSightFindsThePlaceItPointsAt()
    {
        Vec3 eye = Sphere.Point(140, 35) * 3.4;
        Vec3 place = Sphere.Point(110, 10);
        Vec3 hit = Sphere.Hit(eye, place - eye).Value;
        Assert.True((hit - place).Length < 1e-12);
        Assert.Equal(110, Sphere.Longitude(hit), 9);
        Assert.Equal(10, Sphere.Latitude(hit), 9);
    }

    [Fact]
    public void LineOfSightCanMissTheGlobe()
    {
        Vec3 eye = Sphere.Point(0, 0) * 3;
        Assert.Null(Sphere.Hit(eye, Sphere.North(0, 0)));
        Assert.Null(Sphere.Hit(eye, eye));
    }

    [Theory]
    [InlineData(10, 0, 270, "west")]
    [InlineData(-10, 0, 90, "east")]
    [InlineData(0, -10, 0, "north")]
    [InlineData(0, 10, 180, "south")]
    [InlineData(5, -5, 315, "north-west")]
    public void DirectionIsWhereTheWindComesFrom(double east, double north, double degrees, string name)
    {
        Vec3 place = Sphere.Point(-70, -40);
        var reading = new WindReading(Sphere.East(-70) * east + Sphere.North(-70, -40) * north, place);
        Assert.Equal(Math.Sqrt(east * east + north * north), reading.Speed, 9);
        Assert.Equal(0, Math.Sin((reading.From - degrees) * Sphere.Degrees), 9);
        Assert.Equal(name, reading.FromName);
    }
}
