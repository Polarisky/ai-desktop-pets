using System;
using System.Windows;
using System.Windows.Media;

namespace AiDesktopPets
{
    /// <summary>
    /// Extended pixel art sprites: Knight armor &amp; weapons, Code-world enemies, Rocket &amp; Alchemy props,
    /// QQ Penguin, WeChat Green Bubble, Collapsible Pixel Music Note Cube, Pet Accessories, and Interactive Snacks.
    /// Reuses PixelArt's frozen brush/pen caches for rock-bottom memory usage.
    /// </summary>
    public static class PixelArtExtras
    {
        private static void Px(DrawingContext dc, double ox, double oy, int x, int y, double s, Color c, double opacity = 1.0)
        {
            Color fc = opacity < 0.999 ? Color.FromArgb((byte)(c.A * opacity), c.R, c.G, c.B) : c;
            dc.DrawRectangle(
                PixelArt.GetBrush(fc),
                null,
                new Rect(Math.Round(ox + x * s), Math.Round(oy + y * s), Math.Ceiling(s) + 0.35, Math.Ceiling(s) + 0.35));
        }

        private static void HBar(DrawingContext dc, double ox, double oy, int x, int y, int w, double s, Color c, double opacity = 1.0)
        {
            Color fc = opacity < 0.999 ? Color.FromArgb((byte)(c.A * opacity), c.R, c.G, c.B) : c;
            dc.DrawRectangle(
                PixelArt.GetBrush(fc),
                null,
                new Rect(Math.Round(ox + x * s), Math.Round(oy + y * s), Math.Ceiling(w * s), Math.Ceiling(s) + 0.35));
        }

        private static void PxFlip(DrawingContext dc, double ox, double oy, int x, int y, double s, bool flipX, int spriteW, Color c, double opacity = 1.0)
        {
            int fx = flipX ? (spriteW - 1 - x) : x;
            Px(dc, ox, oy, fx, y, s, c, opacity);
        }

        private static void HBarFlip(DrawingContext dc, double ox, double oy, int x, int y, int w, double s, bool flipX, int spriteW, Color c, double opacity = 1.0)
        {
            int fx = flipX ? (spriteW - (x + w)) : x;
            HBar(dc, ox, oy, fx, y, w, s, c, opacity);
        }

        /// <summary>
        /// Draws knight helmet, armor trim, shield, and swinging pixel sword over Cat or Dragon!
        /// </summary>
        public static void DrawKnightGear(
            DrawingContext dc,
            double petCenterX,
            double footY,
            double s,
            bool facingRight,
            AgentKind kind,
            double swingProgress, // 0 = ready stance, 0.01..1.0 = active sword slash!
            double animTime)
        {
            double spriteW = 16.0 * s;
            double spriteH = 11.0 * s;
            double ox = Math.Round(petCenterX - spriteW * 0.5);
            double oy = Math.Round(footY - spriteH);

            bool isCat = (kind == AgentKind.Antigravity);
            bool isCrab = (kind == AgentKind.Claude);
            bool isWhale = (kind == AgentKind.DeepSeek);

            Color steelLight = isCat ? Color.FromRgb(206, 198, 248) : (isCrab ? Color.FromRgb(255, 220, 200) : (isWhale ? Color.FromRgb(196, 232, 255) : Color.FromRgb(245, 248, 255)));
            Color steelMid   = isCat ? Color.FromRgb(138, 124, 212) : (isCrab ? Color.FromRgb(218, 128, 96)  : (isWhale ? Color.FromRgb(82, 152, 240)  : Color.FromRgb(184, 196, 224)));
            Color steelDark  = isCat ? Color.FromRgb(86, 74, 148)   : (isCrab ? Color.FromRgb(148, 72, 52)   : (isWhale ? Color.FromRgb(40, 86, 174)   : Color.FromRgb(118, 130, 162)));
            Color accent     = isCat ? Color.FromRgb(176, 118, 255) : (isCrab ? Color.FromRgb(255, 134, 92)  : (isWhale ? Color.FromRgb(94, 234, 255)  : Color.FromRgb(255, 206, 86)));
            Color bladeGlow  = isCat ? Color.FromRgb(126, 232, 255) : (isCrab ? Color.FromRgb(255, 146, 108) : (isWhale ? Color.FromRgb(94, 224, 255)  : Color.FromRgb(255, 196, 82)));
            Color bladeCore  = isCat ? Color.FromRgb(230, 216, 255) : (isCrab ? Color.FromRgb(255, 238, 212) : (isWhale ? Color.FromRgb(226, 252, 255) : Color.FromRgb(255, 246, 194)));

            // 1. Knight Helmet resting cleanly across top of head (cols 3..12, leaving ears/horns visible!)
            HBar(dc, ox, oy, 4, 0, 8, s, steelLight);
            HBar(dc, ox, oy, 3, 1, 10, s, steelMid);
            HBar(dc, ox, oy, 3, 2, 10, s, steelDark);
            // Center helmet visor crest + plume!
            int plumeBob = ((int)(animTime * 8.0) % 2 == 0) ? 0 : -1;
            Px(dc, ox, oy, 7, -1 + plumeBob, s, accent);
            Px(dc, ox, oy, 8, -1 + plumeBob, s, accent);
            Px(dc, ox, oy, 7, 0, s, accent);
            Px(dc, ox, oy, 8, 0, s, accent);
            Px(dc, ox, oy, 7, 1, s, accent);
            Px(dc, ox, oy, 8, 1, s, accent);

            // 2. Chest Armor Plate Belt (row 7 across front body)
            HBar(dc, ox, oy, 3, 7, 10, s, steelMid, 0.92);
            Px(dc, ox, oy, 7, 7, s, accent);
            Px(dc, ox, oy, 8, 7, s, accent);

            // 3. Knight Shield on front flank (Dragon carries golden-silver tower shield; Cat carries violet buckler)
            int dir = facingRight ? 1 : -1;
            double shieldX = petCenterX + dir * 4.2 * s;
            double shieldY = footY - 5.2 * s;
            HBar(dc, shieldX - 1.5 * s, shieldY, 0, 0, 3, s, steelLight);
            HBar(dc, shieldX - 1.5 * s, shieldY, 0, 1, 3, s, steelMid);
            Px(dc, shieldX - 1.5 * s, shieldY, 1, 1, s, accent);
            HBar(dc, shieldX - 1.5 * s, shieldY, 0, 2, 3, s, steelDark);

            // 4. Pixel Sword (upright ready stance, swings forward rapidly when attacking!)
            double handX = petCenterX + dir * 6.8 * s;
            double handY = footY - 4.8 * s;

            bool slashing = (swingProgress > 0.01 && swingProgress < 0.85);
            double swordAngle;
            if (slashing)
            {
                // Crisp downward-forward slash arc!
                double t = swingProgress / 0.85;
                swordAngle = dir * (-55.0 + t * 145.0);
            }
            else
            {
                swordAngle = dir * (-18.0 + Math.Sin(animTime * 6.0) * 6.0);
            }

            var rt = new RotateTransform(swordAngle, handX, handY);
            rt.Freeze();
            dc.PushTransform(rt);

            // Hilt & golden crossguard
            Px(dc, handX - 0.5 * s, handY, 0, 0, s, Color.FromRgb(118, 76, 48));
            HBar(dc, handX - 1.5 * s, handY - 1.0 * s, 0, 0, 3, s, accent);
            // Glowing pixel sword blade (6 logical px tall!)
            for (int b = 2; b <= 6; b++)
            {
                Px(dc, handX - 0.5 * s, handY - b * s, 0, 0, s, (b == 6) ? bladeCore : bladeGlow);
                if (b >= 3 && b <= 5)
                {
                    // Subtle inner core highlight
                    dc.DrawRectangle(
                        PixelArt.GetBrush(bladeCore),
                        null,
                        new Rect(Math.Round(handX - 0.2 * s), Math.Round(handY - b * s), Math.Max(1.5, s * 0.45), Math.Ceiling(s)));
                }
            }
            dc.Pop();

            // 5. Luminous crescent slash wave when mid-swing!
            if (swingProgress > 0.15 && swingProgress < 0.72)
            {
                double alpha = 1.0 - Math.Abs(swingProgress - 0.42) / 0.35;
                if (alpha > 0.05)
                {
                    double arcX = petCenterX + dir * (10.5 + swingProgress * 4.5) * s;
                    double arcY = footY - 6.0 * s;
                    var pen = PixelArt.GetPen(Color.FromArgb((byte)(220 * alpha), bladeGlow.R, bladeGlow.G, bladeGlow.B), Math.Max(2.0, s * 0.85));
                    dc.DrawLine(pen, new Point(arcX - dir * 1.5 * s, arcY - 3.5 * s), new Point(arcX + dir * 2.0 * s, arcY));
                    dc.DrawLine(pen, new Point(arcX + dir * 2.0 * s, arcY), new Point(arcX - dir * 1.2 * s, arcY + 3.5 * s));
                }
            }
        }

