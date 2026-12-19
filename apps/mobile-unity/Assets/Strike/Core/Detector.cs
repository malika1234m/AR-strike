using System;
using System.Collections.Generic;
using System.Globalization;

namespace Strike.Mobile
{
    public interface IPlayerDetectionService
    {
        string Observe(byte[] gray, int width, int height, IEnumerable<string> roster, out float confidence);
    }

    public readonly struct BadgeReading
    {
        public readonly string Marker;
        // Coordinates in the input image, in pixels from the top left.
        public readonly float X, Y, Radius, Contrast;
        public BadgeReading(string marker, float x, float y, float radius, float contrast)
        {
            Marker = marker;
            X = x;
            Y = y;
            Radius = radius;
            Contrast = contrast;
        }

        public bool Centered(int width, int height)
        {
            float dx = X - width * .5f, dy = Y - height * .5f;
            // Stay inside the central portion of the badge, even on a very large print.
            float tolerance = Math.Min(Radius * .78f, Math.Min(width, height) * .075f);
            return dx * dx + dy * dy <= tolerance * tolerance;
        }
    }

    // 8x8 session payload, a solid black frame and a one-cell white margin.
    // Only registered payloads leave the decoder. No images go to the service.
    public sealed class BadgeDetector : IPlayerDetectionService
    {
        public const int Side = 12;
        const int MaxPixels = 1024 * 1024;
        readonly int[] histogram = new int[256];
        readonly Dictionary<ulong, string> allowed = new Dictionary<ulong, string>(16);
        readonly List<BadgeReading> readings = new List<BadgeReading>(16);
        byte[] dark = Array.Empty<byte>();
        int[] component = Array.Empty<int>();

        public static bool Valid(string marker) => marker?.Length == 16 &&
            ulong.TryParse(marker, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _);

        // Coordinates include the margin. The entire session ID replaces the short visual alias.
        public static bool White(ulong payload, int x, int y)
        {
            if (x < 1 || y < 1 || x > 10 || y > 10) return true;
            if (x < 2 || y < 2 || x > 9 || y > 9) return false;
            return ((payload >> ((y - 2) * 8 + x - 2)) & 1) != 0;
        }

        public string Observe(byte[] gray, int width, int height, IEnumerable<string> roster, out float confidence)
        {
            confidence = 0;
            string found = null;
            foreach (var item in Scan(gray, width, height, roster))
            {
                if (!item.Centered(width, height)) continue;
                if (found != null) { confidence = 0; return null; }
                found = item.Marker;
                confidence = item.Contrast;
            }
            return found;
        }

