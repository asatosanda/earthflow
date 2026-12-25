using System;

namespace Earthflow.Core
{
    /// <summary>
    /// One square picture in NASA GIBS's "500m" grid for longitude and latitude. The grid starts at 180° W, 90° N.
    /// Tiles are 288° wide at level 0 and halve at each level, so level 3 is the first that fits the globe exactly.
    /// </summary>
    public readonly struct TileId : IEquatable<TileId>
    {
        public const int FirstLevel = 3, LastLevel = 7, Pixels = 512;

        public readonly int Level, Row, Column;

        public TileId(int level, int row, int column)
        {
            Level = level;
            Row = row;
            Column = column;
        }

        public static double SpanAt(int level) => 288.0 / (1 << level);
        public static int RowsAt(int level) => (int)Math.Ceiling(180 / SpanAt(level));
        public static int ColumnsAt(int level) => (int)Math.Ceiling(360 / SpanAt(level));

        public double Span => SpanAt(Level);
        public double West => -180 + Column * Span;
        public double North => 90 - Row * Span;
        public double South => North - Span;

        public TileId Child(int index) => new TileId(Level + 1, 2 * Row + (index >> 1), 2 * Column + (index & 1));

        public string Url =>
            "https://gibs.earthdata.nasa.gov/wmts/epsg4326/best/BlueMarble_ShadedRelief_Bathymetry/default/500m/"
            + $"{Level}/{Row}/{Column}.jpeg";

        public bool Equals(TileId other) => Level == other.Level && Row == other.Row && Column == other.Column;
        public override bool Equals(object other) => other is TileId id && Equals(id);
        public override int GetHashCode() => (Level << 20) ^ (Row << 10) ^ Column;
        public override string ToString() => $"{Level}/{Row}/{Column}";
    }
}
