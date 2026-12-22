using System;
using System.Collections.Generic;

namespace vMenuClient
{
    /// <summary>
    /// One camera position of a freecam path. Rotation is in degrees.
    /// </summary>
    public class CameraPoint
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float Pitch { get; set; }
        public float Roll { get; set; }
        public float Yaw { get; set; }
        public float Fov { get; set; }
    }

    /// <summary>
    /// Smooth movement through a list of camera points (Catmull-Rom, so the camera passes through every point).
    /// </summary>
    internal static class CameraPath
    {
        /// <summary>
        /// The camera at <paramref name="position"/>: 0 is the first point, 1.5 is halfway between the second and third.
        /// A looping path has one more section, from the last point back to the first.
        /// </summary>
        internal static CameraPoint At(IList<CameraPoint> points, float position, bool loop)
        {
            var sections = Sections(points.Count, loop);
            if (sections == 0)
            {
                return points[0];
            }
            position = Math.Max(0f, Math.Min(position, sections));
            var section = Math.Min((int)position, sections - 1);
            var t = position - section;

            CameraPoint Get(int index) => loop
                ? points[((index % points.Count) + points.Count) % points.Count]
                : points[Math.Max(0, Math.Min(index, points.Count - 1))];

            CameraPoint a = Get(section - 1), b = Get(section), c = Get(section + 1), d = Get(section + 2);
            return new CameraPoint
            {
                X = Spline(a.X, b.X, c.X, d.X, t),
                Y = Spline(a.Y, b.Y, c.Y, d.Y, t),
                Z = Spline(a.Z, b.Z, c.Z, d.Z, t),
                Pitch = Math.Max(-89f, Math.Min(AngleSpline(a.Pitch, b.Pitch, c.Pitch, d.Pitch, t), 89f)),
                Roll = AngleSpline(a.Roll, b.Roll, c.Roll, d.Roll, t),
                Yaw = AngleSpline(a.Yaw, b.Yaw, c.Yaw, d.Yaw, t),
                Fov = Math.Max(1f, Math.Min(Spline(a.Fov, b.Fov, c.Fov, d.Fov, t), 130f)),
            };
        }

        internal static int Sections(int points, bool loop) => points < 2 ? 0 : loop ? points : points - 1;

        private static float Spline(float a, float b, float c, float d, float t)
        {
            return 0.5f * ((2f * b) + ((c - a) * t) + (((2f * a) - (5f * b) + (4f * c) - d) * t * t) + (((3f * b) - a - (3f * c) + d) * t * t * t));
        }

        /// <summary>
        /// Turns the short way round: from 350 to 10 degrees is 20 degrees, not 340.
        /// </summary>
        private static float AngleSpline(float a, float b, float c, float d, float t)
        {
            a = b + Difference(b, a);
            c = b + Difference(b, c);
            d = c + Difference(c, d);
            return Spline(a, b, c, d, t);
        }

        private static float Difference(float from, float to)
        {
            var difference = (to - from) % 360f;
            return difference > 180f ? difference - 360f : difference < -180f ? difference + 360f : difference;
        }
    }
}