        // The returned list is reused. Consume it before submitting the next image.
        public IReadOnlyList<BadgeReading> Scan(byte[] gray, int w, int h, IEnumerable<string> roster)
        {
            readings.Clear();
            allowed.Clear();
            long length = (long)w * h;
            if (w < 36 || h < 36 || length > MaxPixels || gray == null || gray.Length < length || roster == null)
                return readings;
            foreach (string marker in roster)
            {
                if (!Valid(marker)) continue;
                ulong id = ulong.Parse(marker, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                allowed[id] = allowed.ContainsKey(id) ? null : marker;
                if (allowed.Count > 16) { allowed.Clear(); return readings; }
            }
            if (allowed.Count == 0) return readings;

            int count = (int)length;
            if (dark.Length < count)
            {
                dark = new byte[count];
                component = new int[count];
            }
            Array.Clear(histogram, 0, histogram.Length);
            long total = 0;
            for (int i = 0; i < count; i++) { histogram[gray[i]]++; total += gray[i]; }
            // Otsu threshold to separate dark borders from the surrounding print.
            long sum = 0;
            int population = 0, threshold = -1;
            double best = 0;
            for (int i = 0; i < 255; i++)
            {
                population += histogram[i];
                sum += (long)histogram[i] * i;
                if (population == 0 || population == count) continue;
                double delta = (double)sum / population - (double)(total - sum) / (count - population);
                double score = delta * delta * population * (count - population);
                if (score > best) { best = score; threshold = i; }
            }
            if (threshold < 0) return readings;
            for (int i = 0; i < count; i++) dark[i] = gray[i] <= threshold ? (byte)1 : (byte)0;

            for (int start = 0; start < count; start++)
            {
                if (dark[start] == 0) continue;
                int n = 1, minX = w, maxX = 0, minY = h, maxY = 0;
                component[0] = start;
                dark[start] = 0;
                for (int j = 0; j < n; j++)
                {
                    int at = component[j], y = at / w, x = at - y * w;
                    minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                    minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                    if (x > 0) Add(at - 1, ref n);
                    if (x + 1 < w) Add(at + 1, ref n);
                    if (y > 0) Add(at - w, ref n);
                    if (y + 1 < h) Add(at + w, ref n);
                }
                int width = maxX - minX + 1, height = maxY - minY + 1;
                if (Math.Min(width, height) < 30 || Math.Max(width, height) > Math.Min(width, height) * 2 ||
                    minX == 0 || minY == 0 || maxX == w - 1 || maxY == h - 1 || n < width * height / 8) continue;

                // Opposite corners are the extrema along a diagonal. Use its perpendicular
                // to locate the other pair, including prints tilted near 45 degrees.
                var a = Farthest(new Point((minX + maxX) / 2f, (minY + maxY) / 2f), n, w);
                var c = Farthest(a, n, w);
                Point b = a, d = a;
                float lo = 0, hi = 0;
                for (int j = 0; j < n; j++)
                {
                    int at = component[j];
                    var p = new Point(at % w, at / w);
                    float cross = (c.X - a.X) * (p.Y - a.Y) - (c.Y - a.Y) * (p.X - a.X);
                    if (cross < lo) { lo = cross; b = p; }
                    if (cross > hi) { hi = cross; d = p; }
                }
                float shortest = Math.Min(Math.Min(a.Distance(b), b.Distance(c)), Math.Min(c.Distance(d), d.Distance(a)));
                if (shortest < 27 || shortest < Math.Max(width, height) * .42f) continue;
                Decode(gray, w, h, a, b, c, d, shortest);
                if (readings.Count > 16) { readings.Clear(); break; }
            }
            return readings;
        }

        void Add(int at, ref int n)
        {
            if (dark[at] == 0) return;
            dark[at] = 0;
            component[n++] = at;
        }

        readonly struct Point
        {
            public readonly float X, Y;
            public Point(float x, float y) { X = x; Y = y; }
            public float Distance(Point other)
            {
                float dx = X - other.X, dy = Y - other.Y;
                return (float)Math.Sqrt(dx * dx + dy * dy);
            }
        }

        Point Farthest(Point center, int n, int width)
        {
            float best = -1;
            Point result = center;
            for (int i = 0; i < n; i++)
            {
                int at = component[i], x = at % width, y = at / width;
                float dx = x - center.X, dy = y - center.Y, score = dx * dx + dy * dy;
                if (score > best) { best = score; result = new Point(x, y); }
            }
            return result;
        }

        void Decode(byte[] gray, int w, int h, Point a, Point b, Point c, Point d, float shortest)
        {
            // Map the unit square to this convex quadrilateral by a planar projection.
            float dx = a.X - b.X + c.X - d.X, dy = a.Y - b.Y + c.Y - d.Y;
            float det = (b.X - c.X) * (d.Y - c.Y) - (d.X - c.X) * (b.Y - c.Y);
            if (Math.Abs(det) < 1) return;
            float g = (dx * (d.Y - c.Y) - dy * (d.X - c.X)) / det;
            float k = ((b.X - c.X) * dy - (b.Y - c.Y) * dx) / det;
            if (Math.Abs(g) > .65f || Math.Abs(k) > .65f || g + k < -.65f) return;
            Point Map(float u, float v)
            {
                float z = 1 + g * u + k * v;
                return new Point((a.X + ((1 + g) * b.X - a.X) * u + ((1 + k) * d.X - a.X) * v) / z,
                    (a.Y + ((1 + g) * b.Y - a.Y) * u + ((1 + k) * d.Y - a.Y) * v) / z);
            }
            int Sample(int x, int y)
            {
                var p = Map((x + .5f) / 10, (y + .5f) / 10);
                int px = (int)Math.Round(p.X), py = (int)Math.Round(p.Y);
                if (px < 0 || py < 0 || px >= w || py >= h) return -1;
                int i = py * w + px;
                if (shortest < 55 || px == 0 || px == w - 1 || py == 0 || py == h - 1) return gray[i];
                return (gray[i] * 4 + gray[i - 1] + gray[i + 1] + gray[i - w] + gray[i + w]) / 8;
            }
            int white = 255, black = 0;
            for (int i = 0; i < 10; i++)
            {
                white = Math.Min(white, Math.Min(Math.Min(Sample(i, -1), Sample(i, 10)), Math.Min(Sample(-1, i), Sample(10, i))));
                black = Math.Max(black, Math.Max(Math.Max(Sample(i, 0), Sample(i, 9)), Math.Max(Sample(0, i), Sample(9, i))));
            }
            if (white - black < 72) return;
            int middle = (white + black) / 2;
            ulong id = 0;
            for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
            {
                int sample = Sample(x + 1, y + 1);
                if (sample < 0 || Math.Abs(sample - middle) < 12) return;
                if (sample > middle) id |= 1UL << (y * 8 + x);
            }
            string matched = null;
            for (int r = 0; r < 4; r++)
            {
                if (allowed.TryGetValue(id, out var key))
                {
                    if (key == null || matched != null && matched != key) return;
                    matched = key;
                }
                ulong next = 0;
                for (int i = 0; i < 64; i++) next |= ((id >> i) & 1UL) << (8 * (i % 8) + 7 - i / 8);
                id = next;
            }
            if (matched == null) return;
            var center = Map(.5f, .5f);
            readings.Add(new BadgeReading(matched, center.X, center.Y, shortest / 2, (white - black) / 255f));
        }
    }
}
