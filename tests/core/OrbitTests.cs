using System;
using Earthflow.Core;
using Xunit;

public class OrbitTests
{
    static Orbit Thrown()
    {
        var orbit = new Orbit(0, 0);
        for (int i = 0; i < 20; i++)
            orbit.Drag(-0.01, 0, 0.01);
        orbit.Release();
        return orbit;
    }

    [Fact]
    public void AxesPointEastAndNorth()
    {
        Vec3 here = Sphere.Point(30, 40);
        Vec3 east = (Sphere.Point(30.001, 40) - here) * (1 / (0.001 * Sphere.Degrees * Math.Cos(40 * Sphere.Degrees)));
        Vec3 north = (Sphere.Point(30, 40.001) - here) * (1 / (0.001 * Sphere.Degrees));
        Assert.True((east - Sphere.East(30)).Length < 1e-4);
        Assert.True((north - Sphere.North(30, 40)).Length < 1e-4);
    }

    [Fact]
    public void GroundFollowsThePointer()
    {
        // Dragging left by a small part of the screen moves the view east by the same distance on the ground.
        var orbit = new Orbit(10, 50);
        double before = orbit.Longitude, share = 0.001;
        orbit.Drag(-share, 0, 0.016);
        Vec3 line = Sphere.Point(before, 50) - orbit.Eye;
        Vec3 ahead = Sphere.Point(orbit.Longitude, orbit.Latitude) * -1;
        double onScreen = Vec3.Dot(line, Sphere.East(orbit.Longitude)) / Vec3.Dot(line, ahead)
            / (2 * Math.Tan(Orbit.FieldOfView / 2 * Sphere.Degrees));
        Assert.Equal(-share, onScreen, share * 0.01);
    }

    [Fact]
    public void GlideIsTheSameAtAnyFrameRate()
    {
        Orbit fast = Thrown(), slow = Thrown();
        for (int i = 0; i < 240; i++)
            fast.Step(1 / 120.0);
        for (int i = 0; i < 20; i++)
            slow.Step(1 / 10.0);
        Assert.True(fast.Longitude > 15);
        Assert.Equal(fast.Longitude, slow.Longitude, 1e-9);
    }

    [Fact]
    public void HoldingStillBeforeLettingGoStopsTheGlobe()
    {
        Orbit orbit = Thrown();
        for (int i = 0; i < 30; i++)
            orbit.Drag(0, 0, 0.016);
        orbit.Release();
        double before = orbit.Longitude;
        orbit.Step(1);
        Assert.Equal(before, orbit.Longitude, 0.01);
    }

    [Fact]
    public void ZoomAndLatitudeStayInRange()
    {
        var orbit = new Orbit(179, 0);
        orbit.Zoom(100);
        orbit.Step(10);
        Assert.Equal(Orbit.Lowest, orbit.Altitude, 1e-6);
        orbit.Zoom(-200);
        orbit.Step(10);
        Assert.Equal(Orbit.Highest, orbit.Altitude, 1e-6);
        orbit.Drag(0, -5, 0.016);
        Assert.Equal(85, orbit.Latitude);
        orbit.Drag(-5, 0, 0.016);
        Assert.InRange(orbit.Longitude, -180, 180);
    }
}