        /// <summary>
        /// Draws a cute bright yellow pixel construction hard hat for Rocket Build mode!
        /// </summary>
        public static void DrawHardHat(DrawingContext dc, double petCenterX, double footY, double s)
        {
            double ox = Math.Round(petCenterX - 5.0 * s);
            double oy = Math.Round(footY - 12.2 * s);
            Color hatYellow = Color.FromRgb(255, 208, 66);
            Color hatBright = Color.FromRgb(255, 234, 138);
            Color hatShade  = Color.FromRgb(226, 166, 36);

            HBar(dc, ox, oy, 2, 0, 6, s, hatBright);
            HBar(dc, ox, oy, 1, 1, 8, s, hatYellow);
            HBar(dc, ox, oy, 0, 2, 10, s, hatShade);
            Px(dc, ox, oy, 4, 1, s, Colors.White);
            Px(dc, ox, oy, 5, 1, s, Colors.White);
        }

        /// <summary>
        /// Draws a pointed pixel wizard hat with gold star band for Obsidian Alchemy mode!
        /// </summary>
        public static void DrawWizardHat(DrawingContext dc, double petCenterX, double footY, double s, bool goldAccent)
        {
            double ox = Math.Round(petCenterX - 5.5 * s);
            double oy = Math.Round(footY - 14.5 * s);
            Color hatMain  = Color.FromRgb(54, 46, 102);
            Color hatLight = Color.FromRgb(82, 70, 146);
            Color band     = goldAccent ? Color.FromRgb(255, 206, 92) : Color.FromRgb(186, 142, 255);

            Px(dc, ox, oy, 6, 0, s, hatLight);
            HBar(dc, ox, oy, 4, 1, 3, s, hatMain);
            HBar(dc, ox, oy, 3, 2, 5, s, hatLight);
            HBar(dc, ox, oy, 2, 3, 7, s, hatMain);
            HBar(dc, ox, oy, 2, 4, 7, s, band);
            HBar(dc, ox, oy, 0, 5, 11, s, hatMain);
        }

        /// <summary>
        /// Draws 3 distinct cute pixel code-world enemies:
        /// 0 = Green Bug Beetle, 1 = Red-Eyed 404 Ghost, 2 = Violet Glitch Slime!
        /// </summary>
        public static void DrawBugEnemy(
            DrawingContext dc,
            double cx,
            double floorY,
            double s,
            int enemyKind,
            bool facingRight,
            bool hitFlash,
            double animTime)
        {
            double es = Math.Max(2.0, s * 0.82); // Slightly smaller than heroes so heroes feel mighty!
            double ox = Math.Round(cx - 4.0 * es);

            if (enemyKind == 0)
            {
                // Green Pixel Bug Beetle (8x6)
                double oy = Math.Round(floorY - 6.0 * es);
                Color body = hitFlash ? Colors.White : Color.FromRgb(88, 214, 112);
                Color dark = hitFlash ? Colors.White : Color.FromRgb(46, 154, 74);
                Color eye  = hitFlash ? Colors.White : Color.FromRgb(255, 76, 86);
                int wiggle = ((int)(animTime * 10.0) % 2 == 0) ? 0 : 1;

                // Antennae
                Px(dc, ox, oy, 1, 0 + wiggle, es, dark);
                Px(dc, ox, oy, 6, 0 + (1 - wiggle), es, dark);
                // Shell
                HBar(dc, ox, oy, 1, 1, 6, es, body);
                HBar(dc, ox, oy, 0, 2, 8, es, body);
                HBar(dc, ox, oy, 0, 3, 8, es, dark);
                // Angry red bug eyes
                int ex = facingRight ? 5 : 2;
                Px(dc, ox, oy, ex, 2, es, eye);
                Px(dc, ox, oy, ex + (facingRight ? 1 : -1), 2, es, eye);
                // Scurrying legs
                Px(dc, ox, oy, 1 + wiggle, 4, es, dark);
                Px(dc, ox, oy, 4 - wiggle, 4, es, dark);
                Px(dc, ox, oy, 6 + wiggle, 4, es, dark);
            }
            else if (enemyKind == 1)
            {
                // Floating 404 Glitch Ghost (8x7)
                double bob = Math.Sin(animTime * 6.5 + cx * 0.05) * 2.5 * es;
                double oy = Math.Round(floorY - 8.5 * es + bob);
                Color body = hitFlash ? Colors.White : Color.FromRgb(240, 96, 118);
                Color top  = hitFlash ? Colors.White : Color.FromRgb(255, 148, 164);
                Color eye  = hitFlash ? Colors.White : Color.FromRgb(32, 16, 30);

                HBar(dc, ox, oy, 2, 0, 4, es, top);
                HBar(dc, ox, oy, 1, 1, 6, es, body);
                HBar(dc, ox, oy, 0, 2, 8, es, body);
                HBar(dc, ox, oy, 0, 3, 8, es, body);
                HBar(dc, ox, oy, 0, 4, 8, es, body);
                // Wavy ghost tentacles
                int wave = ((int)(animTime * 8.0) % 2);
                Px(dc, ox, oy, 0 + wave, 5, es, body);
                Px(dc, ox, oy, 3, 5, es, body);
                Px(dc, ox, oy, 6 + wave, 5, es, body);
                // Fierce pixel eyes
                Px(dc, ox, oy, 2, 2, es, eye);
                Px(dc, ox, oy, 5, 2, es, eye);
                Px(dc, ox, oy, 2, 3, es, Color.FromRgb(255, 232, 120));
                Px(dc, ox, oy, 5, 3, es, Color.FromRgb(255, 232, 120));
            }
            else
            {
                // Bouncing Memory-Leak Glitch Slime (8x6)
                double hop = Math.Abs(Math.Sin(animTime * 5.2 + cx * 0.04)) * 3.2 * es;
                double oy = Math.Round(floorY - 5.5 * es - hop);
                Color body = hitFlash ? Colors.White : Color.FromRgb(186, 76, 226);
                Color hi   = hitFlash ? Colors.White : Color.FromRgb(230, 142, 255);
                Color eye  = hitFlash ? Colors.White : Color.FromRgb(255, 230, 92);

                HBar(dc, ox, oy, 2, 0, 4, es, hi);
                HBar(dc, ox, oy, 1, 1, 6, es, body);
                HBar(dc, ox, oy, 0, 2, 8, es, body);
                HBar(dc, ox, oy, 0, 3, 8, es, body);
                HBar(dc, ox, oy, 1, 4, 6, es, Color.FromRgb(132, 42, 174));
                Px(dc, ox, oy, 2, 2, es, eye);
                Px(dc, ox, oy, 5, 2, es, eye);
            }
        }

        /// <summary>
        /// Draws the pixel code rocket built progressively during RocketBuild scene, with thruster flame on launch!
        /// </summary>
        public static void DrawPixelRocket(DrawingContext dc, double cx, double floorY, double s, double progress, double launchLiftPx, double animTime)
        {
            double rs = Math.Max(2.2, s * 0.85);
            double ox = Math.Round(cx - 4.0 * rs);
            double oy = Math.Round(floorY - 12.0 * rs - launchLiftPx);

            Color hullWhite = Color.FromRgb(236, 242, 255);
            Color hullShade = Color.FromRgb(182, 192, 224);
            Color noseRed   = Color.FromRgb(255, 110, 118);
            Color finPurple = Color.FromRgb(162, 134, 255);
            Color window    = Color.FromRgb(94, 234, 212);

            // Stage 1: Fins & engine base (progress > 0.1)
            if (progress > 0.10)
            {
                Px(dc, ox, oy, 0, 9, rs, finPurple);
                Px(dc, ox, oy, 0, 10, rs, finPurple);
                Px(dc, ox, oy, 1, 9, rs, finPurple);
                Px(dc, ox, oy, 7, 9, rs, finPurple);
                Px(dc, ox, oy, 7, 10, rs, finPurple);
                Px(dc, ox, oy, 6, 9, rs, finPurple);
                HBar(dc, ox, oy, 2, 10, 4, rs, Color.FromRgb(84, 92, 118));
            }
            // Stage 2: Lower hull (progress > 0.30)
            if (progress > 0.30)
            {
                HBar(dc, ox, oy, 2, 8, 4, rs, hullWhite);
                HBar(dc, ox, oy, 2, 9, 4, rs, hullShade);
            }
            // Stage 3: Mid hull + glowing porthole (progress > 0.52)
            if (progress > 0.52)
            {
                HBar(dc, ox, oy, 2, 5, 4, rs, hullWhite);
                HBar(dc, ox, oy, 2, 6, 4, rs, hullWhite);
                HBar(dc, ox, oy, 2, 7, 4, rs, hullShade);
                HBar(dc, ox, oy, 3, 6, 2, rs, window);
            }
            // Stage 4: Upper fuselage (progress > 0.72)
            if (progress > 0.72)
            {
                HBar(dc, ox, oy, 2, 3, 4, rs, hullWhite);
                HBar(dc, ox, oy, 2, 4, 4, rs, hullWhite);
            }
            // Stage 5: Nose cone (progress > 0.88)
            if (progress > 0.88)
            {
                HBar(dc, ox, oy, 3, 1, 2, rs, noseRed);
                HBar(dc, ox, oy, 2, 2, 4, rs, noseRed);
                Px(dc, ox, oy, 3, 0, rs, Color.FromRgb(255, 206, 108));
                Px(dc, ox, oy, 4, 0, rs, Color.FromRgb(255, 206, 108));
            }

            // Roaring pixel thruster flame when launching!
            if (launchLiftPx > 0.5 || progress >= 0.98)
            {
                int f = ((int)(animTime * 18.0)) % 3;
                HBar(dc, ox, oy, 3, 11, 2, rs, Color.FromRgb(255, 242, 150));
                HBar(dc, ox, oy, 2, 12, 4, rs, Color.FromRgb(255, 168, 66));
                HBar(dc, ox, oy, 3, 13 + (f % 2), 2, rs, Color.FromRgb(255, 102, 68));
            }
        }

