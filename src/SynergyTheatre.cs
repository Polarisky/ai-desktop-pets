using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace AiDesktopPets
{
    public class BattleEnemy
    {
        public double X;
        public double Speed;
        public bool FromLeft; // true = moving right toward Cat; false = moving left toward Dragon
        public int Kind;      // 0 = Bug Beetle, 1 = 404 Ghost, 2 = Glitch Slime
        public int Hp;
        public double HitFlashTimer;
    }

    public class TrailDot
    {
        public double X;
        public double Y;
        public Color Color;
        public double Life;
    }

    /// <summary>
    /// Multi-scene choreography engine when Antigravity (Cat) & Codex (Dragon) work simultaneously.
    /// Defaults to BugBattle first, rotating smoothly across enabled scenes every ~20 seconds!
    /// </summary>
    public class SynergyTheatre
    {
        private const double SceneDurationSec = 20.0;

        public SynergyScene ActiveScene { get; private set; }
        public SynergyScene? ForcedScene { get; set; }
        public bool IsStackingNow { get; private set; }
        public bool DragonOnTop { get; private set; }
        public Action OnBugDefeated { get; set; }
        public Action OnRocketLaunched { get; set; }

        private double _sceneElapsed;
        private int _rotationStep;
        private bool _wasActive;

        // Bug Battle state
        private readonly List<BattleEnemy> _enemies = new List<BattleEnemy>();
        private double _enemySpawnTimer;
        private double _catSwingProgress;
        private double _dragonSwingProgress;
        private double _catAttackCooldown;
        private double _dragonAttackCooldown;

        // Rocket Build state
        private double _rocketProgress;
        private double _rocketLaunchLift;
        private bool _rocketLaunching;
        private double _rocketSparkTimer;

        // Token Ping-Pong state
        private double _ballT;       // 0 = Cat side, 1 = Dragon side
        private int _ballDir = 1;    // +1 Cat->Dragon, -1 Dragon->Cat
        private readonly List<TrailDot> _ballTrail = new List<TrailDot>();
        private double _ballTrailTimer;

        private readonly Random _rng = new Random(777);

        private static readonly string[] BattlePopups = { "FIX!", "PASS", "-99", "0 BUG", "CLEAN" };
        private static readonly Color VioletAura = Color.FromRgb(162, 134, 255);
        private static readonly Color GoldAura   = Color.FromRgb(255, 206, 108);
        private static readonly Color SodaMint   = Color.FromRgb(94, 234, 212);

        public SynergyTheatre()
        {
            ActiveScene = SynergyScene.BugBattle;
        }

        public void Reset()
        {
            _wasActive = false;
            _sceneElapsed = 0;
            _rotationStep = 0;
            IsStackingNow = false;
            _enemies.Clear();
            _ballTrail.Clear();
            _catSwingProgress = 0;
            _dragonSwingProgress = 0;
            _rocketProgress = 0;
            _rocketLaunchLift = 0;
            _rocketLaunching = false;
        }

        public void Update(
            double dt,
            double stageWidth,
            double floorY,
            double s,
            AppSettings settings,
            PetEntity cat,
            PetEntity dragon,
            Action<double, double, string, string, Color, double> emitParticle,
            out double? catTargetX,
            out double? dragonTargetX,
            out bool? catFaceRight,
            out bool? dragonFaceRight)
        {
            catTargetX = null;
            dragonTargetX = null;
            catFaceRight = null;
            dragonFaceRight = null;
            IsStackingNow = false;

            if (!_wasActive)
            {
                _wasActive = true;
                _sceneElapsed = 0;
                _rotationStep = 0;
                PickSceneForStep(settings);
                InitSceneState();
            }

            if (ForcedScene.HasValue)
            {
                if (ActiveScene != ForcedScene.Value)
                {
                    ActiveScene = ForcedScene.Value;
                    InitSceneState();
                }
            }
            else
            {
                _sceneElapsed += dt;
                if (_sceneElapsed >= SceneDurationSec)
                {
                    _sceneElapsed = 0;
                    _rotationStep++;
                    PickSceneForStep(settings);
                    InitSceneState();
                }
                else if (!settings.IsSceneEnabled(ActiveScene))
                {
                    PickSceneForStep(settings);
                    InitSceneState();
                }
            }

            double midX = stageWidth * 0.5;
            double maxHalfSpan = Math.Max(10.0 * s, midX - 9.5 * s);

            switch (ActiveScene)
            {
                case SynergyScene.BugBattle:
                    UpdateBugBattle(dt, stageWidth, floorY, midX, s, cat, dragon, emitParticle,
                        out catTargetX, out dragonTargetX, out catFaceRight, out dragonFaceRight);
                    break;

                case SynergyScene.RocketBuild:
                    UpdateRocketBuild(dt, floorY, midX, maxHalfSpan, s, cat, dragon, emitParticle,
                        out catTargetX, out dragonTargetX, out catFaceRight, out dragonFaceRight);
                    break;

                case SynergyScene.ObsidianAlchemy:
                    UpdateAlchemy(dt, floorY, midX, maxHalfSpan, s, cat, dragon, emitParticle,
                        out catTargetX, out dragonTargetX, out catFaceRight, out dragonFaceRight);
                    break;

                case SynergyScene.TokenPingPong:
                    UpdatePingPong(dt, floorY, midX, maxHalfSpan, s, cat, dragon, emitParticle,
                        out catTargetX, out dragonTargetX, out catFaceRight, out dragonFaceRight);
                    break;

                case SynergyScene.SideBySideCoding:
                    {
                        double spacing = Math.Min(13.5 * s, maxHalfSpan * 0.72);
                        catTargetX = midX - spacing;
                        dragonTargetX = midX + spacing;
                        catFaceRight = true;
                        dragonFaceRight = false;
                    }
                    break;

                case SynergyScene.PlayfulStacking:
                    {
                        IsStackingNow = true;
                        DragonOnTop = (_rotationStep % 2 == 0);
                        catTargetX = midX;
                        dragonTargetX = midX;
                        catFaceRight = DragonOnTop;
                        dragonFaceRight = DragonOnTop;

                        if (Math.Abs(cat.X - dragon.X) < 4.0 * s)
                        {
                            PetEntity top = DragonOnTop ? dragon : cat;
                            PetEntity bottom = DragonOnTop ? cat : dragon;
                            top.IsStackedOnPartner = true;
                            bottom.HasPartnerStackedOnMe = true;
                            double stackHeight = 8.4 * s;
                            top.Elevation += (stackHeight - top.Elevation) * Math.Min(1.0, dt * 14.0);
                        }
                    }
                    break;
            }
        }

        private void PickSceneForStep(AppSettings settings)
        {
            var enabled = new List<SynergyScene>();
            for (int i = 0; i < 6; i++)
            {
                var sc = (SynergyScene)i;
                if (settings.IsSceneEnabled(sc)) enabled.Add(sc);
            }
            if (enabled.Count == 0)
            {
                ActiveScene = SynergyScene.BugBattle;
                return;
            }
            // Scene 0 in enabled list (BugBattle by default!) plays first, then cycles cleanly!
            ActiveScene = enabled[_rotationStep % enabled.Count];
        }

        private void InitSceneState()
        {
            _enemies.Clear();
            _ballTrail.Clear();
            _enemySpawnTimer = 0.25;
            _catSwingProgress = 0;
            _dragonSwingProgress = 0;
            _catAttackCooldown = 0;
            _dragonAttackCooldown = 0;
            _rocketProgress = 0.12;
            _rocketLaunchLift = 0;
            _rocketLaunching = false;
            _ballT = 0.15;
            _ballDir = 1;
        }

        private void UpdateBugBattle(
            double dt, double stageWidth, double floorY, double midX, double s,
            PetEntity cat, PetEntity dragon,
            Action<double, double, string, string, Color, double> emitParticle,
            out double? catTargetX, out double? dragonTargetX, out bool? catFaceRight, out bool? dragonFaceRight)
        {
            // Back-to-back heroic knights defending left & right flanks!
            double flankOffset = 9.0 * s;
            catTargetX = midX - flankOffset;
            dragonTargetX = midX + flankOffset;
            catFaceRight = false;   // Cat guards the LEFT side!
            dragonFaceRight = true; // Dragon guards the RIGHT side!

            // Advance active sword swing animations
            if (_catSwingProgress > 0)
            {
                _catSwingProgress += dt * 3.0;
                if (_catSwingProgress >= 1.0) _catSwingProgress = 0;
            }
            if (_dragonSwingProgress > 0)
            {
                _dragonSwingProgress += dt * 3.0;
                if (_dragonSwingProgress >= 1.0) _dragonSwingProgress = 0;
            }
            if (_catAttackCooldown > 0) _catAttackCooldown -= dt;
            if (_dragonAttackCooldown > 0) _dragonAttackCooldown -= dt;

            // Spawn fresh code-world enemies from both flanks (up to 4 active at once)
            _enemySpawnTimer -= dt;
            if (_enemySpawnTimer <= 0 && _enemies.Count < 4)
            {
                _enemySpawnTimer = 1.05 + _rng.NextDouble() * 0.75;
                bool fromLeft = (_enemies.Count % 2 == 0) ? (_rng.Next(2) == 0) : !(_enemies[_enemies.Count - 1].FromLeft);
                _enemies.Add(new BattleEnemy
                {
                    FromLeft = fromLeft,
                    X = fromLeft ? -4.0 * s : stageWidth + 4.0 * s,
                    Speed = (22.0 + _rng.NextDouble() * 14.0) * (s / 4.0),
                    Kind = _rng.Next(3),
                    Hp = 2,
                    HitFlashTimer = 0
                });
            }

            double attackRange = 13.5 * s;

            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                var en = _enemies[i];
                if (en.HitFlashTimer > 0) en.HitFlashTimer -= dt;

                PetEntity defender = en.FromLeft ? cat : dragon;
                double stopDist = 9.5 * s;
                double dist = Math.Abs(defender.X - en.X);

                if (dist > stopDist)
                {
                    en.X += (en.FromLeft ? 1 : -1) * en.Speed * dt;
                }

                // Trigger hero slash when enemy enters sword reach!
                if (dist <= attackRange)
                {
                    bool canStrike = en.FromLeft ? (_catAttackCooldown <= 0) : (_dragonAttackCooldown <= 0);
                    if (canStrike)
                    {
                        if (en.FromLeft)
                        {
                            _catSwingProgress = 0.05;
                            _catAttackCooldown = 0.52;
                            cat.TriggerSquash(1.16);
                        }
                        else
                        {
                            _dragonSwingProgress = 0.05;
                            _dragonAttackCooldown = 0.52;
                            dragon.TriggerSquash(1.16);
                        }

                        en.Hp--;
                        en.HitFlashTimer = 0.16;
                        // Knockback!
                        en.X += (en.FromLeft ? -1 : 1) * 4.5 * s;

                        Color hitCol = en.FromLeft ? VioletAura : GoldAura;
                        emitParticle(en.X, floorY - 5.5 * s, "star", "", hitCol, Math.Max(1.6, s * 0.5));

                        if (en.Hp <= 0)
                        {
                            if (OnBugDefeated != null) OnBugDefeated();
                            // Victory pixel burst + floating FIX!/PASS popup!
                            string pop = BattlePopups[_rng.Next(BattlePopups.Length)];
                            emitParticle(en.X, floorY - 8.5 * s, "text", pop, en.FromLeft ? Color.FromRgb(208, 186, 255) : Color.FromRgb(255, 224, 128), Math.Max(9.5, s * 2.5));
                            for (int k = 0; k < 4; k++)
                            {
                                emitParticle(en.X, floorY - 4.0 * s, "dot", "", (k % 2 == 0) ? hitCol : SodaMint, Math.Max(1.8, s * 0.55));
                            }
                            _enemies.RemoveAt(i);
                        }
                    }
                }
            }
        }

        private void UpdateRocketBuild(
            double dt, double floorY, double midX, double maxHalfSpan, double s,
            PetEntity cat, PetEntity dragon,
            Action<double, double, string, string, Color, double> emitParticle,
            out double? catTargetX, out double? dragonTargetX, out bool? catFaceRight, out bool? dragonFaceRight)
        {
            double spacing = Math.Min(13.5 * s, maxHalfSpan * 0.72);
            catTargetX = midX - spacing;
            dragonTargetX = midX + spacing;
            catFaceRight = true;
            dragonFaceRight = false;

            if (!_rocketLaunching)
            {
                _rocketProgress += dt * 0.14;
                _rocketSparkTimer += dt;
                if (_rocketSparkTimer >= 0.22)
                {
                    _rocketSparkTimer = 0;
                    double sparkY = floorY - (2.0 + _rocketProgress * 9.0) * s;
                    emitParticle(midX, sparkY, "star", "", (_rng.Next(2) == 0) ? GoldAura : VioletAura, Math.Max(1.5, s * 0.45));
                }

                if (_rocketProgress >= 1.0)
                {
                    _rocketProgress = 1.0;
                    _rocketLaunching = true;
                    _rocketLaunchLift = 0;
                    if (OnRocketLaunched != null) OnRocketLaunched();
                    cat.Jump(130.0);
                    dragon.Jump(130.0);
                    emitParticle(midX, floorY - 12.0 * s, "text", "DEPLOY!", SodaMint, Math.Max(10.0, s * 2.5));
                }
            }
            else
            {
                _rocketLaunchLift += (95.0 + _rocketLaunchLift * 2.4) * dt;
                _rocketSparkTimer += dt;
                if (_rocketSparkTimer >= 0.08)
                {
                    _rocketSparkTimer = 0;
                    emitParticle(midX, floorY - 2.0 * s, "dot", "", Color.FromRgb(255, 192, 92), Math.Max(1.8, s * 0.55));
                }
                if (_rocketLaunchLift > floorY + 30.0)
                {
                    _rocketLaunching = false;
                    _rocketProgress = 0.08;
                    _rocketLaunchLift = 0;
                }
            }
        }

        private void UpdateAlchemy(
            double dt, double floorY, double midX, double maxHalfSpan, double s,
            PetEntity cat, PetEntity dragon,
            Action<double, double, string, string, Color, double> emitParticle,
            out double? catTargetX, out double? dragonTargetX, out bool? catFaceRight, out bool? dragonFaceRight)
        {
            double spacing = Math.Min(14.0 * s, maxHalfSpan * 0.74);
            catTargetX = midX - spacing;
            dragonTargetX = midX + spacing;
            catFaceRight = true;
            dragonFaceRight = false;

            _rocketSparkTimer += dt;
            if (_rocketSparkTimer >= 0.24)
            {
                _rocketSparkTimer = 0;
                Color c = (_rng.Next(3) == 0) ? SodaMint : ((_rng.Next(2) == 0) ? VioletAura : GoldAura);
                emitParticle(midX + (_rng.NextDouble() - 0.5) * 10.0 * s, floorY - 10.0 * s, "star", "", c, Math.Max(1.5, s * 0.45));
            }
        }

        private void UpdatePingPong(
            double dt, double floorY, double midX, double maxHalfSpan, double s,
            PetEntity cat, PetEntity dragon,
            Action<double, double, string, string, Color, double> emitParticle,
            out double? catTargetX, out double? dragonTargetX, out bool? catFaceRight, out bool? dragonFaceRight)
        {
            double spacing = Math.Min(17.5 * s, maxHalfSpan * 0.88);
            catTargetX = midX - spacing;
            dragonTargetX = midX + spacing;
            catFaceRight = true;
            dragonFaceRight = false;

            _ballT += _ballDir * dt * 1.45;
            if (_ballT >= 1.0)
            {
                _ballT = 1.0;
                _ballDir = -1;
                dragon.TriggerSquash(1.22);
                emitParticle(dragon.X - 5.0 * s, floorY - 6.5 * s, "star", "", GoldAura, Math.Max(1.5, s * 0.48));
            }
            else if (_ballT <= 0.0)
            {
                _ballT = 0.0;
                _ballDir = 1;
                cat.TriggerSquash(1.22);
                emitParticle(cat.X + 5.0 * s, floorY - 6.5 * s, "star", "", VioletAura, Math.Max(1.5, s * 0.48));
            }

            // Record comet trail
            _ballTrailTimer += dt;
            if (_ballTrailTimer >= 0.03)
            {
                _ballTrailTimer = 0;
                Point bp = ComputeBallPos(cat.X, dragon.X, floorY, s);
                _ballTrail.Add(new TrailDot
                {
                    X = bp.X,
                    Y = bp.Y,
                    Color = (_ballDir > 0) ? VioletAura : GoldAura,
                    Life = 0.26
                });
            }
            for (int i = _ballTrail.Count - 1; i >= 0; i--)
            {
                _ballTrail[i].Life -= dt;
                if (_ballTrail[i].Life <= 0) _ballTrail.RemoveAt(i);
            }
        }

        private Point ComputeBallPos(double catX, double dragonX, double floorY, double s)
        {
            double x1 = catX + 6.5 * s;
            double x2 = dragonX - 6.5 * s;
            double bx = x1 + (x2 - x1) * _ballT;
            double arc = Math.Sin(_ballT * Math.PI) * 9.5 * s;
            double by = floorY - 5.5 * s - arc;
            return new Point(bx, by);
        }

        /// <summary>
        /// Renders background props / arena effects BEHIND the pets.
        /// </summary>
        public void RenderBehindPets(DrawingContext dc, double stageWidth, double floorY, double s, PetEntity cat, PetEntity dragon, double animTime)
        {
            double midX = stageWidth * 0.5;

            if (ActiveScene == SynergyScene.RocketBuild)
            {
                PixelArtExtras.DrawPixelRocket(dc, midX, floorY, s, _rocketProgress, _rocketLaunchLift, animTime);
            }
            else if (ActiveScene == SynergyScene.ObsidianAlchemy)
            {
                // Grand glowing Obsidian magic circle on the floor + floating prism crystal
                PixelArt.DrawFloorAura(dc, midX, floorY + 1.0, 16.0 * s, 3.2 * s, VioletAura, 0.95, animTime, true);
                PixelArt.DrawFloorAura(dc, midX, floorY + 1.0, 11.5 * s, 2.3 * s, GoldAura, 0.90, animTime * 1.4, false);
                PixelArtExtras.DrawAlchemyCrystal(dc, midX, floorY, s, animTime);
            }
            else if (ActiveScene == SynergyScene.SideBySideCoding)
            {
                double m = (cat.X + dragon.X) * 0.5;
                PixelArt.DrawMiniLaptop(dc, Math.Round(m - 6.8 * s), Math.Round(floorY - 3.0 * s), s, false, animTime);
                PixelArt.DrawMiniLaptop(dc, Math.Round(m + 0.8 * s), Math.Round(floorY - 3.0 * s), s, true, animTime + 0.4);
                DrawSynergyBeam(dc, cat, dragon, floorY, s, animTime);
            }
        }

        /// <summary>
        /// Renders knight armor/helmets/weapons, hard hats, wizard hats, enemies, and Token ball IN FRONT of pets!
        /// </summary>
        public void RenderInFrontOfPets(DrawingContext dc, double floorY, double s, PetEntity cat, PetEntity dragon, double animTime)
        {
            double catFootY = floorY - cat.Elevation;
            double dragonFootY = floorY - dragon.Elevation;

            if (ActiveScene == SynergyScene.BugBattle)
            {
                // Knight helmets, shields, and swinging pixel swords (themed to each pet's AgentKind)!
                PixelArtExtras.DrawKnightGear(dc, cat.X, catFootY, s, cat.FacingRight, cat.Kind, _catSwingProgress, animTime);
                PixelArtExtras.DrawKnightGear(dc, dragon.X, dragonFootY, s, dragon.FacingRight, dragon.Kind, _dragonSwingProgress, animTime);

                // Code-world enemies attacking from left & right!
                for (int i = 0; i < _enemies.Count; i++)
                {
                    var en = _enemies[i];
                    PixelArtExtras.DrawBugEnemy(dc, en.X, floorY, s, en.Kind, en.FromLeft, en.HitFlashTimer > 0, animTime);
                }
            }
            else if (ActiveScene == SynergyScene.RocketBuild)
            {
                PixelArtExtras.DrawHardHat(dc, cat.X, catFootY, s);
                PixelArtExtras.DrawHardHat(dc, dragon.X, dragonFootY, s);
            }
            else if (ActiveScene == SynergyScene.ObsidianAlchemy)
            {
                PixelArtExtras.DrawWizardHat(dc, cat.X, catFootY, s, false);
                PixelArtExtras.DrawWizardHat(dc, dragon.X, dragonFootY, s, true);
            }
            else if (ActiveScene == SynergyScene.TokenPingPong)
            {
                // Draw glowing comet trail + Token Energy Orb!
                for (int i = 0; i < _ballTrail.Count; i++)
                {
                    var td = _ballTrail[i];
                    double a = Math.Max(0.05, td.Life / 0.26);
                    Color tc = Color.FromArgb((byte)(180 * a), td.Color.R, td.Color.G, td.Color.B);
                    double sz = Math.Max(2.0, s * 0.75 * a);
                    dc.DrawRectangle(PixelArt.GetBrush(tc), null, new Rect(Math.Round(td.X - sz * 0.5), Math.Round(td.Y - sz * 0.5), sz, sz));
                }
                Point bp = ComputeBallPos(cat.X, dragon.X, floorY, s);
                PixelArtExtras.DrawTokenBall(dc, bp.X, bp.Y, s, _ballDir > 0);
            }
        }

        private static void DrawSynergyBeam(DrawingContext dc, PetEntity cat, PetEntity dragon, double floorY, double s, double animTime)
        {
            double x1 = cat.X + 4.0 * s;
            double x2 = dragon.X - 4.0 * s;
            if (x2 - x1 < 4.0 * s) return;

            double yBase = floorY - 5.5 * s;
            double midX = (x1 + x2) * 0.5;
            double wave = Math.Sin(animTime * 16.0) * 1.6 * s;

            var pen = PixelArt.GetPen(Color.FromArgb(185, 224, 198, 255), Math.Max(1.5, s * 0.45));
            dc.DrawLine(pen, new Point(x1, yBase), new Point(midX, yBase + wave));
            var pen2 = PixelArt.GetPen(Color.FromArgb(185, 255, 218, 130), Math.Max(1.5, s * 0.45));
            dc.DrawLine(pen2, new Point(midX, yBase + wave), new Point(x2, yBase));

            PixelArt.DrawPixelIcon(
                dc, midX, yBase + wave - 2.2 * s, Math.Max(1.5, s * 0.45),
                (((int)(animTime * 6)) % 2 == 0) ? "bolt" : "star",
                Color.FromRgb(255, 234, 148), 0.95);
        }
    }
}
