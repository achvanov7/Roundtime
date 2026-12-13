using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Roundtime.Core;

namespace Roundtime.App
{
    internal static class FocusArt
    {
        private const double Height = 570;

        private static DoubleAnimation Loop(double from, double to, double seconds, bool reverse = true, double offset = 0)
        {
            var motion = new DoubleAnimation(from, to, TimeSpan.FromSeconds(seconds)) {
                BeginTime = TimeSpan.FromSeconds(-offset),
                AutoReverse = reverse, RepeatBehavior = RepeatBehavior.Forever
            };
            if (reverse) motion.EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut };
            Timeline.SetDesiredFrameRate(motion, 24);
            return motion;
        }

        private static Brush Ink(string color)
        {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        }

        private static DrawingBrush BrushFor(DrawingGroup drawing, double width, double height)
        {
            var brush = new DrawingBrush(drawing) {
                ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, width, height)
            };
            if (brush.CanFreeze) brush.Freeze();
            return brush;
        }

        public static Brush MakeDial(bool animate, bool thumbnail = false)
        {
            var drawing = new DrawingGroup();
            using (var dc = drawing.Open())
            {
                // Sweep a soft highlight over the stationary minute marks.
                if (animate)
                {
                    var turn = new RotateTransform(0, .5, .5);
                    turn.BeginAnimation(RotateTransform.AngleProperty, Loop(0, 360, thumbnail ? 4 : 18, false));
                    var sheen = new LinearGradientBrush(Color.FromArgb(145, 0, 0, 0), Colors.Black, 0) {
                        RelativeTransform = turn
                    };
                    sheen.GradientStops.Add(new GradientStop(thumbnail ? Colors.Transparent : Color.FromArgb(155, 0, 0, 0), .76));
                    dc.PushOpacityMask(sheen);
                }
                var minute = new Pen(Ink("#53637A91"), thumbnail ? 5 : 1.6);
                var hour = new Pen(Ink("#96364D65"), thumbnail ? 9 : 3);
                var quarter = Ink("#527B32");
                double dot = thumbnail ? 8 : 3.5;
                for (int i = 0; i < 60; i++)
                {
                    dc.PushTransform(new RotateTransform(i * 6, 200, 200));
                    if (i % 15 == 0) dc.DrawEllipse(quarter, null, new Point(200, thumbnail ? 46 : 24), dot, dot);
                    else dc.DrawLine(i % 5 == 0 ? hour : minute, new Point(200, thumbnail ? 36 : 20),
                        new Point(200, (thumbnail ? 48 : 25) + (i % 5 == 0 ? 7 : 0)));
                    dc.Pop();
                }
                if (animate) dc.Pop();
            }
            return BrushFor(drawing, 400, 400);
        }

        public static Brush Background(ColorTheme theme, Size size, bool animate, Geometry flake, bool thumbnail = false)
        {
            if (theme == ColorTheme.Classic) return null;
            double width = Height * size.Width / size.Height;
            var drawing = new DrawingGroup();
            using (var dc = drawing.Open())
            {
                if (theme == ColorTheme.Holiday) Snow(dc, width, animate, flake, thumbnail);
                else
                {
                    // Anchor the illustrations at the edges, leaving the central third clear.
                    double scale = Math.Min(1, width / 1200);
                    foreach (bool right in new[] { false, true })
                    {
                        double anchor = theme == ColorTheme.Forest || !right ? 1 : 0;
                        if (theme == ColorTheme.Midnight) anchor = .5;
                        if (theme == ColorTheme.Plum && animate) Petals(dc, right, width, scale, thumbnail);
                        dc.PushTransform(new TranslateTransform(right ? width : 0, Height * (1 - scale) * anchor));
                        dc.PushTransform(new ScaleTransform(right ? -scale : scale, scale));
                        switch (theme)
                        {
                            case ColorTheme.Forest: Forest(dc, right, animate, thumbnail); break;
                            case ColorTheme.Plum: Blossoms(dc, right, animate); break;
                            case ColorTheme.Light: Light(dc, right, animate, thumbnail); break;
                            case ColorTheme.Midnight: Stars(dc, right, animate, thumbnail); break;
                        }
                        dc.Pop();
                        dc.Pop();
                    }
                }
            }
            return BrushFor(drawing, width, Height);
        }

        private static void Snow(DrawingContext dc, double width, bool animate, Geometry flake, bool thumbnail)
        {
            var frost = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            var ice = Color.FromRgb(180, 218, 219);
            var clear = Color.FromArgb(0, ice.R, ice.G, ice.B);
            frost.GradientStops.Add(new GradientStop(ice, 0));
            frost.GradientStops.Add(new GradientStop(clear, .36));
            frost.GradientStops.Add(new GradientStop(clear, .64));
            frost.GradientStops.Add(new GradientStop(ice, 1));
            dc.DrawRectangle(frost, null, new Rect(0, 0, width, Height));

            var random = new Random(1225);
            var crystal = new Pen(Ink("#CBFFFFFF"), 3) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            var pale = Ink("#DDFFFFFF");
            var blue = Ink("#42548D98");
            for (int layer = 0; layer < 3; layer++)
            {
                var tile = new DrawingGroup();
                using (var snow = tile.Open())
                {
                    int count = (int)(width / (24 + layer * 12));
                    if (thumbnail) count /= 2;
                    for (int i = 0; i < count; i++)
                    {
                        double x = random.NextDouble() * width * .33;
                        if (i % 2 == 0) x = width - x;
                        double y = 12 + random.NextDouble() * (Height - 24);
                        double radius = 1 + layer * .65 + random.NextDouble();
                        if (thumbnail) radius *= 3;
                        if (layer > 0 && i % 7 == 0)
                        {
                            snow.PushTransform(new TranslateTransform(x, y));
                            snow.PushTransform(new ScaleTransform(radius / 8, radius / 8));
                            snow.DrawGeometry(null, crystal, flake);
                            snow.Pop();
                            snow.Pop();
                        }
                        else snow.DrawEllipse(i % 3 == 0 ? blue : pale, null, new Point(x, y), radius, radius);
                    }
                }
                tile.Freeze();
                // Slide two copies together so the field wraps without jumping or recomputing particles.
                var offset = new TranslateTransform();
                if (animate)
                {
                    offset.BeginAnimation(TranslateTransform.YProperty, Loop(0, Height, (50 - 12 * layer) / (thumbnail ? 5 : 1), false));
                    offset.BeginAnimation(TranslateTransform.XProperty, Loop(0, layer == 1 ? -14 : 10, 5 + layer));
                }
                dc.PushTransform(offset);
                dc.DrawDrawing(tile);
                dc.PushTransform(new TranslateTransform(0, -Height));
                dc.DrawDrawing(tile);
                dc.Pop();
                dc.Pop();
            }
        }

        private static void Forest(DrawingContext dc, bool right, bool animate, bool thumbnail)
        {
            if (!right)
            {
                dc.DrawEllipse(Ink("#F4DFAB"), null, new Point(156, 338), 46, 46);
                var glide = new TranslateTransform();
                if (animate)
                {
                    glide.BeginAnimation(TranslateTransform.XProperty, Loop(-34, 36, thumbnail ? 2.5 : 11));
                    glide.BeginAnimation(TranslateTransform.YProperty, Loop(4, -7, 4));
                }
                dc.PushTransform(glide);
                dc.DrawGeometry(null, new Pen(Ink("#8DAB8C"), thumbnail ? 7 : 2),
                    Geometry.Parse("M205,284 q9,-1 14,6 q3,-8 12,-11 M244,269 q6,-1 10,4 q3,-6 9,-7"));
                dc.Pop();
            }
            dc.DrawGeometry(Ink("#DBE7D2"), null, Geometry.Parse(right
                ? "M0,295 Q125,307 226,440 T430,570 H0Z" : "M0,342 C170,314 241,537 418,570 H0Z"));
            dc.DrawGeometry(Ink("#C3D7BF"), null, Geometry.Parse(right
                ? "M0,413 C153,346 252,559 373,570 H0Z" : "M0,396 C112,453 191,414 363,570 H0Z"));
            var fir = Geometry.Parse("M0,0 L-13,35 -7,32 -21,62 -13,58 -29,91 -3,84 -3,100 3,100 3,84 29,91 13,58 21,62 7,32 13,35Z");
            var trees = Ink("#94B59E");
            var sizes = right ? new[] { 1.25, 2.15, 1.38, .82, 1.04, .62 } : new[] { 1.98, 1.26, 1.66, .91, .57 };
            for (int i = 0; i < sizes.Length; i++)
            {
                dc.PushTransform(new TranslateTransform(12 + i * 44, 521 + i * 9 - sizes[i] * 100));
                dc.PushTransform(new ScaleTransform(sizes[i], sizes[i]));
                var sway = new SkewTransform(0, 0, 0, 100);
                double angle = thumbnail ? 4 : 1.3;
                if (animate) sway.BeginAnimation(SkewTransform.AngleXProperty,
                    Loop(-angle, angle, (thumbnail ? 1.4 : 3.8) + .17 * i, offset: .4 * i + (right ? 4 : 0)));
                dc.PushTransform(sway);
                dc.DrawGeometry(trees, null, fir);
                dc.Pop();
                dc.Pop();
                dc.Pop();
            }
            dc.DrawGeometry(Ink("#A8C6AE"), null, Geometry.Parse("M0,494 Q132,504 292,570 H0Z"));
        }

        private static void Petals(DrawingContext dc, bool right, double width, double scale, bool thumbnail)
        {
            // Fall in screen coordinates so petals on the inverted branch also drift down.
            var shape = Geometry.Parse("M-8,7 Q-11,-9 8,-7 Q11,8 -8,7Z");
            var pink = Ink("#BDE199C3");
            var plum = Ink("#A8C77BAD");
            for (int i = 0; i < 5; i++)
            {
                double x = (42 + i * 61) * scale;
                double duration = 17 + (3 * i + (right ? 2 : 0)) % 8;
                if (thumbnail) duration /= 4;
                double phase = (i * .61 + (right ? .36 : .07)) % 1;
                var fall = new TranslateTransform();
                fall.BeginAnimation(TranslateTransform.YProperty, Loop(-16, Height + 16, duration, false, duration * phase));
                fall.BeginAnimation(TranslateTransform.XProperty, Loop(-23 * scale, 23 * scale, 2.8 + .43 * i, offset: phase * 6));
                var flutter = new RotateTransform();
                flutter.BeginAnimation(RotateTransform.AngleProperty, Loop(-45, 80, 2 + i * .29, offset: phase * 5));
                double size = (.58 + .14 * (i % 3)) * scale;
                if (thumbnail) size *= 2.6;
                dc.PushTransform(new TranslateTransform(right ? width - x : x, 0));
                dc.PushTransform(fall);
                dc.PushTransform(flutter);
                dc.PushTransform(new ScaleTransform(size, size));
                dc.DrawGeometry(i % 3 == 1 ? plum : pink, null, shape);
                dc.Pop();
                dc.Pop();
                dc.Pop();
                dc.Pop();
            }
        }

        private static void Blossoms(DrawingContext dc, bool right, bool animate)
        {
            if (right) dc.PushTransform(new ScaleTransform(1, -1, 0, 300));
            var wood = Ink("#BA91B4");
            dc.DrawGeometry(wood, null, Geometry.Parse(
                "M0,513 Q57,474 88,413 Q104,382 156,363 L230,295 L160,368 Q111,390 96,418 Q66,485 0,531Z " +
                "M66,454 Q65,402 32,367 Q68,398 73,445Z M112,390 Q122,340 104,315 Q128,338 119,390Z " +
                "M144,369 Q213,378 266,353 Q213,382 143,374Z M197,327 L248,311 195,331Z"));
            var petal = Geometry.Parse("M0,0 C-14,-6 -11,-24 0,-20 C11,-24 14,-6 0,0Z");
            var pink = Ink("#E8B5D3");
            var plum = Ink("#D394BD");
            var heart = Ink("#FFEDC7");
            var blooms = new[] { new Point(43, 382), new Point(68, 441), new Point(116, 355),
                new Point(106, 315), new Point(150, 368), new Point(192, 329), new Point(231, 295),
                new Point(217, 370), new Point(261, 355), new Point(248, 311) };
            for (int i = 0; i < blooms.Length; i++)
            {
                double size = i % 3 == 1 ? 1.16 : i % 3 == 2 ? .84 : .54;
                dc.PushTransform(new TranslateTransform(blooms[i].X, blooms[i].Y));
                dc.PushTransform(new ScaleTransform(size, size));
                for (int j = 0; j < 5; j++)
                {
                    dc.PushTransform(new RotateTransform(72 * j + i * 19));
                    dc.DrawGeometry(i % 3 == 1 ? pink : plum, null, petal);
                    dc.DrawEllipse(heart, null, new Point(0, -7), 1.4, 1.4);
                    dc.Pop();
                }
                dc.DrawEllipse(heart, null, new Point(), 4, 4);
                dc.Pop();
                dc.Pop();
            }
            if (!animate) dc.DrawGeometry(pink, null, Geometry.Parse(
                "M179,433 Q174,412 194,413 Q197,427 179,433 M287,417 Q304,413 310,433 Q291,435 287,417 M86,250 Q67,253 65,234 Q82,232 86,250"));
            if (right) dc.Pop();
        }

        private static void Light(DrawingContext dc, bool right, bool animate, bool thumbnail)
        {
            if (right) dc.PushTransform(new ScaleTransform(1, -1, 0, Height / 2));
            var spectrum = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(.7, 1) };
            spectrum.GradientStops.Add(new GradientStop(Color.FromRgb(192, 226, 255), 0));
            spectrum.GradientStops.Add(new GradientStop(Color.FromRgb(216, 208, 255), .56));
            spectrum.GradientStops.Add(new GradientStop(Color.FromArgb(0, 239, 209, 250), 1));
            var wave = new SkewTransform();
            if (animate) wave.BeginAnimation(SkewTransform.AngleYProperty, Loop(-3, 3, thumbnail ? 2 : 7, offset: right ? 5 : 0));
            dc.PushTransform(wave);
            dc.DrawGeometry(spectrum, null, Geometry.Parse("M0,158 C139,167 158,541 378,570 C152,551 171,317 0,335Z"));
            dc.Pop();
            var ripple = new TranslateTransform();
            double amplitude = thumbnail ? 30 : 10;
            if (animate) ripple.BeginAnimation(TranslateTransform.YProperty, Loop(amplitude, -amplitude, thumbnail ? 1.8 : 6, offset: right ? 3 : 0));
            dc.PushTransform(ripple);
            dc.DrawGeometry(spectrum, null, Geometry.Parse("M0,420 C127,503 231,200 366,350 C235,237 110,557 0,542Z"));
            dc.Pop();
            var lines = new Pen(new LinearGradientBrush(Color.FromArgb(130, 174, 189, 243),
                Color.FromArgb(0, 174, 189, 243), 0), 1.2);
            var ray = Geometry.Parse("M0,212 C159,218 158,528 399,558");
            for (int i = 0; i < 10; i++)
            {
                dc.PushTransform(new RotateTransform(-i * 1.5, 0, 212));
                dc.DrawGeometry(null, lines, ray);
                dc.Pop();
            }
            if (right) dc.Pop();
        }

        private static void Stars(DrawingContext dc, bool right, bool animate, bool thumbnail)
        {
            var random = new Random(right ? 42 : 51);
            var dust = Ink("#8598BFDF");
            var bright = Ink("#BDE5FF");
            for (int i = 0; i < 64; i++)
            {
                var point = new Point(random.NextDouble() * 378, random.NextDouble() * Height);
                double radius = .5 + random.NextDouble() * 1.1;
                if (thumbnail) radius *= 3.5;
                var star = dust;
                if (animate && i % 4 == 0)
                {
                    star = bright.Clone();
                    star.BeginAnimation(Brush.OpacityProperty, Loop(.18, .86, 1.6 + i % 7 * .29,
                        offset: i * .37 + (right ? 2 : 0)));
                }
                dc.DrawEllipse(star, null, point, radius, radius);
            }
            if (!right) dc.DrawGeometry(Ink("#FFE4AC"), null, Geometry.Parse(
                "M135,99 A39,39 0 1 0 169,159 A44,44 0 0 1 135,99Z"));
            var points = right
                ? new[] { new Point(64, 164), new Point(125, 196), new Point(169, 180), new Point(204, 213),
                    new Point(271, 243), new Point(250, 299), new Point(183, 270), new Point(204, 213) }
                : new[] { new Point(80, 391), new Point(119, 449), new Point(185, 396), new Point(225, 426), new Point(279, 344) };
            var line = new Pen(Ink("#597DB4E0"), thumbnail ? 5 : 1.3);
            var spark = Geometry.Parse("M0,-10 Q1,-1 8,0 Q1,1 0,10 Q-1,1 -8,0 Q-1,-1 0,-10Z");
            for (int i = 0; i < points.Length; i++)
            {
                if (i > 0) dc.DrawLine(line, points[i - 1], points[i]);
                dc.PushTransform(new TranslateTransform(points[i].X, points[i].Y));
                if (thumbnail) dc.PushTransform(new ScaleTransform(2.4, 2.4));
                if (i % 3 == 1)
                {
                    var glint = bright.Clone();
                    if (animate) glint.BeginAnimation(Brush.OpacityProperty,
                        Loop(.38, 1, (thumbnail ? .7 : 2.2) + i * .22, offset: i + (right ? 3 : 0)));
                    dc.DrawGeometry(glint, null, spark);
                }
                else dc.DrawEllipse(bright, null, new Point(), 2.6, 2.6);
                if (thumbnail) dc.Pop();
                dc.Pop();
            }
        }
    }
}