        /// <summary>
        /// Draws the rotating Obsidian Prism Alchemy circle + levitating glowing pixel crystal!
        /// </summary>
        public static void DrawAlchemyCrystal(DrawingContext dc, double cx, double floorY, double s, double animTime)
        {
            // Floating glowing prism diamond in center
            double bob = Math.Sin(animTime * 4.2) * 2.2 * s;
            double cs = Math.Max(2.2, s * 0.85);
            double ox = Math.Round(cx - 3.0 * cs);
            double oy = Math.Round(floorY - 12.5 * s + bob);

            double pulse = 0.82 + 0.18 * Math.Sin(animTime * 7.5);
            Color cTop = Color.FromRgb(220, 206, 255);
            Color cMid = Color.FromRgb(166, 132, 255);
            Color cGold = Color.FromRgb(255, 214, 116);

            // Radiant glow behind crystal
            PixelArt.DrawFloorAura(dc, cx, oy + 3.5 * cs, 4.8 * s, 4.8 * s, cMid, 0.55 * pulse, animTime, false);

            // Pixel diamond prism
            HBar(dc, ox, oy, 2, 0, 2, cs, cTop);
            HBar(dc, ox, oy, 1, 1, 4, cs, cTop);
            HBar(dc, ox, oy, 0, 2, 6, cs, cMid);
            HBar(dc, ox, oy, 2, 2, 2, cs, cGold);
            HBar(dc, ox, oy, 0, 3, 6, cs, cMid);
            HBar(dc, ox, oy, 1, 4, 4, cs, Color.FromRgb(126, 94, 218));
            HBar(dc, ox, oy, 2, 5, 2, cs, cGold);

            // Orbiting tiny rune pixels around crystal
            for (int i = 0; i < 4; i++)
            {
                double ang = animTime * 3.0 + i * Math.PI * 0.5;
                double rx = cx + Math.Cos(ang) * 6.5 * s;
                double ry = (oy + 3.0 * cs) + Math.Sin(ang) * 2.4 * s;
                Color rc = (i % 2 == 0) ? cGold : Color.FromRgb(94, 234, 212);
                dc.DrawRectangle(PixelArt.GetBrush(rc), null, new Rect(Math.Round(rx), Math.Round(ry), Math.Ceiling(s * 0.55), Math.Ceiling(s * 0.55)));
            }
        }

        /// <summary>
        /// Draws the glowing Token energy orb for high-speed Ping-Pong relay!
        /// </summary>
        public static void DrawTokenBall(DrawingContext dc, double x, double y, double s, bool purplePhase)
        {
            Color outer = purplePhase ? Color.FromRgb(176, 134, 255) : Color.FromRgb(255, 206, 98);
            Color core  = Colors.White;
            double r = Math.Max(3.0, s * 1.15);
            dc.DrawEllipse(PixelArt.GetBrush(Color.FromArgb(90, outer.R, outer.G, outer.B)), null, new Point(x, y), r * 1.8, r * 1.8);
            dc.DrawRectangle(PixelArt.GetBrush(outer), null, new Rect(Math.Round(x - r), Math.Round(y - r), Math.Ceiling(r * 2), Math.Ceiling(r * 2)));
            dc.DrawRectangle(PixelArt.GetBrush(core), null, new Rect(Math.Round(x - r * 0.45), Math.Round(y - r * 0.45), Math.Ceiling(r * 0.9), Math.Ceiling(r * 0.9)));
        }

        /// <summary>
        /// Draws a super crisp, plump Q-version pixel QQ Penguin (13x13 grid):
        /// Glossy rounded black head, sparkly QQ eyes with specular shine, tapered orange beak,
        /// fluffy layered red scarf with fluttering tail, snow-white belly, flapping flippers, and soft floor glow!
        /// </summary>
        public static void DrawQQPenguin(
            DrawingContext dc,
            double centerX,
            double floorY,
            double s,
            double animTime,
            bool cheeringOnWorkers,
            bool wavingGoodbye)
        {
            double ps = Math.Max(2.0, s * 0.78);
            double waddleY = Math.Abs(Math.Sin(animTime * 5.2)) * 1.1 * ps;
            double ox = Math.Round(centerX - 6.5 * ps);
            double oy = Math.Round(floorY - 12.5 * ps - waddleY);

            Color black     = Color.FromRgb(26, 30, 44);
            Color charcoal  = Color.FromRgb(44, 50, 72);
            Color headShine = Color.FromRgb(78, 88, 122);
            Color white     = Color.FromRgb(248, 250, 255);
            Color bellyShad = Color.FromRgb(218, 226, 244);
            Color scarfHi   = Color.FromRgb(255, 88, 94);
            Color scarfMid  = Color.FromRgb(230, 46, 56);
            Color scarfDark = Color.FromRgb(182, 28, 38);
            Color orangeHi  = Color.FromRgb(255, 194, 72);
            Color orangeMid = Color.FromRgb(246, 152, 34);
            Color blush     = Color.FromRgb(255, 152, 168);

            // Soft obsidian-cyan grounding shadow + subtle ring to match Cat & Dragon aesthetic
            PixelArt.DrawFloorAura(dc, centerX, floorY + 0.5, 6.2 * s, 1.5 * s, Color.FromRgb(118, 192, 255), 0.35, animTime, false);
            dc.DrawEllipse(PixelArt.GetBrush(Color.FromArgb(75, 10, 14, 24)), null, new Point(centerX, floorY + 0.5), 4.8 * ps, 1.1 * ps);

            // 1. Plump rounded black head & body (cols 1..11, rows 0..10)
            HBar(dc, ox, oy, 4, 0, 5, ps, charcoal);
            HBar(dc, ox, oy, 2, 1, 9, ps, black);
            HBar(dc, ox, oy, 3, 1, 3, ps, headShine); // crisp top-left glossy head highlight
            HBar(dc, ox, oy, 1, 2, 11, ps, black);
            HBar(dc, ox, oy, 1, 3, 11, ps, black);
            HBar(dc, ox, oy, 1, 4, 11, ps, black);
            HBar(dc, ox, oy, 1, 5, 11, ps, black);
            HBar(dc, ox, oy, 1, 6, 11, ps, black);
            HBar(dc, ox, oy, 1, 7, 11, ps, black);
            HBar(dc, ox, oy, 1, 8, 11, ps, black);
            HBar(dc, ox, oy, 2, 9, 9, ps, black);
            HBar(dc, ox, oy, 3, 10, 7, ps, charcoal);

            // 2. Classic rounded QQ face mask (soft scalloped white cheeks + eye space)
            HBar(dc, ox, oy, 3, 2, 3, ps, white);
            HBar(dc, ox, oy, 7, 2, 3, ps, white);
            HBar(dc, ox, oy, 2, 3, 9, ps, white);
            HBar(dc, ox, oy, 2, 4, 9, ps, white);
            HBar(dc, ox, oy, 3, 5, 7, ps, white);

            // 3. Big sparkly QQ eyes (with crisp white specular shine dot!)
            bool blink = ((int)(animTime * 2.8) % 12 == 0);
            if (blink || wavingGoodbye)
            {
                // Happy curved ^ ^ eyes
                HBar(dc, ox, oy, 3, 3, 2, ps, black);
                HBar(dc, ox, oy, 8, 3, 2, ps, black);
            }
            else
            {
                // Left eye (2x2 with crisp top-left white specular dot!)
                HBar(dc, ox, oy, 3, 2, 2, ps, black);
                HBar(dc, ox, oy, 3, 3, 2, ps, black);
                dc.DrawRectangle(PixelArt.GetBrush(white), null, new Rect(Math.Round(ox + 3.15 * ps), Math.Round(oy + 2.15 * ps), Math.Max(1.5, ps * 0.65), Math.Max(1.5, ps * 0.65)));
                // Right eye (2x2 with crisp top-left white specular dot!)
                HBar(dc, ox, oy, 8, 2, 2, ps, black);
                HBar(dc, ox, oy, 8, 3, 2, ps, black);
                dc.DrawRectangle(PixelArt.GetBrush(white), null, new Rect(Math.Round(ox + 8.15 * ps), Math.Round(oy + 2.15 * ps), Math.Max(1.5, ps * 0.65), Math.Max(1.5, ps * 0.65)));
            }

            // Soft rosy cheeks
            Px(dc, ox, oy, 2, 4, ps, blush, 0.85);
            Px(dc, ox, oy, 10, 4, ps, blush, 0.85);

            // 4. Tapered golden-orange penguin beak (3px top + 1px cute pointed tip!)
            HBar(dc, ox, oy, 5, 4, 3, ps, orangeHi);
            Px(dc, ox, oy, 6, 5, ps, orangeMid);

            // 5. Snow-white plump rounded belly (below scarf, rows 7..10)
            HBar(dc, ox, oy, 3, 7, 7, ps, white);
            HBar(dc, ox, oy, 2, 8, 9, ps, white);
            HBar(dc, ox, oy, 3, 9, 7, ps, white);
            HBar(dc, ox, oy, 4, 10, 5, ps, bellyShad);

            // 6. Iconic fluffy red QQ scarf with knot & fluttering tail!
            HBar(dc, ox, oy, 1, 6, 11, ps, scarfMid);
            HBar(dc, ox, oy, 2, 6, 7, ps, scarfHi);
            Px(dc, ox, oy, 9, 6, ps, scarfDark); // scarf knot
            int sway = ((int)(animTime * 5.5) % 2 == 0) ? 0 : 1;
            HBar(dc, ox, oy, 8, 7, 2, ps, scarfMid);
            Px(dc, ox, oy, 9 + sway, 8, ps, scarfHi);
            Px(dc, ox, oy, 9 + sway, 9, ps, scarfDark);

            // 7. Expressive flipper wings (gently sway, or flap enthusiastically when cheering/waving!)
            int flap = (wavingGoodbye || cheeringOnWorkers)
                ? (((int)(animTime * 9.0) % 2 == 0) ? -2 : 0)
                : (((int)(animTime * 3.0) % 4 == 0) ? -1 : 0);
            Px(dc, ox, oy, 0, 6 + flap, ps, charcoal);
            Px(dc, ox, oy, 0, 7 + flap, ps, black);
            Px(dc, ox, oy, 0, 8 + flap, ps, black);
            Px(dc, ox, oy, 12, 6 + flap, ps, charcoal);
            Px(dc, ox, oy, 12, 7 + flap, ps, black);
            Px(dc, ox, oy, 12, 8 + flap, ps, black);

            // 8. Cute orange webbed feet (alternating subtle waddle)
            int lFoot = ((int)(animTime * 5.2) % 2 == 0) ? 0 : 1;
            HBar(dc, ox, oy, 3, 11 - (lFoot == 0 ? 0 : 0), 3, ps, orangeMid);
            Px(dc, ox, oy, 3, 11, ps, orangeHi);
            HBar(dc, ox, oy, 7, 11, 3, ps, orangeMid);
            Px(dc, ox, oy, 9, 11, ps, orangeHi);

            // 9. Steaming pixel coffee cup held neatly to the side when cheering on busy Cat/Dragon!
            if (cheeringOnWorkers && !wavingGoodbye)
            {
                double cs = ps * 0.78;
                double cx = ox + 13.4 * ps;
                double cy = oy + 5.2 * ps;
                HBar(dc, cx, cy, 0, 1, 3, cs, Color.FromRgb(248, 244, 236));
                HBar(dc, cx, cy, 0, 2, 3, cs, Color.FromRgb(220, 206, 190));
                HBar(dc, cx, cy, 0, 3, 3, cs, Color.FromRgb(186, 168, 150));
                Px(dc, cx, cy, 3, 2, cs, Color.FromRgb(220, 206, 190));
                // Rising coffee steam wisps
                int st = ((int)(animTime * 5.0) % 2);
                Px(dc, cx, cy, 1, -1 + st, cs, Color.FromArgb(200, 255, 255, 255));
                Px(dc, cx, cy, 2, 0 - st, cs, Color.FromArgb(145, 255, 255, 255));
            }
        }

