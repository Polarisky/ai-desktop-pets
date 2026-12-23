using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace AiDesktopPets
{
    public enum EyeExpression
    {
        Normal,
        Blink,
        Happy,      // ^ ^
        Sleep,      // - -
        Focused,    // working sharp eyes with glint
        Alert       // wide startled eyes
    }

    public enum PetPose
    {
        Stand,
        WalkA,
        WalkB,
        Loaf,       // tucked-in sleeping/resting loaf
        WorkA,      // leaning forward typing frame 1
        WorkB,      // leaning forward typing frame 2
        Jump,       // airborne legs stretched
        Dangle      // dragged by mouse
    }

    /// <summary>
    /// Crisp blocky pixel art renderer inspired by minimalist obsidian-stage pixel mascots.
    /// Draws every logical pixel aligned cleanly with subtle horizontal brick shading and 2.5D rim light.
    /// </summary>
    public static class PixelArt
    {
        // --- Gemini Purple Cat Palette ---
        private static readonly Color CatMain       = Color.FromRgb(158, 142, 232); // #9E8EE8 lavender
        private static readonly Color CatHighlight  = Color.FromRgb(186, 174, 246); // #BAAEF6 top rim
        private static readonly Color CatRowShade   = Color.FromRgb(144, 128, 220); // #9080DC subtle brick line
        private static readonly Color CatShadow     = Color.FromRgb(126, 108, 206); // #7E6CCE tail tip / under
        private static readonly Color CatPaw        = Color.FromRgb(196, 186, 248); // #C4BAF8 bright paw tips
        private static readonly Color CatEye        = Color.FromRgb(28, 24, 42);    // #1C182A deep obsidian eye
        private static readonly Color CatEyeGlint   = Color.FromRgb(230, 215, 255); // working sparkle
        private static readonly Color CatBlush      = Color.FromRgb(238, 152, 212); // soft pink blush

        // --- GPT White Dragon Palette ---
        private static readonly Color DragonMain      = Color.FromRgb(242, 245, 252); // #F2F5FC crisp silver-white
        private static readonly Color DragonHighlight = Color.FromRgb(255, 255, 255); // #FFFFFF bright top edge
        private static readonly Color DragonRowShade  = Color.FromRgb(220, 226, 240); // #DCE2F0 subtle row bevel
        private static readonly Color DragonHorn      = Color.FromRgb(166, 178, 216); // #A6B2D8 silver-lavender horn
        private static readonly Color DragonHornTip   = Color.FromRgb(136, 150, 196); // #8896C4 horn tip
        private static readonly Color DragonFin       = Color.FromRgb(204, 214, 236); // #CCD6EC cheek whiskers/fins
        private static readonly Color DragonPaw       = Color.FromRgb(208, 216, 234); // #D0D8EA paw base
        private static readonly Color DragonEye       = Color.FromRgb(28, 34, 52);    // #1C2234 deep slate eye
        private static readonly Color DragonEyeGlint  = Color.FromRgb(255, 226, 138); // golden working glint
        private static readonly Color DragonBlush     = Color.FromRgb(255, 178, 168); // warm blush
        private static readonly Color FlameCore       = Color.FromRgb(255, 236, 130); // #FFEC82 bright yellow-gold
        private static readonly Color FlameMid        = Color.FromRgb(255, 168, 66);  // #FFA842 warm orange
        private static readonly Color FlameTip        = Color.FromRgb(255, 108, 64);  // #FF6C40 ember tip

        // --- Claude Orange Crab Palette (Warm Terracotta-Coral Pixel Mascot) ---
        private static readonly Color CrabMain        = Color.FromRgb(234, 122, 84);  // #EA7A54 signature warm coral
        private static readonly Color CrabHighlight   = Color.FromRgb(248, 164, 126); // #FAA47E sunlit shell rim
        private static readonly Color CrabRowShade    = Color.FromRgb(208, 98, 64);   // #D06240 brick shade
        private static readonly Color CrabShadow      = Color.FromRgb(176, 74, 46);   // #B04A2E deep coral pincer/under
        private static readonly Color CrabClawTip     = Color.FromRgb(255, 190, 146); // #FFBE92 bright pincer glint
        private static readonly Color CrabEye         = Color.FromRgb(38, 22, 22);    // #261616 dark obsidian eye
        private static readonly Color CrabEyeGlint    = Color.FromRgb(255, 232, 162); // warm golden working glint
        private static readonly Color CrabBlush       = Color.FromRgb(255, 166, 186); // rosy cheek blush

        // --- DeepSeek Blue Whale Palette (Deep Ocean-Sapphire Pixel Mascot) ---
        private static readonly Color WhaleMain       = Color.FromRgb(64, 126, 232);  // #407EE8 DeepSeek ocean blue
        private static readonly Color WhaleHighlight  = Color.FromRgb(112, 168, 255); // #70A8FF bright ocean crest
        private static readonly Color WhaleRowShade   = Color.FromRgb(48, 100, 202);  // #3064CA layered brick line
        private static readonly Color WhaleShadow     = Color.FromRgb(34, 74, 162);   // #224AA2 deep fluke & shade
        private static readonly Color WhaleBelly      = Color.FromRgb(214, 236, 255); // #D6ECFF soft pale-ice belly
        private static readonly Color WhaleFin        = Color.FromRgb(90, 148, 246);  // #5A94F6 side flipper
        private static readonly Color WhaleEye        = Color.FromRgb(18, 28, 52);    // #121C34 deep navy eye
        private static readonly Color WhaleEyeGlint   = Color.FromRgb(154, 242, 255); // sparkling cyan glint
        private static readonly Color WhaleBlush      = Color.FromRgb(255, 162, 198); // rosy cheek blush
        private static readonly Color SpoutBright     = Color.FromRgb(220, 250, 255); // water spout mist
        private static readonly Color SpoutCyan       = Color.FromRgb(118, 228, 255); // water spout core

        // --- Mini Laptop / Keyboard Prop Palette ---
        private static readonly Color LaptopShell  = Color.FromRgb(66, 72, 94);
        private static readonly Color LaptopScreen = Color.FromRgb(118, 228, 255);
        private static readonly Color LaptopScreenGold = Color.FromRgb(255, 214, 112);
        private static readonly Color LaptopKeys   = Color.FromRgb(180, 188, 210);

        private static readonly Dictionary<uint, SolidColorBrush> BrushCache = new Dictionary<uint, SolidColorBrush>();
        private static readonly Dictionary<ulong, Pen> PenCache = new Dictionary<ulong, Pen>();
        private static readonly Dictionary<uint, RadialGradientBrush> RadialCache = new Dictionary<uint, RadialGradientBrush>();
        private static readonly Dictionary<uint, LinearGradientBrush> BeamCache = new Dictionary<uint, LinearGradientBrush>();
        private static readonly StreamGeometry UnitSpotlightGeo = CreateUnitSpotlightGeometry();

        private static StreamGeometry CreateUnitSpotlightGeometry()
        {
            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(-0.48, -1.0), true, true);
                ctx.LineTo(new Point(0.48, -1.0), true, false);
                ctx.LineTo(new Point(0.92, 0.0), true, false);
                ctx.LineTo(new Point(-0.92, 0.0), true, false);
            }
            geo.Freeze();
            return geo;
        }

        public static SolidColorBrush GetBrush(Color c)
        {
            // Quantize translucent alpha into 16 steps so cache stays tiny (<150 entries forever)
            byte a = (c.A >= 250) ? (byte)255 : (byte)(c.A & 0xF0);
            uint key = ((uint)a << 24) | ((uint)c.R << 16) | ((uint)c.G << 8) | c.B;
            SolidColorBrush b;
            if (!BrushCache.TryGetValue(key, out b))
            {
                if (BrushCache.Count > 512) BrushCache.Clear();
                b = new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B));
                b.Freeze();
                BrushCache[key] = b;
            }
            return b;
        }

        public static Pen GetPen(Color c, double thickness)
        {
            byte a = (c.A >= 250) ? (byte)255 : (byte)(c.A & 0xF0);
            uint cKey = ((uint)a << 24) | ((uint)c.R << 16) | ((uint)c.G << 8) | c.B;
            uint tKey = (uint)Math.Max(1, Math.Round(thickness * 10.0));
            ulong key = ((ulong)tKey << 32) | cKey;
            Pen p;
            if (!PenCache.TryGetValue(key, out p))
            {
                if (PenCache.Count > 256) PenCache.Clear();
                p = new Pen(GetBrush(Color.FromArgb(a, c.R, c.G, c.B)), tKey / 10.0);
                p.Freeze();
                PenCache[key] = p;
            }
            return p;
        }

        private static RadialGradientBrush GetAuraRadialBrush(Color glowColor)
        {
            uint key = ((uint)glowColor.R << 16) | ((uint)glowColor.G << 8) | glowColor.B;
            RadialGradientBrush b;
            if (!RadialCache.TryGetValue(key, out b))
            {
                b = new RadialGradientBrush(
                    Color.FromArgb(115, glowColor.R, glowColor.G, glowColor.B),
                    Color.FromArgb(0, glowColor.R, glowColor.G, glowColor.B));
                b.Freeze();
                RadialCache[key] = b;
            }
            return b;
        }

        private static LinearGradientBrush GetBeamLinearBrush(Color glowColor)
        {
            uint key = ((uint)glowColor.R << 16) | ((uint)glowColor.G << 8) | glowColor.B;
            LinearGradientBrush b;
            if (!BeamCache.TryGetValue(key, out b))
            {
                b = new LinearGradientBrush(
                    Color.FromArgb(0, glowColor.R, glowColor.G, glowColor.B),
                    Color.FromArgb(46, glowColor.R, glowColor.G, glowColor.B),
                    new Point(0.5, 0),
                    new Point(0.5, 1));
                b.Freeze();
                BeamCache[key] = b;
            }
            return b;
        }

        private static void DrawPx(DrawingContext dc, double originX, double originY, int px, int py, double scale, bool flipX, int spriteW, Color c, double opacity = 1.0)
        {
            int x = flipX ? (spriteW - 1 - px) : px;
            double rx = Math.Round(originX + x * scale);
            double ry = Math.Round(originY + py * scale);
            double rw = Math.Ceiling(scale);
            double rh = Math.Ceiling(scale);
            Color finalColor = opacity < 0.999
                ? Color.FromArgb((byte)(c.A * opacity), c.R, c.G, c.B)
                : c;
            dc.DrawRectangle(GetBrush(finalColor), null, new Rect(rx, ry, rw, rh));
        }

        private static void DrawHorizontalBlock(DrawingContext dc, double originX, double originY, int startX, int y, int width, double scale, bool flipX, int spriteW, Color main, Color rowShade, double opacity = 1.0)
        {
            int xLeft = flipX ? (spriteW - (startX + width)) : startX;
            double rx = Math.Round(originX + xLeft * scale);
            double ry = Math.Round(originY + y * scale);
            double rw = Math.Ceiling(width * scale);
            double rh = Math.Ceiling(scale) + 0.4; // tiny vertical bleed prevents subpixel cracks when tilting during dance!

            Color finalMain = opacity < 0.999
                ? Color.FromArgb((byte)(main.A * opacity), main.R, main.G, main.B)
                : main;
            dc.DrawRectangle(GetBrush(finalMain), null, new Rect(rx, ry, rw, rh));

            // Subtle bottom scanline/brick edge (1/5 pixel height) that recreates the iconic layered pixel texture
            if (scale >= 3.0)
            {
                double sy = Math.Round(originY + (y + 1) * scale - Math.Max(1.0, scale * 0.18));
                double sh = Math.Max(1.0, Math.Round(scale * 0.18));
                Color sc = Color.FromArgb((byte)(rowShade.A * opacity * 0.55), rowShade.R, rowShade.G, rowShade.B);
                dc.DrawRectangle(GetBrush(sc), null, new Rect(rx, sy, rw, sh));
            }
        }

        /// <summary>
        /// Draws the Gemini Purple Cat (16 logical px wide x 11 logical px tall, body anchored at cols 1..12, rows 2..8).
        /// </summary>
        public static void DrawPurpleCat(
            DrawingContext dc,
            double originX,
            double originY,
            double scale,
            bool facingRight,
            PetPose pose,
            EyeExpression eyes,
            double animTime,
            bool showBlush,
            bool showRainbowCape,
            double opacity = 1.0)
        {
            const int W = 16;
            // Base sprite has tail on right (cols 13..15) => faces LEFT when flipX=false, faces RIGHT when flipX=true!
            bool flipX = facingRight;
            int bodyYShift = (pose == PetPose.Loaf) ? 2 : 0;

            // Optional Rainbow Aurora Cape fluttering behind the back (tail side, cols 13..15) when stacked!
            if (showRainbowCape)
            {
                Color[] aurora =
                {
                    Color.FromRgb(186, 130, 255),
                    Color.FromRgb(110, 212, 255),
                    Color.FromRgb(138, 245, 190),
                    Color.FromRgb(255, 224, 122),
                    Color.FromRgb(255, 148, 194)
                };
                int wave = (int)Math.Floor(animTime * 8.0);
                for (int r = 0; r < 5; r++)
                {
                    int sway = ((wave + r) % 2 == 0) ? 0 : 1;
                    Color cc = aurora[(r + (wave / 2)) % aurora.Length];
                    DrawPx(dc, originX, originY, 13 + sway, 3 + r + bodyYShift, scale, flipX, W, cc, opacity * 0.88);
                    if (r >= 2)
                    {
                        DrawPx(dc, originX, originY, 14 + sway, 3 + r + bodyYShift, scale, flipX, W, cc, opacity * 0.68);
                    }
                }
            }

            // Ears (2-step crisp pointy ears: tip 1px, base 2px)
            int earJitter = (pose == PetPose.WorkA || pose == PetPose.WorkB) && ((int)(animTime * 10) % 4 == 0) ? 0 : 0;
            DrawPx(dc, originX, originY, 1, 0 + bodyYShift + earJitter, scale, flipX, W, CatHighlight, opacity);
            DrawPx(dc, originX, originY, 12, 0 + bodyYShift, scale, flipX, W, CatHighlight, opacity);

            DrawPx(dc, originX, originY, 1, 1 + bodyYShift, scale, flipX, W, CatMain, opacity);
            DrawPx(dc, originX, originY, 2, 1 + bodyYShift, scale, flipX, W, CatHighlight, opacity);
            DrawPx(dc, originX, originY, 11, 1 + bodyYShift, scale, flipX, W, CatHighlight, opacity);
            DrawPx(dc, originX, originY, 12, 1 + bodyYShift, scale, flipX, W, CatMain, opacity);

            // Main rectangular body (12px wide x 7px tall, rows 2..8)
            for (int row = 2; row <= 8; row++)
            {
                Color rowColor = (row == 2) ? CatHighlight : CatMain;
                if (row == 8) rowColor = CatRowShade;
                DrawHorizontalBlock(dc, originX, originY, 1, row + bodyYShift, 12, scale, flipX, W, rowColor, CatShadow, opacity);
            }

            // Subtle 2.5D top-left rim light on forehead
            DrawHorizontalBlock(dc, originX, originY, 3, 2 + bodyYShift, 8, scale, flipX, W, CatHighlight, CatMain, opacity * 0.55);

            // Tail (right side cols 13..14, L-shaped pointing upward, animates smoothly)
            int tailWag = 0;
            if (pose == PetPose.WorkA || pose == PetPose.WorkB)
                tailWag = ((int)(animTime * 10) % 2 == 0) ? 1 : 0;
            else if (pose == PetPose.WalkA || pose == PetPose.WalkB)
                tailWag = (pose == PetPose.WalkA) ? 1 : 0;
            else if (pose != PetPose.Loaf)
                tailWag = (Math.Sin(animTime * 2.4) > 0.55) ? 1 : 0;

            int ty = bodyYShift;
            if (pose == PetPose.Loaf)
            {
                // Curled neatly alongside body
                DrawPx(dc, originX, originY, 13, 7 + ty, scale, flipX, W, CatMain, opacity);
                DrawPx(dc, originX, originY, 14, 7 + ty, scale, flipX, W, CatShadow, opacity);
                DrawPx(dc, originX, originY, 14, 6 + ty, scale, flipX, W, CatShadow, opacity);
            }
            else
            {
                DrawPx(dc, originX, originY, 13, 7 + ty, scale, flipX, W, CatMain, opacity);
                DrawPx(dc, originX, originY, 14, 7 + ty, scale, flipX, W, CatMain, opacity);
                DrawPx(dc, originX, originY, 14 + tailWag, 6 + ty, scale, flipX, W, CatMain, opacity);
                DrawPx(dc, originX, originY, 14 + tailWag, 5 + ty, scale, flipX, W, CatShadow, opacity);
                if (pose == PetPose.WorkA || pose == PetPose.WorkB || pose == PetPose.Jump)
                {
                    DrawPx(dc, originX, originY, 14 + tailWag, 4 + ty, scale, flipX, W, CatHighlight, opacity);
                }
            }

            // Eyes (cols 3 and 10, rows 4..5)
            DrawEyes(dc, originX, originY, 3, 10, 4 + bodyYShift, scale, flipX, W, eyes, CatEye, CatEyeGlint, opacity);

            // Blush when patted / happy
            if (showBlush)
            {
                DrawPx(dc, originX, originY, 2, 6 + bodyYShift, scale, flipX, W, CatBlush, opacity * 0.85);
                DrawPx(dc, originX, originY, 11, 6 + bodyYShift, scale, flipX, W, CatBlush, opacity * 0.85);
            }

            // Four stubby legs (cols 2, 4, 9, 11, rows 9..10) — hidden in Loaf mode
            if (pose != PetPose.Loaf)
            {
                DrawLegs(dc, originX, originY, scale, flipX, W, pose, CatMain, CatPaw, opacity);
            }
        }

        /// <summary>
        /// Draws the GPT White Dragon (16 logical px wide x 11 logical px tall, matching the purple cat's proportions).
        /// Features twin silver-lavender dragon horns, side cheek fins/whiskers, crisp white body, and flickering golden flame tail!
        /// </summary>
        public static void DrawWhiteDragon(
            DrawingContext dc,
            double originX,
            double originY,
            double scale,
            bool facingRight,
            PetPose pose,
            EyeExpression eyes,
            double animTime,
            bool showBlush,
            bool flameBoost,
            bool showRainbowCape,
            double opacity = 1.0)
        {
            const int W = 16;
            // Base sprite has tail on right (cols 13..15) => faces LEFT when flipX=false, faces RIGHT when flipX=true!
            bool flipX = facingRight;
            int bodyYShift = (pose == PetPose.Loaf) ? 2 : 0;

            // Optional Rainbow Aurora Cape fluttering behind the back (tail side, cols 13..15) when stacked
            if (showRainbowCape)
            {
                Color[] aurora =
                {
                    Color.FromRgb(255, 224, 120),
                    Color.FromRgb(255, 166, 110),
                    Color.FromRgb(186, 138, 255),
                    Color.FromRgb(118, 220, 255),
                    Color.FromRgb(150, 248, 200)
                };
                int wave = (int)Math.Floor(animTime * 8.0);
                for (int r = 0; r < 5; r++)
                {
                    int sway = ((wave + r) % 2 == 0) ? 0 : 1;
                    Color cc = aurora[(r + (wave / 2)) % aurora.Length];
                    DrawPx(dc, originX, originY, 13 + sway, 3 + r + bodyYShift, scale, flipX, W, cc, opacity * 0.88);
                    if (r >= 2)
                    {
                        DrawPx(dc, originX, originY, 14 + sway, 3 + r + bodyYShift, scale, flipX, W, cc, opacity * 0.68);
                    }
                }
            }

            // Twin outward-flared dragon horns + inner white ear nubs (rows 0..1)
            // Left horn: (0,0) tip -> (1,1) base -> (2,1) white ear nub
            DrawPx(dc, originX, originY, 0, 0 + bodyYShift, scale, flipX, W, DragonHornTip, opacity);
            DrawPx(dc, originX, originY, 1, 1 + bodyYShift, scale, flipX, W, DragonHorn, opacity);
            DrawPx(dc, originX, originY, 2, 1 + bodyYShift, scale, flipX, W, DragonHighlight, opacity);

            // Right horn: (13,0) tip -> (12,1) base -> (11,1) white ear nub
            DrawPx(dc, originX, originY, 13, 0 + bodyYShift, scale, flipX, W, DragonHornTip, opacity);
            DrawPx(dc, originX, originY, 12, 1 + bodyYShift, scale, flipX, W, DragonHorn, opacity);
            DrawPx(dc, originX, originY, 11, 1 + bodyYShift, scale, flipX, W, DragonHighlight, opacity);

            // Cute side dragon cheek fins / whiskers (cols 0 and 13 at rows 3..4)
            int finBob = (pose == PetPose.WorkA || pose == PetPose.Jump) ? -1 : 0;
            DrawPx(dc, originX, originY, 0, 3 + bodyYShift + finBob, scale, flipX, W, DragonFin, opacity);
            DrawPx(dc, originX, originY, 0, 4 + bodyYShift, scale, flipX, W, DragonRowShade, opacity);
            DrawPx(dc, originX, originY, 13, 3 + bodyYShift + finBob, scale, flipX, W, DragonFin, opacity);
            DrawPx(dc, originX, originY, 13, 4 + bodyYShift, scale, flipX, W, DragonRowShade, opacity);

            // Main rectangular silver-white body (12px wide x 7px tall, cols 1..12, rows 2..8)
            for (int row = 2; row <= 8; row++)
            {
                Color rowColor = (row == 2) ? DragonHighlight : DragonMain;
                if (row == 8) rowColor = DragonRowShade;
                DrawHorizontalBlock(dc, originX, originY, 1, row + bodyYShift, 12, scale, flipX, W, rowColor, DragonRowShade, opacity);
            }

            // Tail with warm flickering flame tip (cols 13..15)
            int flicker = (int)Math.Floor(animTime * (flameBoost ? 14.0 : 6.0));
            int ty = bodyYShift;
            if (pose == PetPose.Loaf)
            {
                DrawPx(dc, originX, originY, 13, 7 + ty, scale, flipX, W, DragonRowShade, opacity);
                DrawPx(dc, originX, originY, 14, 7 + ty, scale, flipX, W, FlameMid, opacity * 0.75);
                if (flicker % 2 == 0)
                {
                    DrawPx(dc, originX, originY, 14, 6 + ty, scale, flipX, W, FlameCore, opacity * 0.65);
                }
            }
            else
            {
                int wagY = (pose == PetPose.WorkA || pose == PetPose.WalkA) ? -1 : 0;
                DrawPx(dc, originX, originY, 13, 7 + ty, scale, flipX, W, DragonMain, opacity);
                DrawPx(dc, originX, originY, 14, 7 + ty + wagY, scale, flipX, W, DragonRowShade, opacity);
                // Warm glowing dragon flame tip!
                DrawPx(dc, originX, originY, 15, 6 + ty + wagY, scale, flipX, W, FlameCore, opacity);
                DrawPx(dc, originX, originY, 15, 5 + ty + wagY, scale, flipX, W, (flicker % 2 == 0) ? FlameMid : FlameCore, opacity);
                if (flameBoost || flicker % 3 == 0)
                {
                    int flameTopX = (flicker % 2 == 0) ? 15 : 14;
                    DrawPx(dc, originX, originY, flameTopX, 4 + ty + wagY, scale, flipX, W, FlameTip, opacity * 0.9);
                }
                if (flameBoost)
                {
                    // Extra roaring pixel ember when Codex is working hard!
                    DrawPx(dc, originX, originY, 14, 6 + ty + wagY, scale, flipX, W, FlameMid, opacity * 0.95);
                    if (flicker % 2 == 1)
                    {
                        DrawPx(dc, originX, originY, 15, 3 + ty + wagY, scale, flipX, W, FlameCore, opacity * 0.8);
                    }
                }
            }

            // Eyes (cols 3 and 10, rows 4..5)
            DrawEyes(dc, originX, originY, 3, 10, 4 + bodyYShift, scale, flipX, W, eyes, DragonEye, DragonEyeGlint, opacity);

            // Blush
            if (showBlush)
            {
                DrawPx(dc, originX, originY, 2, 6 + bodyYShift, scale, flipX, W, DragonBlush, opacity * 0.85);
                DrawPx(dc, originX, originY, 11, 6 + bodyYShift, scale, flipX, W, DragonBlush, opacity * 0.85);
            }

            // Four stubby legs (hidden in Loaf mode)
            if (pose != PetPose.Loaf)
            {
                DrawLegs(dc, originX, originY, scale, flipX, W, pose, DragonMain, DragonPaw, opacity);
            }
        }

        /// <summary>
        /// Draws the Claude Orange Crab (16 logical px wide x 11 logical px tall, body anchored at cols 1..12, rows 2..8
        /// so all accessories, helmets, and synergy theatre props align pixel-perfectly!).
        /// Features twin raised animated snipping pincers and cute scuttling crab legs!
        /// </summary>
        public static void DrawOrangeCrab(
            DrawingContext dc,
            double originX,
            double originY,
            double scale,
            bool facingRight,
            PetPose pose,
            EyeExpression eyes,
            double animTime,
            bool showBlush,
            bool showRainbowCape,
            double opacity = 1.0)
        {
            const int W = 16;
            bool flipX = facingRight;
            int bodyYShift = (pose == PetPose.Loaf) ? 2 : 0;

            // Optional Rainbow Aurora Cape fluttering behind when stacked
            if (showRainbowCape)
            {
                Color[] aurora =
                {
                    Color.FromRgb(255, 152, 118),
                    Color.FromRgb(255, 214, 126),
                    Color.FromRgb(138, 245, 190),
                    Color.FromRgb(110, 212, 255),
                    Color.FromRgb(198, 146, 255)
                };
                int wave = (int)Math.Floor(animTime * 8.0);
                for (int r = 0; r < 5; r++)
                {
                    int sway = ((wave + r) % 2 == 0) ? 0 : 1;
                    Color cc = aurora[(r + (wave / 2)) % aurora.Length];
                    DrawPx(dc, originX, originY, 13 + sway, 3 + r + bodyYShift, scale, flipX, W, cc, opacity * 0.88);
                }
            }

            // Cute crab top shell nubs / mini antennae crests (cols 2 & 11, row 1 — leaves center clear for crown/bow/sprout!)
            DrawPx(dc, originX, originY, 2, 1 + bodyYShift, scale, flipX, W, CrabHighlight, opacity);
            DrawPx(dc, originX, originY, 11, 1 + bodyYShift, scale, flipX, W, CrabHighlight, opacity);
            DrawPx(dc, originX, originY, 3, 1 + bodyYShift, scale, flipX, W, CrabMain, opacity);
            DrawPx(dc, originX, originY, 10, 1 + bodyYShift, scale, flipX, W, CrabMain, opacity);

            // Main rounded-blocky terracotta crab carapace (12px wide x 7px tall, cols 1..12, rows 2..8)
            for (int row = 2; row <= 8; row++)
            {
                Color rowColor = (row == 2) ? CrabHighlight : CrabMain;
                if (row == 8) rowColor = CrabRowShade;
                DrawHorizontalBlock(dc, originX, originY, 1, row + bodyYShift, 12, scale, flipX, W, rowColor, CrabShadow, opacity);
            }
            // Top rim highlight sheen
            DrawHorizontalBlock(dc, originX, originY, 3, 2 + bodyYShift, 8, scale, flipX, W, CrabHighlight, CrabMain, opacity * 0.6);

            // Snapping Pixel Pincer Claws on BOTH sides (col 0 on front flank; cols 13..15 on rear flank)!
            bool fastSnip = (pose == PetPose.WorkA || pose == PetPose.WorkB || pose == PetPose.Jump);
            bool snipOpen = fastSnip
                ? (((int)Math.Floor(animTime * 11.0)) % 2 == 0)
                : (Math.Sin(animTime * 2.8) > 0.35);

            if (pose == PetPose.Loaf)
            {
                // Claws tucked cozily beside carapace while sleeping
                DrawPx(dc, originX, originY, 0, 6 + bodyYShift, scale, flipX, W, CrabRowShade, opacity);
                DrawPx(dc, originX, originY, 0, 7 + bodyYShift, scale, flipX, W, CrabShadow, opacity);
                DrawPx(dc, originX, originY, 13, 6 + bodyYShift, scale, flipX, W, CrabRowShade, opacity);
                DrawPx(dc, originX, originY, 13, 7 + bodyYShift, scale, flipX, W, CrabShadow, opacity);
            }
            else
            {
                int lift = (pose == PetPose.WorkA || pose == PetPose.Jump) ? -1 : 0;

                // Front raised claw (col 0, rows 2..5)
                DrawPx(dc, originX, originY, 0, 5 + bodyYShift + lift, scale, flipX, W, CrabShadow, opacity);
                DrawPx(dc, originX, originY, 0, 4 + bodyYShift + lift, scale, flipX, W, CrabMain, opacity);
                DrawPx(dc, originX, originY, 0, 3 + bodyYShift + lift, scale, flipX, W, CrabClawTip, opacity);
                if (snipOpen)
                {
                    DrawPx(dc, originX, originY, 0, 1 + bodyYShift + lift, scale, flipX, W, CrabHighlight, opacity);
                }
                else
                {
                    DrawPx(dc, originX, originY, 0, 2 + bodyYShift + lift, scale, flipX, W, CrabHighlight, opacity);
                }

                // Rear raised pincer claw (cols 13..15, classic wide C-pincer!)
                DrawPx(dc, originX, originY, 13, 5 + bodyYShift + lift, scale, flipX, W, CrabShadow, opacity);
                DrawPx(dc, originX, originY, 14, 5 + bodyYShift + lift, scale, flipX, W, CrabMain, opacity);
                DrawPx(dc, originX, originY, 14, 4 + bodyYShift + lift, scale, flipX, W, CrabMain, opacity);
                DrawPx(dc, originX, originY, 15, 4 + bodyYShift + lift, scale, flipX, W, CrabClawTip, opacity);
                if (snipOpen)
                {
                    // Open snapping pincer V-shape!
                    DrawPx(dc, originX, originY, 14, 2 + bodyYShift + lift, scale, flipX, W, CrabHighlight, opacity);
                    DrawPx(dc, originX, originY, 15, 3 + bodyYShift + lift, scale, flipX, W, CrabHighlight, opacity);
                }
                else
                {
                    // Closed crisp claw!
                    DrawPx(dc, originX, originY, 14, 3 + bodyYShift + lift, scale, flipX, W, CrabHighlight, opacity);
                    DrawPx(dc, originX, originY, 15, 3 + bodyYShift + lift, scale, flipX, W, CrabClawTip, opacity);
                }
            }

            // Eyes (cols 3 and 10, rows 4..5)
            DrawEyes(dc, originX, originY, 3, 10, 4 + bodyYShift, scale, flipX, W, eyes, CrabEye, CrabEyeGlint, opacity);

            // Blush
            if (showBlush)
            {
                DrawPx(dc, originX, originY, 2, 6 + bodyYShift, scale, flipX, W, CrabBlush, opacity * 0.85);
                DrawPx(dc, originX, originY, 11, 6 + bodyYShift, scale, flipX, W, CrabBlush, opacity * 0.85);
            }

            // Scuttling stubby crab legs (hidden in Loaf mode)
            if (pose != PetPose.Loaf)
            {
                DrawLegs(dc, originX, originY, scale, flipX, W, pose, CrabRowShade, CrabShadow, opacity);
            }
        }

        /// <summary>
        /// Draws the DeepSeek Blue Whale (16 logical px wide x 11 logical px tall, body anchored at cols 1..12, rows 2..8).
        /// Features sleek sapphire-blue body, pale-ice belly stripe, side flippers, swishing forked tail fluke,
        /// and a sparkling animated pixel water spout when active/happy!
        /// </summary>
        public static void DrawBlueWhale(
            DrawingContext dc,
            double originX,
            double originY,
            double scale,
            bool facingRight,
            PetPose pose,
            EyeExpression eyes,
            double animTime,
            bool showBlush,
            bool spoutBoost,
            bool showRainbowCape,
            double opacity = 1.0)
        {
            const int W = 16;
            bool flipX = facingRight;
            int bodyYShift = (pose == PetPose.Loaf) ? 2 : 0;

            // Optional Rainbow Aurora Cape fluttering behind tail side when stacked
            if (showRainbowCape)
            {
                Color[] aurora =
                {
                    Color.FromRgb(110, 212, 255),
                    Color.FromRgb(138, 245, 212),
                    Color.FromRgb(186, 146, 255),
                    Color.FromRgb(255, 224, 122),
                    Color.FromRgb(255, 148, 194)
                };
                int wave = (int)Math.Floor(animTime * 8.0);
                for (int r = 0; r < 5; r++)
                {
                    int sway = ((wave + r) % 2 == 0) ? 0 : 1;
                    Color cc = aurora[(r + (wave / 2)) % aurora.Length];
                    DrawPx(dc, originX, originY, 13 + sway, 3 + r + bodyYShift, scale, flipX, W, cc, opacity * 0.88);
                }
            }

            // Animated pixel water spout fountain on top of crown when Working / Dancing / Jumping!
            if (spoutBoost && pose != PetPose.Loaf)
            {
                int sp = ((int)Math.Floor(animTime * 9.0)) % 3;
                DrawPx(dc, originX, originY, 6, 1 + bodyYShift, scale, flipX, W, SpoutCyan, opacity * 0.95);
                DrawPx(dc, originX, originY, 7, 1 + bodyYShift, scale, flipX, W, SpoutBright, opacity * 0.95);
                if (sp != 0)
                {
                    DrawPx(dc, originX, originY, 5, 0 + bodyYShift, scale, flipX, W, SpoutCyan, opacity * 0.9);
                    DrawPx(dc, originX, originY, 8, 0 + bodyYShift, scale, flipX, W, SpoutCyan, opacity * 0.9);
                }
                if (sp == 2)
                {
                    DrawPx(dc, originX, originY, 4, 0 + bodyYShift, scale, flipX, W, SpoutBright, opacity * 0.75);
                    DrawPx(dc, originX, originY, 9, 0 + bodyYShift, scale, flipX, W, SpoutBright, opacity * 0.75);
                }
            }
            else if (pose != PetPose.Loaf)
            {
                // Subtle rounded whale crown crest (row 1, cols 3..10)
                DrawHorizontalBlock(dc, originX, originY, 4, 1 + bodyYShift, 6, scale, flipX, W, WhaleHighlight, WhaleMain, opacity);
            }

            // Main plump whale body (cols 1..12, rows 2..8) with iconic pale-ice belly stripe on row 8!
            for (int row = 2; row <= 8; row++)
            {
                Color rowColor = (row == 2) ? WhaleHighlight : WhaleMain;
                if (row == 7) rowColor = WhaleRowShade;
                if (row == 8) rowColor = WhaleShadow;
                DrawHorizontalBlock(dc, originX, originY, 1, row + bodyYShift, 12, scale, flipX, W, rowColor, WhaleShadow, opacity);
            }
            // Pale-ice whale belly underside (cols 2..10, row 8 + front chin row 7)
            DrawHorizontalBlock(dc, originX, originY, 2, 8 + bodyYShift, 9, scale, flipX, W, WhaleBelly, WhaleHighlight, opacity);
            DrawHorizontalBlock(dc, originX, originY, 2, 7 + bodyYShift, 4, scale, flipX, W, WhaleBelly, WhaleHighlight, opacity * 0.85);

            // Cute side flippers sticking slightly out on front & rear flanks (cols 0 and 13, row 6)
            int finFlap = (pose == PetPose.WorkA || pose == PetPose.WalkA || pose == PetPose.Jump) ? -1 : 0;
            DrawPx(dc, originX, originY, 0, 6 + bodyYShift + finFlap, scale, flipX, W, WhaleFin, opacity);

            // Iconic forked whale tail fluke (cols 13..15) swishing smoothly!
            int tailWag = 0;
            if (pose == PetPose.WorkA || pose == PetPose.WorkB)
                tailWag = ((int)(animTime * 10.0) % 2 == 0) ? -1 : 0;
            else if (pose == PetPose.WalkA || pose == PetPose.WalkB)
                tailWag = (pose == PetPose.WalkA) ? -1 : 0;
            else if (pose != PetPose.Loaf)
                tailWag = (Math.Sin(animTime * 2.6) > 0.45) ? -1 : 0;

            if (pose == PetPose.Loaf)
            {
                DrawPx(dc, originX, originY, 13, 7 + bodyYShift, scale, flipX, W, WhaleRowShade, opacity);
                DrawPx(dc, originX, originY, 14, 7 + bodyYShift, scale, flipX, W, WhaleShadow, opacity);
                DrawPx(dc, originX, originY, 14, 6 + bodyYShift, scale, flipX, W, WhaleHighlight, opacity);
            }
            else
            {
                DrawPx(dc, originX, originY, 13, 7 + bodyYShift, scale, flipX, W, WhaleMain, opacity);
                DrawPx(dc, originX, originY, 14, 6 + bodyYShift + tailWag, scale, flipX, W, WhaleRowShade, opacity);
                // Forked upper & lower fluke fins!
                DrawPx(dc, originX, originY, 15, 5 + bodyYShift + tailWag, scale, flipX, W, WhaleHighlight, opacity);
                DrawPx(dc, originX, originY, 14, 5 + bodyYShift + tailWag, scale, flipX, W, WhaleFin, opacity);
                DrawPx(dc, originX, originY, 15, 7 + bodyYShift + tailWag, scale, flipX, W, WhaleShadow, opacity);
            }

            // Eyes (cols 3 and 10, rows 4..5)
            DrawEyes(dc, originX, originY, 3, 10, 4 + bodyYShift, scale, flipX, W, eyes, WhaleEye, WhaleEyeGlint, opacity);

            // Blush
            if (showBlush)
            {
                DrawPx(dc, originX, originY, 2, 6 + bodyYShift, scale, flipX, W, WhaleBlush, opacity * 0.85);
                DrawPx(dc, originX, originY, 11, 6 + bodyYShift, scale, flipX, W, WhaleBlush, opacity * 0.85);
            }

            // Cute bobbing mini flipper-feet (matching the adorable blocky mascot walk cycle; hidden in Loaf mode)
            if (pose != PetPose.Loaf)
            {
                DrawLegs(dc, originX, originY, scale, flipX, W, pose, WhaleRowShade, WhaleBelly, opacity);
            }
        }

        private static void DrawEyes(
            DrawingContext dc,
            double originX,
            double originY,
            int lx,
            int rx,
            int y,
            double scale,
            bool flipX,
            int W,
            EyeExpression expr,
            Color eyeColor,
            Color glintColor,
            double opacity)
        {
            switch (expr)
            {
                case EyeExpression.Blink:
                case EyeExpression.Sleep:
                    // Crisp horizontal closed-eye pixels
                    DrawPx(dc, originX, originY, lx, y + 1, scale, flipX, W, eyeColor, opacity);
                    DrawPx(dc, originX, originY, rx, y + 1, scale, flipX, W, eyeColor, opacity);
                    if (expr == EyeExpression.Sleep)
                    {
                        DrawPx(dc, originX, originY, lx + 1, y + 1, scale, flipX, W, eyeColor, opacity * 0.7);
                        DrawPx(dc, originX, originY, rx - 1, y + 1, scale, flipX, W, eyeColor, opacity * 0.7);
                    }
                    break;

                case EyeExpression.Happy:
                    // Cute ^ ^ pixel eyes like Image 2's GPT White Dragon!
                    DrawPx(dc, originX, originY, lx, y, scale, flipX, W, eyeColor, opacity);
                    DrawPx(dc, originX, originY, lx - 1, y + 1, scale, flipX, W, eyeColor, opacity * 0.85);
                    DrawPx(dc, originX, originY, lx + 1, y + 1, scale, flipX, W, eyeColor, opacity * 0.85);

                    DrawPx(dc, originX, originY, rx, y, scale, flipX, W, eyeColor, opacity);
                    DrawPx(dc, originX, originY, rx - 1, y + 1, scale, flipX, W, eyeColor, opacity * 0.85);
                    DrawPx(dc, originX, originY, rx + 1, y + 1, scale, flipX, W, eyeColor, opacity * 0.85);
                    break;

                case EyeExpression.Focused:
                    // Energetic working eyes with glowing mini pixel glint!
                    DrawPx(dc, originX, originY, lx, y, scale, flipX, W, eyeColor, opacity);
                    DrawPx(dc, originX, originY, lx, y + 1, scale, flipX, W, eyeColor, opacity);
                    DrawPx(dc, originX, originY, rx, y, scale, flipX, W, eyeColor, opacity);
                    DrawPx(dc, originX, originY, rx, y + 1, scale, flipX, W, eyeColor, opacity);
                    // Tiny bright pixel glint inside top half of each eye
                    double gSize = Math.Max(1.0, Math.Round(scale * 0.45));
                    int glx = flipX ? (W - 1 - lx) : lx;
                    int grx = flipX ? (W - 1 - rx) : rx;
                    Color gc = Color.FromArgb((byte)(255 * opacity), glintColor.R, glintColor.G, glintColor.B);
                    dc.DrawRectangle(GetBrush(gc), null, new Rect(Math.Round(originX + glx * scale + scale * 0.45), Math.Round(originY + y * scale + 0.5), gSize, gSize));
                    dc.DrawRectangle(GetBrush(gc), null, new Rect(Math.Round(originX + grx * scale + scale * 0.45), Math.Round(originY + y * scale + 0.5), gSize, gSize));
                    break;

                case EyeExpression.Alert:
                    // Wide surprised eyes (2x2 with white/bright center dot)
                    DrawPx(dc, originX, originY, lx, y, scale, flipX, W, eyeColor, opacity);
                    DrawPx(dc, originX, originY, lx, y + 1, scale, flipX, W, eyeColor, opacity);
                    DrawPx(dc, originX, originY, rx, y, scale, flipX, W, eyeColor, opacity);
                    DrawPx(dc, originX, originY, rx, y + 1, scale, flipX, W, eyeColor, opacity);
                    // Tiny alert dot
                    Color ac = Color.FromArgb((byte)(255 * opacity), 255, 255, 255);
                    int alx = flipX ? (W - 1 - lx) : lx;
                    int arx = flipX ? (W - 1 - rx) : rx;
                    double dot = Math.Max(1.0, Math.Round(scale * 0.4));
                    dc.DrawRectangle(GetBrush(ac), null, new Rect(Math.Round(originX + alx * scale + scale * 0.3), Math.Round(originY + y * scale + scale * 0.3), dot, dot));
                    dc.DrawRectangle(GetBrush(ac), null, new Rect(Math.Round(originX + arx * scale + scale * 0.3), Math.Round(originY + y * scale + scale * 0.3), dot, dot));
                    break;

                default: // Normal vertical 1x2 crisp dark pixel eyes
                    DrawPx(dc, originX, originY, lx, y, scale, flipX, W, eyeColor, opacity);
                    DrawPx(dc, originX, originY, lx, y + 1, scale, flipX, W, eyeColor, opacity);
                    DrawPx(dc, originX, originY, rx, y, scale, flipX, W, eyeColor, opacity);
                    DrawPx(dc, originX, originY, rx, y + 1, scale, flipX, W, eyeColor, opacity);
                    break;
            }
        }

        private static void DrawLegs(
            DrawingContext dc,
            double originX,
            double originY,
            double scale,
            bool flipX,
            int W,
            PetPose pose,
            Color legColor,
            Color pawColor,
            double opacity)
        {
            int[] cols = { 2, 4, 9, 11 };
            for (int i = 0; i < cols.Length; i++)
            {
                int col = cols[i];
                int h = 2;
                int xOff = 0;

                if (pose == PetPose.WalkA)
                {
                    if (i == 0 || i == 2) h = 1;
                }
                else if (pose == PetPose.WalkB)
                {
                    if (i == 1 || i == 3) h = 1;
                }
                else if (pose == PetPose.WorkA)
                {
                    // Front paws tapping rhythmically on keyboard!
                    if (i == 2) h = 1;
                }
                else if (pose == PetPose.WorkB)
                {
                    if (i == 3) h = 1;
                }
                else if (pose == PetPose.Dangle)
                {
                    xOff = (i < 2) ? -1 : 1;
                }

                DrawPx(dc, originX, originY, col + xOff, 9, scale, flipX, W, legColor, opacity);
                if (h == 2)
                {
                    DrawPx(dc, originX, originY, col + xOff, 10, scale, flipX, W, pawColor, opacity);
                }
            }
        }

        /// <summary>
        /// Draws a miniature glowing pixel laptop/keyboard in front of a working pet.
        /// </summary>
        public static void DrawMiniLaptop(DrawingContext dc, double originX, double originY, double scale, bool goldTheme, double animTime)
        {
            const int W = 6;
            Color scr = goldTheme ? LaptopScreenGold : LaptopScreen;
            double pulse = 0.78 + 0.22 * Math.Sin(animTime * 12.0);
            // Screen
            for (int x = 1; x <= 4; x++)
            {
                DrawPx(dc, originX, originY, x, 0, scale, false, W, LaptopShell);
                DrawPx(dc, originX, originY, x, 1, scale, false, W, scr, pulse);
            }
            DrawPx(dc, originX, originY, 0, 0, scale, false, W, LaptopShell);
            DrawPx(dc, originX, originY, 0, 1, scale, false, W, LaptopShell);
            DrawPx(dc, originX, originY, 5, 0, scale, false, W, LaptopShell);
            DrawPx(dc, originX, originY, 5, 1, scale, false, W, LaptopShell);
            // Base keyboard
            for (int x = 0; x <= 5; x++)
            {
                DrawPx(dc, originX, originY, x, 2, scale, false, W, (x % 2 == 0) ? LaptopKeys : LaptopShell);
            }
        }

        /// <summary>
        /// Draws a crisp pixel heart, star, exclamation mark, or question mark badge above a pet.
        /// </summary>
        public static void DrawPixelIcon(DrawingContext dc, double cx, double cy, double pScale, string kind, Color primary, double opacity = 1.0)
        {
            string[] grid;
            switch (kind)
            {
                case "heart":
                    grid = new[]
                    {
                        ".X.X.",
                        "XXXXX",
                        "XXXXX",
                        ".XXX.",
                        "..X.."
                    };
                    break;
                case "star":
                    grid = new[]
                    {
                        "..X..",
                        ".XXX.",
                        "XXXXX",
                        ".XXX.",
                        "..X.."
                    };
                    break;
                case "alert":
                    grid = new[]
                    {
                        "..X..",
                        "..X..",
                        "..X..",
                        ".....",
                        "..X.."
                    };
                    break;
                case "bolt":
                    grid = new[]
                    {
                        "..XX.",
                        ".XX..",
                        "XXXX.",
                        "..XX.",
                        ".XX.."
                    };
                    break;
                case "note1":
                    grid = new[]
                    {
                        "..XX.",
                        "..X.X",
                        "..X..",
                        ".XX..",
                        ".XX.."
                    };
                    break;
                case "note2":
                    grid = new[]
                    {
                        ".XXXX",
                        ".X..X",
                        ".X..X",
                        "XX.XX",
                        "XX.XX"
                    };
                    break;
                default:
                    grid = new[] { "X" };
                    break;
            }

            int rows = grid.Length;
            int cols = grid[0].Length;
            double ox = Math.Round(cx - (cols * pScale) * 0.5);
            double oy = Math.Round(cy - (rows * pScale) * 0.5);
            Color c = Color.FromArgb((byte)(primary.A * opacity), primary.R, primary.G, primary.B);
            var brush = GetBrush(c);

            for (int r = 0; r < rows; r++)
            {
                for (int k = 0; k < cols; k++)
                {
                    if (grid[r][k] == 'X')
                    {
                        dc.DrawRectangle(brush, null, new Rect(Math.Round(ox + k * pScale), Math.Round(oy + r * pScale), Math.Ceiling(pScale), Math.Ceiling(pScale)));
                    }
                }
            }
        }

        /// <summary>
        /// Draws crisp pixel media transport icons (prev, play, pause, next) inside the music bar.
        /// </summary>
        public static void DrawMediaButtonIcon(DrawingContext dc, double cx, double cy, string kind, Color color)
        {
            string[] grid;
            switch (kind)
            {
                case "prev":
                    grid = new[]
                    {
                        "X...X",
                        "X..XX",
                        "X.XXX",
                        "X..XX",
                        "X...X"
                    };
                    break;
                case "next":
                    grid = new[]
                    {
                        "X...X",
                        "XX..X",
                        "XXX.X",
                        "XX..X",
                        "X...X"
                    };
                    break;
                case "pause":
                    grid = new[]
                    {
                        "XX.XX",
                        "XX.XX",
                        "XX.XX",
                        "XX.XX",
                        "XX.XX"
                    };
                    break;
                default: // play
                    grid = new[]
                    {
                        "XX...",
                        "XXX..",
                        "XXXXX",
                        "XXX..",
                        "XX..."
                    };
                    break;
            }

            double p = 1.8;
            int rows = grid.Length;
            int cols = grid[0].Length;
            double ox = Math.Round(cx - cols * p * 0.5);
            double oy = Math.Round(cy - rows * p * 0.5);
            var brush = GetBrush(color);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (grid[r][c] == 'X')
                    {
                        dc.DrawRectangle(brush, null, new Rect(Math.Round(ox + c * p), Math.Round(oy + r * p), Math.Ceiling(p), Math.Ceiling(p)));
                    }
                }
            }
        }

        /// <summary>
        /// Draws a tiny 3-bar Soda-mint/violet/gold animated pixel audio equalizer.
        /// </summary>
        public static void DrawMiniEqualizer(DrawingContext dc, double left, double bottomY, bool isPlaying, double animTime)
        {
            DrawMiniEqualizer(dc, left, bottomY, isPlaying, animTime, Color.FromRgb(94, 234, 212));
        }

        /// <summary>
        /// Draws a tiny 3-bar animated pixel audio equalizer using the active player's primary accent color
        /// (e.g. Soda mint #5EEAD4, NetEase sakura-red #FF6B81, QQ emerald #31C27C) alongside soft lavender and warm gold.
        /// </summary>
        public static void DrawMiniEqualizer(DrawingContext dc, double left, double bottomY, bool isPlaying, double animTime, Color accentColor)
        {
            Color c0 = accentColor;
            Color c1 = Color.FromRgb(176, 152, 255); // Antigravity soft lavender
            Color c2 = Color.FromRgb(255, 212, 114); // Codex warm gold
            Color pausedColor = Color.FromRgb(118, 126, 150);

            for (int i = 0; i < 3; i++)
            {
                double freq = (i == 0) ? 9.2 : ((i == 1) ? 12.6 : 7.8);
                Color barColor = (i == 0) ? c0 : ((i == 1) ? c1 : c2);
                double h = isPlaying
                    ? (3.0 + Math.Abs(Math.Sin(animTime * freq + i * 1.4)) * 8.0)
                    : 3.0;
                double rh = Math.Round(h);
                dc.DrawRectangle(
                    GetBrush(isPlaying ? barColor : pausedColor),
                    null,
                    new Rect(Math.Round(left + i * 3.5), Math.Round(bottomY - rh), 2.5, rh));
            }
        }

        /// <summary>
        /// Draws an Obsidian Prism-style glowing concentric floor aura ring under a pet.
        /// </summary>
        public static void DrawFloorAura(
            DrawingContext dc,
            double centerX,
            double floorY,
            double radiusX,
            double radiusY,
            Color glowColor,
            double intensity,
            double animTime,
            bool showSpotlight)
        {
            if (intensity <= 0.02) return;
            double pulse = 0.85 + 0.15 * Math.Sin(animTime * 4.2);
            double a = Math.Min(1.0, intensity * pulse);

            // Soft radial base glow (cached frozen brush + PushOpacity => zero per-frame native brush alloc!)
            dc.PushOpacity(a);
            dc.DrawEllipse(GetAuraRadialBrush(glowColor), null, new Point(centerX, floorY), radiusX * 1.15, radiusY * 1.25);

            // Outer crisp glowing ring (cached frozen pen)
            var outerPen = GetPen(Color.FromArgb(180, glowColor.R, glowColor.G, glowColor.B), 1.6);
            dc.DrawEllipse(null, outerPen, new Point(centerX, floorY), radiusX, radiusY);

            // Inner bright ring (cached frozen pen)
            Color innerColor = Color.FromRgb(
                (byte)Math.Min(255, glowColor.R + 65),
                (byte)Math.Min(255, glowColor.G + 65),
                (byte)Math.Min(255, glowColor.B + 65));
            var innerPen = GetPen(Color.FromArgb(150, innerColor.R, innerColor.G, innerColor.B), 1.1);
            dc.DrawEllipse(null, innerPen, new Point(centerX, floorY), radiusX * 0.68, radiusY * 0.68);

            // Optional subtle vertical stage spotlight beam (reuses pre-frozen UnitSpotlightGeo => zero per-frame geometry alloc!)
            if (showSpotlight)
            {
                double beamHeight = Math.Min(radiusX * 1.85, Math.Max(20.0, floorY - 12.0));
                var mt = new MatrixTransform(radiusX, 0, 0, beamHeight, centerX, floorY);
                mt.Freeze();
                dc.PushTransform(mt);
                dc.DrawGeometry(GetBeamLinearBrush(glowColor), null, UnitSpotlightGeo);
                dc.Pop();
            }
            dc.Pop();
        }
    }
}
