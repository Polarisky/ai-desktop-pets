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
        public bool FromLeft; // true = moving right toward left flank; false = moving left toward right flank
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
    /// Multi-scene choreography engine supporting 2, 3, OR all 4 AI pets simultaneously!
    /// Defaults to BugBattle first, rotating smoothly across enabled scenes every ~20 seconds.
    /// </summary>
    public class SynergyTheatre
    {
        private const double SceneDurationSec = 20.0;

        public SynergyScene ActiveScene { get; private set; }
        public SynergyScene? ForcedScene { get; set; }
        public bool IsStackingNow { get; private set; }
        public Action OnBugDefeated { get; set; }
        public Action OnRocketLaunched { get; set; }

        private double _sceneElapsed;
        private int _rotationStep;
        private bool _wasActive;

        // Bug Battle state (left & right flank knight squads!)
        private readonly List<BattleEnemy> _enemies = new List<BattleEnemy>();
        private double _enemySpawnTimer;
        private double _leftSwingProgress;
        private double _rightSwingProgress;
        private double _leftAttackCooldown;
        private double _rightAttackCooldown;

        // Rocket Build state
        private double _rocketProgress;
        private double _rocketLaunchLift;
        private bool _rocketLaunching;
        private double _rocketSparkTimer;

        // Token Ping-Pong state
        private double _ballT;       // 0 = leftmost pet, 1 = rightmost pet
        private int _ballDir = 1;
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
            _leftSwingProgress = 0;
            _rightSwingProgress = 0;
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
            IList<PetEntity> pets,
            Action<double, double, string, string, Color, double> emitParticle,
            double?[] targetXs,
            bool?[] faceRights)
        {
            int n = pets.Count;
            for (int i = 0; i < n; i++)
            {
                targetXs[i] = null;
                faceRights[i] = null;
            }
            IsStackingNow = false;
            if (n < 2) return;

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
                    UpdateBugBattle(dt, stageWidth, floorY, midX, s, pets, emitParticle, targetXs, faceRights);
                    break;

                case SynergyScene.RocketBuild:
                    UpdateRocketBuild(dt, floorY, midX, maxHalfSpan, s, pets, emitParticle, targetXs, faceRights);
                    break;

                case SynergyScene.ObsidianAlchemy:
                    UpdateAlchemy(dt, floorY, midX, maxHalfSpan, s, pets, emitParticle, targetXs, faceRights);
                    break;

                case SynergyScene.TokenPingPong:
                    UpdatePingPong(dt, floorY, midX, maxHalfSpan, s, pets, emitParticle, targetXs, faceRights);
                    break;

                case SynergyScene.SideBySideCoding:
                    AssignTwoSidedFormation(n, midX, maxHalfSpan, s, 13.5 * s, 17.5 * s, true, targetXs, faceRights);
                    break;

                case SynergyScene.PlayfulStacking:
                    {
                        IsStackingNow = true;
                        bool faceRight = (_rotationStep % 2 == 0);
                        for (int i = 0; i < n; i++)
                        {
                            targetXs[i] = midX;
                            faceRights[i] = faceRight;
                        }

                        // Build a crisp 2, 3, or 4-tier Pixel Pet Tower in the center!
                        // Rotate bottom-to-top order smoothly on each rotation step.
                        PetEntity basePet = pets[_rotationStep % n];
                        bool allAligned = true;
                        for (int i = 0; i < n; i++)
                        {
                            if (Math.Abs(pets[i].X - basePet.X) >= 5.0 * s) { allAligned = false; break; }
                        }
                        if (allAligned)
                        {
                            for (int tier = 0; tier < n; tier++)
                            {
                                PetEntity p = pets[(_rotationStep + tier) % n];
                                p.StackTier = tier;
                                p.IsStackedOnPartner = (tier > 0);
                                p.HasPartnerStackedOnMe = (tier < n - 1);
                                if (tier > 0)
                                {
                                    double stackHeight = tier * 8.1 * s;
                                    p.Elevation += (stackHeight - p.Elevation) * Math.Min(1.0, dt * 14.0);
                                }
                            }
                        }
                    }
                    break;
            }
        }

        private static void AssignTwoSidedFormation(
            int n, double midX, double maxHalfSpan, double s,
            double innerOffset, double stepSpacing, bool faceInward,
            double?[] targetXs, bool?[] faceRights)
        {
            int leftCount = n / 2;
            int rightCount = n - leftCount;

            for (int i = 0; i < leftCount; i++)
            {
                int rankFromCenter = (leftCount - 1) - i; // 0 = innermost left, 1 = outer left
                double offset = Math.Min(maxHalfSpan, innerOffset + rankFromCenter * stepSpacing);
                targetXs[i] = midX - offset;
                faceRights[i] = faceInward;
            }
            for (int j = 0; j < rightCount; j++)
            {
                int idx = leftCount + j;
                double offset = Math.Min(maxHalfSpan, innerOffset + j * stepSpacing);
                targetXs[idx] = midX + offset;
                faceRights[idx] = !faceInward;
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
            ActiveScene = enabled[_rotationStep % enabled.Count];
        }

        private void InitSceneState()
        {
            _enemies.Clear();
            _ballTrail.Clear();
            _enemySpawnTimer = 0.25;
            _leftSwingProgress = 0;
            _rightSwingProgress = 0;
            _leftAttackCooldown = 0;
            _rightAttackCooldown = 0;
            _rocketProgress = 0.12;
            _rocketLaunchLift = 0;
            _rocketLaunching = false;
            _ballT = 0.15;
            _ballDir = 1;
        }

        private void UpdateBugBattle(
            double dt, double stageWidth, double floorY, double midX, double s,
            IList<PetEntity> pets,
            Action<double, double, string, string, Color, double> emitParticle,
            double?[] targetXs, bool?[] faceRights)
        {
            int n = pets.Count;
            double maxHalfSpan = Math.Max(10.0 * s, midX - 11.5 * s);
            // Back-to-back knight squad guarding left & right flanks!
            AssignTwoSidedFormation(n, midX, maxHalfSpan, s, 9.5 * s, 17.5 * s, false, targetXs, faceRights);

            if (_leftSwingProgress > 0)
            {
                _leftSwingProgress += dt * 3.0;
                if (_leftSwingProgress >= 1.0) _leftSwingProgress = 0;
            }
            if (_rightSwingProgress > 0)
            {
                _rightSwingProgress += dt * 3.0;
                if (_rightSwingProgress >= 1.0) _rightSwingProgress = 0;
            }
            if (_leftAttackCooldown > 0) _leftAttackCooldown -= dt;
            if (_rightAttackCooldown > 0) _rightAttackCooldown -= dt;

            int maxEnemies = (n >= 3) ? 5 : 4;
            _enemySpawnTimer -= dt;
            if (_enemySpawnTimer <= 0 && _enemies.Count < maxEnemies)
            {
                _enemySpawnTimer = (n >= 3 ? 0.85 : 1.05) + _rng.NextDouble() * 0.65;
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

            PetEntity leftVanguard = pets[0];
            PetEntity rightVanguard = pets[n - 1];
            double attackRange = 13.5 * s;

            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                var en = _enemies[i];
                if (en.HitFlashTimer > 0) en.HitFlashTimer -= dt;

                PetEntity defender = en.FromLeft ? leftVanguard : rightVanguard;
                double stopDist = 9.5 * s;
                double dist = Math.Abs(defender.X - en.X);

                if (dist > stopDist)
                {
                    en.X += (en.FromLeft ? 1 : -1) * en.Speed * dt;
                }

                if (dist <= attackRange)
                {
                    bool canStrike = en.FromLeft ? (_leftAttackCooldown <= 0) : (_rightAttackCooldown <= 0);
                    if (canStrike)
                    {
                        int leftCount = n / 2;
                        if (en.FromLeft)
                        {
                            _leftSwingProgress = 0.05;
                            _leftAttackCooldown = 0.50;
                            for (int k = 0; k < leftCount; k++) pets[k].TriggerSquash(1.16);
                        }
                        else
                        {
                            _rightSwingProgress = 0.05;
                            _rightAttackCooldown = 0.50;
                            for (int k = leftCount; k < n; k++) pets[k].TriggerSquash(1.16);
                        }

                        en.Hp--;
                        en.HitFlashTimer = 0.16;
                        en.X += (en.FromLeft ? -1 : 1) * 4.5 * s;

                        Color hitCol = AgentRegistry.GetAuraColor(defender.Kind, AuraTheme.ObsidianClassic);
                        emitParticle(en.X, floorY - 5.5 * s, "star", "", hitCol, Math.Max(1.6, s * 0.5));

                        if (en.Hp <= 0)
                        {
                            if (OnBugDefeated != null) OnBugDefeated();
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
            IList<PetEntity> pets,
            Action<double, double, string, string, Color, double> emitParticle,
            double?[] targetXs, bool?[] faceRights)
        {
            AssignTwoSidedFormation(pets.Count, midX, maxHalfSpan, s, 13.0 * s, 17.5 * s, true, targetXs, faceRights);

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
                    for (int i = 0; i < pets.Count; i++) pets[i].Jump(130.0);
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
            IList<PetEntity> pets,
            Action<double, double, string, string, Color, double> emitParticle,
            double?[] targetXs, bool?[] faceRights)
        {
            AssignTwoSidedFormation(pets.Count, midX, maxHalfSpan, s, 13.5 * s, 17.5 * s, true, targetXs, faceRights);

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
            IList<PetEntity> pets,
            Action<double, double, string, string, Color, double> emitParticle,
            double?[] targetXs, bool?[] faceRights)
        {
            int n = pets.Count;
            AssignTwoSidedFormation(n, midX, maxHalfSpan, s, (n <= 2 ? 17.5 : 14.5) * s, 17.5 * s, true, targetXs, faceRights);

            PetEntity leftOuter = pets[0];
            PetEntity rightOuter = pets[n - 1];

            _ballT += _ballDir * dt * 1.45;
            if (_ballT >= 1.0)
            {
                _ballT = 1.0;
                _ballDir = -1;
                rightOuter.TriggerSquash(1.22);
                emitParticle(rightOuter.X - 5.0 * s, floorY - 6.5 * s, "star", "", AgentRegistry.GetAuraColor(rightOuter.Kind, AuraTheme.ObsidianClassic), Math.Max(1.5, s * 0.48));
            }
            else if (_ballT <= 0.0)
            {
                _ballT = 0.0;
                _ballDir = 1;
                leftOuter.TriggerSquash(1.22);
                emitParticle(leftOuter.X + 5.0 * s, floorY - 6.5 * s, "star", "", AgentRegistry.GetAuraColor(leftOuter.Kind, AuraTheme.ObsidianClassic), Math.Max(1.5, s * 0.48));
            }

            _ballTrailTimer += dt;
            if (_ballTrailTimer >= 0.03)
            {
                _ballTrailTimer = 0;
                Point bp = ComputeBallPos(leftOuter.X, rightOuter.X, floorY, s);
                _ballTrail.Add(new TrailDot
                {
                    X = bp.X,
                    Y = bp.Y,
                    Color = (_ballDir > 0) ? AgentRegistry.GetAuraColor(leftOuter.Kind, AuraTheme.ObsidianClassic) : AgentRegistry.GetAuraColor(rightOuter.Kind, AuraTheme.ObsidianClassic),
                    Life = 0.26
                });
            }
            for (int i = _ballTrail.Count - 1; i >= 0; i--)
            {
                _ballTrail[i].Life -= dt;
                if (_ballTrail[i].Life <= 0) _ballTrail.RemoveAt(i);
            }
        }

        private Point ComputeBallPos(double leftX, double rightX, double floorY, double s)
        {
            double x1 = leftX + 6.5 * s;
            double x2 = rightX - 6.5 * s;
            double bx = x1 + (x2 - x1) * _ballT;
            double arc = Math.Sin(_ballT * Math.PI) * 10.5 * s;
            double by = floorY - 5.5 * s - arc;
            return new Point(bx, by);
        }

        public void RenderBehindPets(DrawingContext dc, double stageWidth, double floorY, double s, IList<PetEntity> pets, double animTime)
        {
            if (pets.Count < 2) return;
            double midX = stageWidth * 0.5;

            if (ActiveScene == SynergyScene.RocketBuild)
            {
                PixelArtExtras.DrawPixelRocket(dc, midX, floorY, s, _rocketProgress, _rocketLaunchLift, animTime);
            }
            else if (ActiveScene == SynergyScene.ObsidianAlchemy)
            {
                PixelArt.DrawFloorAura(dc, midX, floorY + 1.0, 16.0 * s, 3.2 * s, VioletAura, 0.95, animTime, true);
                PixelArt.DrawFloorAura(dc, midX, floorY + 1.0, 11.5 * s, 2.3 * s, GoldAura, 0.90, animTime * 1.4, false);
                PixelArtExtras.DrawAlchemyCrystal(dc, midX, floorY, s, animTime);
            }
            else if (ActiveScene == SynergyScene.SideBySideCoding)
            {
                for (int i = 0; i < pets.Count; i++)
                {
                    var p = pets[i];
                    double lx = p.FacingRight ? (p.X + 6.5 * s) : (p.X - 12.5 * s);
                    PixelArt.DrawMiniLaptop(dc, Math.Round(lx), Math.Round(floorY - 3.0 * s), s, (i % 2 == 1), animTime + i * 0.35);
                }
                DrawSynergyBeam(dc, pets[0], pets[pets.Count - 1], floorY, s, animTime);
            }
        }

        public void RenderInFrontOfPets(DrawingContext dc, double floorY, double s, IList<PetEntity> pets, double animTime)
        {
            int n = pets.Count;
            if (n < 2) return;
            int leftCount = n / 2;

            if (ActiveScene == SynergyScene.BugBattle)
            {
                for (int i = 0; i < n; i++)
                {
                    var p = pets[i];
                    double swing = (i < leftCount) ? _leftSwingProgress : _rightSwingProgress;
                    PixelArtExtras.DrawKnightGear(dc, p.X, floorY - p.Elevation, s, p.FacingRight, p.Kind, swing, animTime);
                }

                for (int i = 0; i < _enemies.Count; i++)
                {
                    var en = _enemies[i];
                    PixelArtExtras.DrawBugEnemy(dc, en.X, floorY, s, en.Kind, en.FromLeft, en.HitFlashTimer > 0, animTime);
                }
            }
            else if (ActiveScene == SynergyScene.RocketBuild)
            {
                for (int i = 0; i < n; i++)
                {
                    var p = pets[i];
                    PixelArtExtras.DrawHardHat(dc, p.X, floorY - p.Elevation, s);
                }
            }
            else if (ActiveScene == SynergyScene.ObsidianAlchemy)
            {
                for (int i = 0; i < n; i++)
                {
                    var p = pets[i];
                    PixelArtExtras.DrawWizardHat(dc, p.X, floorY - p.Elevation, s, (i % 2 == 1));
                }
            }
            else if (ActiveScene == SynergyScene.TokenPingPong)
            {
                for (int i = 0; i < _ballTrail.Count; i++)
                {
                    var td = _ballTrail[i];
                    double a = Math.Max(0.05, td.Life / 0.26);
                    Color tc = Color.FromArgb((byte)(180 * a), td.Color.R, td.Color.G, td.Color.B);
                    double sz = Math.Max(2.0, s * 0.75 * a);
                    dc.DrawRectangle(PixelArt.GetBrush(tc), null, new Rect(Math.Round(td.X - sz * 0.5), Math.Round(td.Y - sz * 0.5), sz, sz));
                }
                Point bp = ComputeBallPos(pets[0].X, pets[n - 1].X, floorY, s);
                PixelArtExtras.DrawTokenBall(dc, bp.X, bp.Y, s, _ballDir > 0);
            }
        }

        private static void DrawSynergyBeam(DrawingContext dc, PetEntity left, PetEntity right, double floorY, double s, double animTime)
        {
            double x1 = left.X + 4.0 * s;
            double x2 = right.X - 4.0 * s;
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