        /// <summary>
        /// Draws a super crisp, unmistakably iconic WeChat Twin-Bubble Pixel Spirit (15x12 grid):
        /// Plump emerald-green main bubble + cuddly baby white-mint secondary bubble cleanly positioned at bottom-right,
        /// expressive sparkly eyes on BOTH bubbles, soft WeChat-green floor glow, and clean floating red unread badge!
        /// </summary>
        public static void DrawWeChatBubble(
            DrawingContext dc,
            double centerX,
            double floorY,
            double s,
            double animTime,
            bool showUnreadDot,
            bool wavingGoodbye)
        {
            double ws = Math.Max(2.0, s * 0.78);
            double bounce = Math.Abs(Math.Sin(animTime * 5.4)) * 1.8 * ws;
            double ox = Math.Round(centerX - 7.5 * ws);
            double oy = Math.Round(floorY - 11.2 * ws - bounce);

            Color wxTop    = Color.FromRgb(74, 232, 140);   // glossy mint-emerald top sheen
            Color wxGreen  = Color.FromRgb(7, 193, 96);     // signature WeChat green
            Color wxShade  = Color.FromRgb(5, 156, 76);     // rich bottom shade
            Color wxDeep   = Color.FromRgb(18, 52, 34);     // crisp eye dark
            Color babyEdge = Color.FromRgb(164, 236, 194);  // soft mint outline for white baby bubble
            Color babyMain = Color.FromRgb(248, 255, 250);  // snow white-mint baby bubble
            Color blush    = Color.FromRgb(255, 156, 174);

            // Soft WeChat-green floor aura + grounding shadow matching Cat & Dragon!
            PixelArt.DrawFloorAura(dc, centerX, floorY + 0.5, 6.4 * s, 1.5 * s, wxGreen, 0.40, animTime, false);
            dc.DrawEllipse(PixelArt.GetBrush(Color.FromArgb(72, 6, 26, 14)), null, new Point(centerX, floorY + 0.5), 5.2 * ws, 1.1 * ws);

            // 1. Main Plump Emerald-Green Speech Bubble (cols 0..10, rows 0..7 — spacious clean oval!)
            HBar(dc, ox, oy, 3, 0, 5, ws, wxTop);
            HBar(dc, ox, oy, 1, 1, 9, ws, wxTop);
            HBar(dc, ox, oy, 2, 1, 7, ws, wxGreen);
            HBar(dc, ox, oy, 0, 2, 11, ws, wxGreen);
            HBar(dc, ox, oy, 0, 3, 11, ws, wxGreen);
            HBar(dc, ox, oy, 0, 4, 11, ws, wxGreen);
            HBar(dc, ox, oy, 0, 5, 11, ws, wxGreen);
            HBar(dc, ox, oy, 1, 6, 9, ws, wxShade);
            HBar(dc, ox, oy, 3, 7, 5, ws, wxShade);
            // Crisp stepped speech tail on bottom-left!
            HBar(dc, ox, oy, 1, 7, 2, ws, wxShade);
            Px(dc, ox, oy, 1, 8, ws, wxShade);

            // Top-left glossy bubble specular highlight
            HBar(dc, ox, oy, 2, 1, 3, ws, wxTop);
            Px(dc, ox, oy, 1, 2, ws, wxTop);

            // 2. Expressive Eyes on Main Green Bubble (high & wide — 100% clear of baby bubble!)
            bool blink = ((int)(animTime * 2.6) % 11 == 0);
            if (wavingGoodbye || blink)
            {
                HBar(dc, ox, oy, 3, 3, 2, ws, Colors.White);
                HBar(dc, ox, oy, 7, 3, 2, ws, Colors.White);
            }
            else
            {
                // Iconic WeChat twin crisp white-ringed sparkly eyes!
                Px(dc, ox, oy, 3, 3, ws, Colors.White);
                Px(dc, ox, oy, 3, 4, ws, wxDeep);
                Px(dc, ox, oy, 7, 3, ws, Colors.White);
                Px(dc, ox, oy, 7, 4, ws, wxDeep);
                // Rosy cute pixel cheeks
                Px(dc, ox, oy, 2, 5, ws, blush, 0.85);
                Px(dc, ox, oy, 8, 5, ws, blush, 0.85);
            }

            // 3. Cuddly Baby White-Mint Secondary Bubble tucked cleanly at bottom-right (cols 8..14, rows 5..10)
            double babyBob = Math.Abs(Math.Sin(animTime * 5.4 + 0.8)) * 0.9 * ws;
            double by = oy - babyBob;

            // Soft mint drop-outline so baby bubble pops cleanly off the green bubble!
            HBar(dc, ox, by, 9, 5, 5, ws, babyEdge);
            HBar(dc, ox, by, 8, 6, 7, ws, babyEdge);
            HBar(dc, ox, by, 8, 7, 7, ws, babyEdge);
            HBar(dc, ox, by, 8, 8, 7, ws, babyEdge);
            HBar(dc, ox, by, 9, 9, 5, ws, babyEdge);
            // Crisp snow-white inner body
            HBar(dc, ox, by, 9, 6, 5, ws, babyMain);
            HBar(dc, ox, by, 9, 7, 5, ws, babyMain);
            HBar(dc, ox, by, 9, 8, 5, ws, babyMain);
            // Cute right speech-bubble tail!
            Px(dc, ox, by, 13, 9, ws, babyEdge);
            Px(dc, ox, by, 14, 10, ws, babyEdge);

            // Baby bubble's two iconic little emerald-green pixel eyes!
            Px(dc, ox, by, 10, 7, ws, wxGreen);
            Px(dc, ox, by, 12, 7, ws, wxGreen);

            // 4. Clean floating Red Unread Notification Pill ("1") OUTSIDE top-right when visiting busy pets!
            if (showUnreadDot)
            {
                double badgeBob = Math.Sin(animTime * 8.0) * 0.6 * ws;
                double rx = ox + 10.5 * ws;
                double ry = oy - 1.2 * ws + badgeBob;
                Color badgeRed = Color.FromRgb(250, 81, 81);
                HBar(dc, rx, ry, 1, 0, 2, ws, badgeRed);
                HBar(dc, rx, ry, 0, 1, 4, ws, badgeRed);
                HBar(dc, rx, ry, 0, 2, 4, ws, badgeRed);
                HBar(dc, rx, ry, 1, 3, 2, ws, badgeRed);
                // Crisp white "1" stripe centered inside red dot
                dc.DrawRectangle(PixelArt.GetBrush(Colors.White), null, new Rect(Math.Round(rx + 1.55 * ws), Math.Round(ry + 0.85 * ws), Math.Max(1.5, ws * 0.9), Math.Max(3.0, ws * 2.2)));
            }
        }

        /// <summary>
        /// Draws a tiny cute "BUSY" pixel wooden sign held by working pets when WeChat pops up!
        /// </summary>
        public static void DrawMiniBusySign(DrawingContext dc, double cx, double y, double s)
        {
            double w = Math.Max(26.0, 7.5 * s);
            double h = 13.0;
            double x = Math.Round(cx - w * 0.5);
            dc.DrawRoundedRectangle(
                PixelArt.GetBrush(Color.FromArgb(228, 36, 30, 48)),
                PixelArt.GetPen(Color.FromRgb(255, 198, 96), 1.0),
                new Rect(x, Math.Round(y), w, h),
                3, 3);
            // Tiny exclamation dots indicating busy coding
            PixelArt.DrawPixelIcon(dc, cx, y + h * 0.5, 1.5, "bolt", Color.FromRgb(255, 214, 112), 1.0);
        }

        /// <summary>
        /// Draws the collapse ("–") pixel icon on the right of the expanded music bar.
        /// </summary>
        public static void DrawCollapseButtonIcon(DrawingContext dc, double cx, double cy, Color color)
        {
            var brush = PixelArt.GetBrush(color);
            dc.DrawRectangle(brush, null, new Rect(Math.Round(cx - 4.0), Math.Round(cy - 1.0), 8.0, 2.0));
        }

        /// <summary>
        /// Draws the compact collapsed Pixel Music-Note Cube (24x24) sitting neatly beside the pets!
        /// </summary>
        public static void DrawMiniMusicNoteCube(DrawingContext dc, Rect rect, bool isPlaying, bool isHovered, double animTime)
        {
            DrawMiniMusicNoteCube(dc, rect, isPlaying, isHovered, animTime, Color.FromRgb(94, 234, 212));
        }

        /// <summary>
        /// Draws the compact collapsed Pixel Music-Note Cube (24x24) tinted with the active player's accent color!
        /// </summary>
        public static void DrawMiniMusicNoteCube(DrawingContext dc, Rect rect, bool isPlaying, bool isHovered, double animTime, Color accentColor)
        {
            double pulse = isPlaying ? (0.72 + 0.28 * Math.Sin(animTime * 6.0)) : 0.65;
            Color borderCol = isHovered
                ? Colors.White
                : (isPlaying ? Color.FromArgb((byte)(230 * pulse), accentColor.R, accentColor.G, accentColor.B) : Color.FromArgb(160, 152, 160, 196));

            // Soft glow halo when playing
            if (isPlaying)
            {
                dc.DrawRoundedRectangle(
                    PixelArt.GetBrush(Color.FromArgb((byte)(48 * pulse), accentColor.R, accentColor.G, accentColor.B)),
                    null,
                    new Rect(rect.Left - 2, rect.Top - 2, rect.Width + 4, rect.Height + 4),
                    8, 8);
            }

            dc.DrawRoundedRectangle(
                PixelArt.GetBrush(Color.FromArgb(224, 18, 20, 32)),
                PixelArt.GetPen(borderCol, 1.2),
                rect,
                6, 6);

            // Animated bouncing pixel music note right inside the cube!
            double noteBob = isPlaying ? Math.Sin(animTime * 8.0) * 1.5 : 0.0;
            Color noteColor = isHovered ? Colors.White : (isPlaying ? accentColor : Color.FromRgb(186, 194, 218));
            PixelArt.DrawPixelIcon(
                dc,
                rect.Left + rect.Width * 0.5,
                rect.Top + rect.Height * 0.5 + noteBob,
                2.2,
                isPlaying ? "note2" : "note1",
                noteColor,
                1.0);
        }

        /// <summary>
        /// Draws adorable razor-sharp pixel accessories positioned neatly over the 16x11 logical pet body
        /// (originX = petCenterX - 8*s, originY = footY - 11*s) for both Cat and Dragon.
        /// </summary>
        public static void DrawAccessory(
            DrawingContext dc,
            double petCenterX,
            double footY,
            double s,
            bool facingRight,
            AgentKind kind,
            AccessoryStyle style,
            double animTime)
        {
            if (style == AccessoryStyle.None) return;
            bool isCat = (kind == AgentKind.Antigravity);
            bool isCrab = (kind == AgentKind.Claude);
            bool isWhale = (kind == AgentKind.DeepSeek);

            const int W = 16;
            bool flipX = facingRight;
            double ox = Math.Round(petCenterX - 8.0 * s);
            double oy = Math.Round(footY - 11.0 * s);
            // Unflipped body occupies cols 1..12 (center = 7.0*s); flipped body occupies cols 3..14 (center = 9.0*s)
            double headCenterX = ox + (flipX ? 9.0 : 7.0) * s;

            switch (style)
            {
                case AccessoryStyle.PinkBow:
                {
                    // Adorable sakura-pink pixel ribbon bow perched beside the front ear/horn with a subtle joyful bob
                    Color bowMain  = Color.FromRgb(255, 133, 179); // #FF85B3
                    Color bowHi    = Color.FromRgb(255, 194, 220); // #FFC2DC
                    Color bowKnot  = Color.FromRgb(217, 75, 130);  // #D94B82
                    double bobY = Math.Round(Math.Sin(animTime * 4.8) * 0.38 * s);
                    double by = oy + bobY;

                    // Upper bow puffs (row -1, cols 2..3 and 5..6)
                    PxFlip(dc, ox, by, 2, -1, s, flipX, W, bowHi);
                    PxFlip(dc, ox, by, 3, -1, s, flipX, W, bowMain);
                    PxFlip(dc, ox, by, 5, -1, s, flipX, W, bowMain);
                    PxFlip(dc, ox, by, 6, -1, s, flipX, W, bowHi);

                    // Center ribbon band + pinched berry-pink knot (row 0, cols 2..6)
                    PxFlip(dc, ox, by, 2, 0, s, flipX, W, bowMain);
                    PxFlip(dc, ox, by, 3, 0, s, flipX, W, bowHi);
                    PxFlip(dc, ox, by, 4, 0, s, flipX, W, bowKnot);
                    PxFlip(dc, ox, by, 5, 0, s, flipX, W, bowHi);
                    PxFlip(dc, ox, by, 6, 0, s, flipX, W, bowMain);

                    // Lower bow puffs (row 1, cols 2..3 and 5..6 — classic hourglass waist at col 4)
                    PxFlip(dc, ox, by, 2, 1, s, flipX, W, bowMain);
                    PxFlip(dc, ox, by, 3, 1, s, flipX, W, bowMain);
                    PxFlip(dc, ox, by, 5, 1, s, flipX, W, bowMain);
                    PxFlip(dc, ox, by, 6, 1, s, flipX, W, bowMain);

                    // Two cute dainty dangling ribbon tails kissing the forehead edge (row 2)
                    PxFlip(dc, ox, by, 3, 2, s, flipX, W, bowKnot);
                    PxFlip(dc, ox, by, 5, 2, s, flipX, W, bowKnot);
                    break;
                }

                case AccessoryStyle.SproutFlower:
                {
                    // Cute swaying emerald pixel sprout + tiny leaf + sakura-pink/white blossom with sunny yellow center
                    Color stemDark   = Color.FromRgb(32, 162, 98);
                    Color stemMain   = Color.FromRgb(56, 214, 128);
                    Color leafBright = Color.FromRgb(126, 244, 168);
                    Color petalMain  = Color.FromRgb(255, 158, 200);
                    Color petalHi    = Color.FromRgb(255, 234, 246);
                    Color petalShade = Color.FromRgb(242, 114, 170);
                    Color centerSun  = Color.FromRgb(255, 224, 96);

                    double stemOx = Math.Round(headCenterX - 0.5 * s);
                    int dir = facingRight ? -1 : 1;
                    double swayTop = Math.Round(Math.Sin(animTime * 3.2) * 0.45 * s);
                    double swayMid = Math.Round(swayTop * 0.45);

                    // Rooted stem base planted cleanly on top of forehead (row 1)
                    Px(dc, stemOx, oy, 0, 1, s, stemDark);

                    // Mid stem + tiny side leaves swaying gently (row 0)
                    Px(dc, stemOx + swayMid, oy, 0, 0, s, stemMain);
                    Px(dc, stemOx + swayMid, oy, -dir, 0, s, stemMain);
                    Px(dc, stemOx + swayMid, oy, dir, 0, s, leafBright);

                    // Curling leaf tip + sakura-pink/white pixel blossom with sunny yellow center (rows -3..-1)
                    Px(dc, stemOx + swayTop, oy, -2 * dir, -1, s, leafBright);
                    Px(dc, stemOx + swayTop, oy, 0, -1, s, petalShade);
                    Px(dc, stemOx + swayTop, oy, -1, -2, s, petalMain);
                    Px(dc, stemOx + swayTop, oy, 1, -2, s, petalMain);
                    Px(dc, stemOx + swayTop, oy, 0, -3, s, petalHi);
                    Px(dc, stemOx + swayTop, oy, 0, -2, s, centerSun);
                    break;
                }

                case AccessoryStyle.MiniCrown:
                {
                    // Sparkling 3-prong golden pixel crown with a ruby/violet center gem and occasional white sparkle
                    Color goldMain  = Color.FromRgb(255, 209, 102); // #FFD166
                    Color goldHi    = Color.FromRgb(255, 241, 168); // #FFF1A8
                    Color goldShade = Color.FromRgb(218, 158, 42);
                    Color gemColor  = isCat ? Color.FromRgb(244, 62, 128) : (isCrab ? Color.FromRgb(64, 224, 208) : (isWhale ? Color.FromRgb(68, 212, 255) : Color.FromRgb(156, 92, 255)));
                    Color gemGlint  = isCat ? Color.FromRgb(255, 198, 224) : (isCrab ? Color.FromRgb(210, 255, 248) : (isWhale ? Color.FromRgb(220, 250, 255) : Color.FromRgb(230, 210, 255)));

                    double crownOx = Math.Round(headCenterX - 2.5 * s);

                    // 3 crisp golden prongs (center spire stands 1px prouder!)
                    Px(dc, crownOx, oy, 2, -2, s, goldHi);
                    Px(dc, crownOx, oy, 0, -1, s, goldHi);
                    Px(dc, crownOx, oy, 2, -1, s, goldMain);
                    Px(dc, crownOx, oy, 4, -1, s, goldHi);

                    // Crown body + center ruby/violet jewel (row 0)
                    HBar(dc, crownOx, oy, 0, 0, 5, s, goldMain);
                    Px(dc, crownOx, oy, 2, 0, s, gemColor);
                    // Tiny top-left specular dot on the gem
                    double gDot = Math.Max(1.0, Math.Round(s * 0.42));
                    dc.DrawRectangle(
                        PixelArt.GetBrush(gemGlint),
                        null,
                        new Rect(Math.Round(crownOx + 2.0 * s + s * 0.14), Math.Round(oy + s * 0.14), gDot, gDot));

                    // Beveled golden rim band resting flush on forehead (row 1)
                    HBar(dc, crownOx, oy, 0, 1, 5, s, goldShade);
                    HBar(dc, crownOx, oy, 1, 1, 3, s, goldMain);
                    Px(dc, crownOx, oy, 2, 1, s, goldHi);

                    // Occasional crisp white pixel sparkle twinkling near the crown prongs!
                    double spPhase = (animTime * 1.45) % 3.2;
                    if (spPhase < 0.42 || (spPhase > 1.60 && spPhase < 1.96))
                    {
                        bool firstSpark = spPhase < 0.42;
                        double localT = firstSpark ? (spPhase / 0.42) : ((spPhase - 1.60) / 0.36);
                        double alpha = Math.Sin(localT * Math.PI);
                        if (alpha > 0.15)
                        {
                            double spX = firstSpark ? (crownOx + 4.8 * s) : (crownOx - 0.5 * s);
                            double spY = firstSpark ? (oy - 2.1 * s) : (oy - 1.6 * s);
                            double p = Math.Max(1.2, Math.Round(s * 0.52));
                            var spBrush = PixelArt.GetBrush(Color.FromArgb((byte)(255 * alpha), 255, 255, 255));
                            dc.DrawRectangle(spBrush, null, new Rect(Math.Round(spX - p * 0.5), Math.Round(spY - p * 1.5), p, p * 3.0));
                            dc.DrawRectangle(spBrush, null, new Rect(Math.Round(spX - p * 1.5), Math.Round(spY - p * 0.5), p * 3.0, p));
                        }
                    }
                    break;
                }

                case AccessoryStyle.CatEarHeadphones:
                {
                    // Sleek pastel pixel headband arching cleanly over the forehead with glowing side earcups
                    Color bandHi   = isCat ? Color.FromRgb(255, 212, 238) : (isCrab ? Color.FromRgb(255, 234, 208) : (isWhale ? Color.FromRgb(212, 246, 255) : Color.FromRgb(255, 238, 168)));
                    Color bandMain = isCat ? Color.FromRgb(224, 152, 232) : (isCrab ? Color.FromRgb(118, 226, 212) : (isWhale ? Color.FromRgb(118, 208, 255) : Color.FromRgb(255, 206, 102)));
                    Color cupShell = isCat ? Color.FromRgb(192, 128, 224) : (isCrab ? Color.FromRgb(88, 202, 198)  : (isWhale ? Color.FromRgb(74, 174, 248)  : Color.FromRgb(106, 228, 204)));
                    Color cupPad   = isCat ? Color.FromRgb(72, 54, 102)   : (isCrab ? Color.FromRgb(64, 52, 52)    : (isWhale ? Color.FromRgb(32, 54, 92)    : Color.FromRgb(54, 72, 88)));
                    Color cupGlow  = isCat ? Color.FromRgb(255, 134, 206) : (isCrab ? Color.FromRgb(255, 214, 122) : (isWhale ? Color.FromRgb(138, 244, 255) : Color.FromRgb(94, 242, 214)));
                    Color cupCore  = isCat ? Color.FromRgb(255, 234, 248) : (isWhale ? Color.FromRgb(238, 254, 255) : Color.FromRgb(255, 246, 194));

                    double glowPulse = 0.72 + 0.28 * Math.Sin(animTime * 5.6);

                    // Soft ambient earcup LED halo (left col 0 & right col 13, row 4)
                    double leftHaloX = ox + (flipX ? 15.5 : 0.5) * s;
                    double rightHaloX = ox + (flipX ? 2.5 : 13.5) * s;
                    double haloY = oy + 4.5 * s;
                    var haloBrush = PixelArt.GetBrush(Color.FromArgb((byte)(96 * glowPulse), cupGlow.R, cupGlow.G, cupGlow.B));
                    dc.DrawEllipse(haloBrush, null, new Point(leftHaloX, haloY), 1.45 * s, 2.0 * s);
                    dc.DrawEllipse(haloBrush, null, new Point(rightHaloX, haloY), 1.45 * s, 2.0 * s);

                    // Sleek pastel headband arch curving smoothly between the ears/horns (rows 0..2)
                    HBarFlip(dc, ox, oy, 3, 0, 8, s, flipX, W, bandMain);
                    HBarFlip(dc, ox, oy, 4, 0, 6, s, flipX, W, bandHi);
                    HBarFlip(dc, ox, oy, 2, 1, 2, s, flipX, W, bandMain);
                    HBarFlip(dc, ox, oy, 10, 1, 2, s, flipX, W, bandMain);
                    PxFlip(dc, ox, oy, 1, 2, s, flipX, W, bandMain);
                    PxFlip(dc, ox, oy, 12, 2, s, flipX, W, bandMain);

                    // Plush foam ear cushions hugging left & right temples (cols 1 & 12, rows 3..5)
                    for (int r = 3; r <= 5; r++)
                    {
                        PxFlip(dc, ox, oy, 1, r, s, flipX, W, cupPad);
                        PxFlip(dc, ox, oy, 12, r, s, flipX, W, cupPad);
                    }

                    // Outer pastel earcup shells + pulsing glowing LED core (cols 0 & 13, rows 3..5)
                    PxFlip(dc, ox, oy, 0, 3, s, flipX, W, cupShell);
                    PxFlip(dc, ox, oy, 0, 5, s, flipX, W, cupShell);
                    PxFlip(dc, ox, oy, 13, 3, s, flipX, W, cupShell);
                    PxFlip(dc, ox, oy, 13, 5, s, flipX, W, cupShell);

                    Color activeLed = (glowPulse > 0.88) ? cupCore : cupGlow;
                    PxFlip(dc, ox, oy, 0, 4, s, flipX, W, activeLed);
                    PxFlip(dc, ox, oy, 13, 4, s, flipX, W, activeLed);
                    break;
                }
            }
        }

        /// <summary>
        /// Draws mouthwateringly cute pixel snacks sitting on floorY (scale ~s * 0.85),
        /// visibly shrinking across biteStage (0 = full snack, 1 = half eaten, 2 = cute last bite).
        /// </summary>
        public static void DrawSnackProp(
            DrawingContext dc,
            double cx,
            double floorY,
            double s,
            SnackKind kind,
            int biteStage,
            double animTime)
        {
            if (kind == SnackKind.None || biteStage >= 3) return;
            if (biteStage < 0) biteStage = 0;

            double ss = Math.Max(2.0, s * 0.85);
            double shadowScale = (biteStage == 0) ? 1.0 : ((biteStage == 1) ? 0.72 : 0.45);
            double shadowCx = cx;
            if (kind == SnackKind.Strawberry && biteStage > 0)
            {
                shadowCx = cx - 1.0 * ss;
            }
            else if (kind == SnackKind.DriedFish && biteStage == 1)
            {
                shadowCx = cx + 2.0 * ss;
            }
            else if (kind == SnackKind.DriedFish && biteStage >= 2)
            {
                shadowCx = cx + 3.0 * ss;
            }

            dc.DrawEllipse(
                PixelArt.GetBrush(Color.FromArgb(68, 10, 12, 22)),
                null,
                new Point(shadowCx, floorY + 0.5),
                3.8 * ss * shadowScale,
                0.85 * ss);

            switch (kind)
            {
                case SnackKind.Strawberry:
                {
                    // Plump red berry with tiny cream pixel seeds and bright green leafy crown (7x7)
                    Color leafDark  = Color.FromRgb(38, 174, 86);
                    Color leafMain  = Color.FromRgb(74, 222, 114);
                    Color leafHi    = Color.FromRgb(152, 248, 166);
                    Color berryHi   = Color.FromRgb(255, 118, 134);
                    Color berryMain = Color.FromRgb(242, 56, 78);
                    Color berryDark = Color.FromRgb(192, 32, 54);
                    Color seedCream = Color.FromRgb(255, 242, 198);
                    Color biteFlesh = Color.FromRgb(255, 212, 218);

                    double ox = Math.Round(cx - 3.5 * ss);
                    double oy = Math.Round(floorY - 7.0 * ss);

                    if (biteStage == 0)
                    {
                        // Full plump strawberry
                        Px(dc, ox, oy, 2, 0, ss, leafDark);
                        Px(dc, ox, oy, 3, 0, ss, leafMain);
                        Px(dc, ox, oy, 4, 0, ss, leafDark);
                        HBar(dc, ox, oy, 1, 1, 5, ss, leafMain);
                        Px(dc, ox, oy, 3, 1, ss, leafHi);

                        HBar(dc, ox, oy, 1, 2, 5, ss, berryMain);
                        Px(dc, ox, oy, 1, 2, ss, berryHi);
                        HBar(dc, ox, oy, 0, 3, 7, ss, berryMain);
                        Px(dc, ox, oy, 0, 3, ss, berryHi);
                        HBar(dc, ox, oy, 0, 4, 7, ss, berryMain);
                        Px(dc, ox, oy, 6, 4, ss, berryDark);
                        HBar(dc, ox, oy, 1, 5, 5, ss, berryMain);
                        Px(dc, ox, oy, 5, 5, ss, berryDark);
                        HBar(dc, ox, oy, 2, 6, 3, ss, berryDark);

                        // Crisp tiny cream pixel seeds
                        Px(dc, ox, oy, 2, 3, ss, seedCream);
                        Px(dc, ox, oy, 4, 3, ss, seedCream);
                        Px(dc, ox, oy, 3, 4, ss, seedCream);
                        Px(dc, ox, oy, 2, 5, ss, seedCream);
                        Px(dc, ox, oy, 4, 5, ss, seedCream);
                    }
                    else if (biteStage == 1)
                    {
                        // Half-eaten strawberry with cute curved bite mark & pale-pink flesh edge
                        Px(dc, ox, oy, 2, 0, ss, leafDark);
                        Px(dc, ox, oy, 3, 0, ss, leafMain);
                        HBar(dc, ox, oy, 1, 1, 2, ss, leafMain);

                        Px(dc, ox, oy, 1, 2, ss, berryHi);
                        Px(dc, ox, oy, 2, 2, ss, biteFlesh);
                        HBar(dc, ox, oy, 0, 3, 3, ss, berryMain);
                        Px(dc, ox, oy, 0, 3, ss, berryHi);
                        Px(dc, ox, oy, 3, 3, ss, biteFlesh);
                        HBar(dc, ox, oy, 0, 4, 4, ss, berryMain);
                        Px(dc, ox, oy, 4, 4, ss, biteFlesh);
                        HBar(dc, ox, oy, 1, 5, 4, ss, berryMain);
                        Px(dc, ox, oy, 4, 5, ss, berryDark);
                        HBar(dc, ox, oy, 2, 6, 2, ss, berryDark);

                        Px(dc, ox, oy, 2, 3, ss, seedCream);
                        Px(dc, ox, oy, 3, 4, ss, seedCream);
                        Px(dc, ox, oy, 2, 5, ss, seedCream);
                    }
                    else
                    {
                        // Cute last bite resting on floorY + tiny berry crumb
                        HBar(dc, ox, oy, 2, 4, 2, ss, biteFlesh);
                        Px(dc, ox, oy, 1, 5, ss, berryMain);
                        Px(dc, ox, oy, 2, 5, ss, seedCream);
                        Px(dc, ox, oy, 3, 5, ss, berryDark);
                        HBar(dc, ox, oy, 2, 6, 2, ss, berryDark);
                        // Tiny leftover crumb
                        dc.DrawRectangle(
                            PixelArt.GetBrush(seedCream),
                            null,
                            new Rect(Math.Round(ox + 5.2 * ss), Math.Round(oy + 6.4 * ss), Math.Max(1.5, ss * 0.6), Math.Max(1.5, ss * 0.6)));
                    }
                    break;
                }

                case SnackKind.MilkTea:
                {
                    // Cute creamy-caramel cup with dark boba pearls at bottom, white lid, and diagonal pixel straw (7x9)
                    Color strawMain = Color.FromRgb(255, 132, 178);
                    Color strawHi   = Color.FromRgb(255, 198, 222);
                    Color lidHi     = Color.FromRgb(255, 255, 255);
                    Color lidShade  = Color.FromRgb(218, 226, 240);
                    Color cupGlass  = Color.FromRgb(198, 216, 238);
                    Color teaFoam   = Color.FromRgb(248, 222, 184);
                    Color teaMain   = Color.FromRgb(226, 174, 118);
                    Color teaDark   = Color.FromRgb(192, 134, 78);
                    Color bobaDark  = Color.FromRgb(42, 26, 22);

                    double ox = Math.Round(cx - 3.5 * ss);
                    double oy = Math.Round(floorY - 9.0 * ss);

                    if (biteStage == 0)
                    {
                        // Diagonal pixel straw poking out of the white lid
                        Px(dc, ox, oy, 5, 0, ss, strawHi);
                        Px(dc, ox, oy, 4, 1, ss, strawMain);

                        // Crisp white dome lid & rim
                        HBar(dc, ox, oy, 1, 2, 5, ss, lidHi);
                        Px(dc, ox, oy, 3, 2, ss, strawMain);
                        HBar(dc, ox, oy, 0, 3, 7, ss, lidShade);
                        HBar(dc, ox, oy, 1, 3, 5, ss, lidHi);

                        // Creamy-caramel milk tea body
                        HBar(dc, ox, oy, 1, 4, 5, ss, teaFoam);
                        Px(dc, ox, oy, 1, 4, ss, lidHi, 0.75);
                        HBar(dc, ox, oy, 1, 5, 5, ss, teaMain);
                        Px(dc, ox, oy, 1, 5, ss, teaFoam);
                        Px(dc, ox, oy, 5, 5, ss, teaDark);
                        HBar(dc, ox, oy, 1, 6, 5, ss, teaMain);
                        Px(dc, ox, oy, 5, 6, ss, teaDark);
                        HBar(dc, ox, oy, 1, 7, 5, ss, teaDark);
                        Px(dc, ox, oy, 1, 7, ss, teaMain);
                        HBar(dc, ox, oy, 2, 8, 3, ss, teaDark);

                        // Chewy dark boba pearls nestled at the bottom!
                        Px(dc, ox, oy, 2, 7, ss, bobaDark);
                        Px(dc, ox, oy, 4, 7, ss, bobaDark);
                        Px(dc, ox, oy, 3, 8, ss, bobaDark);
                    }
                    else if (biteStage == 1)
                    {
                        // Half-sipped milk tea: visibly lower level, translucent upper cup + straw inside
                        Px(dc, ox, oy, 5, 1, ss, strawHi);
                        Px(dc, ox, oy, 4, 2, ss, strawMain);

                        HBar(dc, ox, oy, 0, 3, 7, ss, lidShade);
                        HBar(dc, ox, oy, 1, 3, 5, ss, lidHi);
                        Px(dc, ox, oy, 3, 3, ss, strawMain);

                        // Translucent empty upper cup walls + inner straw
                        Px(dc, ox, oy, 1, 4, ss, cupGlass, 0.75);
                        Px(dc, ox, oy, 5, 4, ss, cupGlass, 0.75);
                        Px(dc, ox, oy, 3, 4, ss, strawMain, 0.75);
                        Px(dc, ox, oy, 1, 5, ss, cupGlass, 0.75);
                        Px(dc, ox, oy, 5, 5, ss, cupGlass, 0.75);
                        Px(dc, ox, oy, 3, 5, ss, strawMain, 0.65);

                        // Remaining lower half of creamy caramel milk tea + boba pearls
                        HBar(dc, ox, oy, 1, 6, 5, ss, teaFoam);
                        HBar(dc, ox, oy, 1, 7, 5, ss, teaMain);
                        Px(dc, ox, oy, 5, 7, ss, teaDark);
                        HBar(dc, ox, oy, 2, 8, 3, ss, teaDark);

                        Px(dc, ox, oy, 2, 7, ss, bobaDark);
                        Px(dc, ox, oy, 4, 7, ss, bobaDark);
                        Px(dc, ox, oy, 3, 8, ss, bobaDark);
                    }
                    else
                    {
                        // Cute last sip: mini lower cup stub with the last 2 chewy boba pearls
                        Px(dc, ox, oy, 4, 4, ss, strawHi);
                        Px(dc, ox, oy, 3, 5, ss, strawMain);
                        Px(dc, ox, oy, 1, 5, ss, cupGlass, 0.75);
                        Px(dc, ox, oy, 5, 5, ss, cupGlass, 0.75);
                        Px(dc, ox, oy, 1, 6, ss, cupGlass, 0.75);
                        Px(dc, ox, oy, 5, 6, ss, cupGlass, 0.75);
                        Px(dc, ox, oy, 3, 6, ss, strawMain, 0.65);
                        HBar(dc, ox, oy, 1, 7, 5, ss, teaMain);
                        Px(dc, ox, oy, 1, 7, ss, teaFoam);
                        HBar(dc, ox, oy, 2, 8, 3, ss, teaDark);
                        Px(dc, ox, oy, 2, 8, ss, bobaDark);
                        Px(dc, ox, oy, 4, 8, ss, bobaDark);
                    }
                    break;
                }

                case SnackKind.DriedFish:
                {
                    // Golden toasted pixel fish snack with forked tail fin (9x5)
                    Color fishHi    = Color.FromRgb(255, 228, 148);
                    Color fishMain  = Color.FromRgb(242, 178, 78);
                    Color fishToast = Color.FromRgb(204, 126, 44);
                    Color fishDeep  = Color.FromRgb(148, 82, 28);
                    Color fishEye   = Color.FromRgb(42, 28, 22);

                    double ox = Math.Round(cx - 4.5 * ss);
                    double oy = Math.Round(floorY - 5.0 * ss);

                    if (biteStage == 0)
                    {
                        // Full crispy toasted golden fish + forked tail fin
                        Px(dc, ox, oy, 2, 0, ss, fishDeep);
                        HBar(dc, ox, oy, 3, 0, 2, ss, fishToast);
                        Px(dc, ox, oy, 5, 0, ss, fishDeep);
                        Px(dc, ox, oy, 8, 0, ss, fishToast);

                        HBar(dc, ox, oy, 1, 1, 8, ss, fishMain);
                        Px(dc, ox, oy, 2, 1, ss, fishHi);
                        Px(dc, ox, oy, 4, 1, ss, fishToast);
                        Px(dc, ox, oy, 7, 1, ss, fishToast);

                        HBar(dc, ox, oy, 0, 2, 8, ss, fishMain);
                        Px(dc, ox, oy, 1, 2, ss, fishEye);
                        Px(dc, ox, oy, 2, 2, ss, fishHi);
                        Px(dc, ox, oy, 5, 2, ss, fishToast);

                        HBar(dc, ox, oy, 1, 3, 8, ss, fishMain);
                        HBar(dc, ox, oy, 2, 3, 2, ss, fishHi);
                        Px(dc, ox, oy, 7, 3, ss, fishToast);

                        Px(dc, ox, oy, 2, 4, ss, fishMain);
                        Px(dc, ox, oy, 3, 4, ss, fishHi);
                        Px(dc, ox, oy, 4, 4, ss, fishMain);
                        Px(dc, ox, oy, 5, 4, ss, fishDeep);
                        Px(dc, ox, oy, 8, 4, ss, fishToast);
                    }
                    else if (biteStage == 1)
                    {
                        // Half-eaten dried fish: front head half chomped off, back half & forked tail remain!
                        Px(dc, ox, oy, 4, 0, ss, fishToast);
                        Px(dc, ox, oy, 5, 0, ss, fishDeep);
                        Px(dc, ox, oy, 8, 0, ss, fishToast);

                        HBar(dc, ox, oy, 4, 1, 5, ss, fishMain);
                        Px(dc, ox, oy, 4, 1, ss, fishToast);
                        Px(dc, ox, oy, 7, 1, ss, fishToast);

                        HBar(dc, ox, oy, 5, 2, 3, ss, fishMain);
                        Px(dc, ox, oy, 5, 2, ss, fishToast);

                        HBar(dc, ox, oy, 4, 3, 5, ss, fishMain);
                        Px(dc, ox, oy, 7, 3, ss, fishToast);

                        Px(dc, ox, oy, 5, 4, ss, fishDeep);
                        Px(dc, ox, oy, 8, 4, ss, fishToast);
                        // Tiny toasted crumb
                        dc.DrawRectangle(
                            PixelArt.GetBrush(fishHi),
                            null,
                            new Rect(Math.Round(ox + 2.2 * ss), Math.Round(oy + 4.3 * ss), Math.Max(1.5, ss * 0.6), Math.Max(1.5, ss * 0.6)));
                    }
                    else
                    {
                        // Cute last crunchy bite: just the golden forked tail fin!
                        Px(dc, ox, oy, 7, 1, ss, fishToast);
                        Px(dc, ox, oy, 8, 1, ss, fishMain);
                        Px(dc, ox, oy, 6, 2, ss, fishHi);
                        Px(dc, ox, oy, 7, 2, ss, fishMain);
                        Px(dc, ox, oy, 7, 3, ss, fishToast);
                        Px(dc, ox, oy, 8, 3, ss, fishMain);
                        Px(dc, ox, oy, 8, 4, ss, fishToast);
                        // Tiny toasted crumb
                        dc.DrawRectangle(
                            PixelArt.GetBrush(fishHi),
                            null,
                            new Rect(Math.Round(ox + 4.4 * ss), Math.Round(oy + 4.3 * ss), Math.Max(1.5, ss * 0.6), Math.Max(1.5, ss * 0.6)));
                    }
                    break;
                }
            }

            // Subtle appetizing sparkle pulse when snack is still fresh (biteStage == 0)
            if (biteStage == 0)
            {
                double twinkle = Math.Sin(animTime * 4.5);
                if (twinkle > 0.68)
                {
                    double a = (twinkle - 0.68) / 0.32;
                    double sparkleHeight = (kind == SnackKind.MilkTea) ? 8.6 : ((kind == SnackKind.Strawberry) ? 6.8 : 4.8);
                    double sx = Math.Round(cx + 3.2 * ss);
                    double sy = Math.Round(floorY - sparkleHeight * ss);
                    double p = Math.Max(1.2, Math.Round(ss * 0.45));
                    var tb = PixelArt.GetBrush(Color.FromArgb((byte)(230 * a), 255, 252, 224));
                    dc.DrawRectangle(tb, null, new Rect(sx, sy - p, p, p * 3.0));
                    dc.DrawRectangle(tb, null, new Rect(sx - p, sy, p * 3.0, p));
                }
            }
        }
    }
}
