using System;
using System.Windows;

namespace AiDesktopPets
{
    public class PetEntity
    {
        public AgentKind Kind { get; private set; }
        public int SlotIndex { get; set; } // 0..3 horizontal lane slot
        public int StackTier { get; set; } // 0 = floor, 1..3 = stacked tower tier
        public string DisplayName { get { return L10n.AgentFullName(Kind); } }

        // Position in stage coordinates (center X on stage, elevation Y above floor >= 0)
        public double X { get; set; }
        public double Elevation { get; set; }
        public double Vx { get; set; }
        public double Vy { get; set; }

        // Damped-spring squash & stretch (1.0 = normal) + rhythmic dance tilt
        public double ScaleY { get; set; }
        public double ScaleYVel { get; set; }
        public double DanceTiltDeg { get; private set; }

        public bool FacingRight { get; set; }
        public PetActivity Activity { get; private set; }
        public string CurrentTool { get; set; }
        public bool IsStackedOnPartner { get; set; }
        public bool HasPartnerStackedOnMe { get; set; }
        public bool IsDualSynergy { get; set; }
        public bool IsMusicDancing { get; set; }

        // Autonomous idle state
        public bool IsLoafing { get; private set; }
        private double _idleSeconds;
        private double _wanderTargetX;
        private double _wanderPauseTimer;
        private bool _isWandering;

        // Blink & expression timers
        private double _blinkTimer;
        private double _blinkDuration;
        public double HappyTimer { get; private set; }
        public double PatScore { get; private set; }
        private double _lastHoverX;
        private int _lastHoverDir;
        private double _hoverCooldown;
        private double _attentionHopTimer;
        private double _workPulseTimer;
        private double _celebrateTimer;
        private int _lastDanceBeat = -1;

        public bool IsDragged { get; set; }

        private readonly Random _rng;

        public PetEntity(AgentKind kind, double startX, int seed, int slotIndex = 0)
        {
            Kind = kind;
            SlotIndex = slotIndex;
            X = startX;
            _wanderTargetX = startX;
            FacingRight = (slotIndex == 0);
            ScaleY = 1.0;
            Activity = PetActivity.Idle;
            _rng = new Random(seed);
            _blinkTimer = 2.0 + _rng.NextDouble() * 3.0;
            _wanderPauseTimer = 1.5 + _rng.NextDouble() * 3.0;
        }

        public void SetKind(AgentKind nextKind)
        {
            if (Kind != nextKind)
            {
                Kind = nextKind;
                TriggerSquash(1.16);
            }
        }

        public void SetActivity(PetActivity next, string toolName)
        {
            PetActivity prev = Activity;
            Activity = next;
            CurrentTool = toolName ?? "";

            if (next != prev)
            {
                if (next == PetActivity.Working || next == PetActivity.Thinking)
                {
                    IsLoafing = false;
                    _idleSeconds = 0;
                    TriggerSquash(1.18);
                }
                else if (next == PetActivity.Completed)
                {
                    IsLoafing = false;
                    _idleSeconds = 0;
                    _celebrateTimer = 3.2;
                    HappyTimer = 3.2;
                    Jump(165.0);
                }
                else if (next == PetActivity.NeedsAttention)
                {
                    IsLoafing = false;
                    _idleSeconds = 0;
                    _attentionHopTimer = 0.05;
                    Jump(145.0);
                }
                else if (next == PetActivity.Offline)
                {
                    IsLoafing = true;
                    _isWandering = false;
                }
            }
        }

        public void TriggerSquash(double targetScaleY)
        {
            ScaleY = targetScaleY;
            ScaleYVel = 0;
        }

        public void Jump(double velocity)
        {
            if (Elevation <= 1.0 && !IsDragged && !IsStackedOnPartner)
            {
                Vy = velocity;
                TriggerSquash(1.22);
            }
        }

        public bool RegisterHoverMove(double mouseX)
        {
            _hoverCooldown = 0.35;
            double dx = mouseX - _lastHoverX;
            _lastHoverX = mouseX;
            if (Math.Abs(dx) > 2.0)
            {
                int dir = dx > 0 ? 1 : -1;
                if (_lastHoverDir != 0 && dir != _lastHoverDir)
                {
                    PatScore += 1.0;
                    if (PatScore >= 2.0)
                    {
                        PatScore = 0;
                        HappyTimer = Math.Max(HappyTimer, 2.2);
                        IsLoafing = false;
                        _idleSeconds = 0;
                        TriggerSquash(0.84);
                        return true;
                    }
                }
                _lastHoverDir = dir;
            }
            return false;
        }

        public void OnClicked()
        {
            HappyTimer = Math.Max(HappyTimer, 2.0);
            IsLoafing = false;
            _idleSeconds = 0;
            Jump(155.0);
        }

        public void Update(double dt, double laneMinX, double laneMaxX, double? forcedTargetX, bool? forcedFacingRight, double animTime)
        {
            if (_hoverCooldown > 0)
            {
                _hoverCooldown -= dt;
                if (_hoverCooldown <= 0)
                {
                    PatScore = 0;
                    _lastHoverDir = 0;
                }
            }

            if (HappyTimer > 0) HappyTimer = Math.Max(0, HappyTimer - dt);
            if (_celebrateTimer > 0) _celebrateTimer = Math.Max(0, _celebrateTimer - dt);

            // Blink cycle
            if (_blinkDuration > 0)
            {
                _blinkDuration -= dt;
            }
            else
            {
                _blinkTimer -= dt;
                if (_blinkTimer <= 0)
                {
                    _blinkDuration = 0.13;
                    _blinkTimer = 2.4 + _rng.NextDouble() * 3.8;
                }
            }

            // Spring squash & stretch physics
            const double springK = 190.0;
            const double damping = 16.0;
            double force = (1.0 - ScaleY) * springK - ScaleYVel * damping;
            ScaleYVel += force * dt;
            ScaleY += ScaleYVel * dt;
            if (ScaleY < 0.72) ScaleY = 0.72;
            if (ScaleY > 1.30) ScaleY = 1.30;

            if (IsDragged)
            {
                Vx = 0;
                Vy = 0;
                IsLoafing = false;
                DanceTiltDeg = 0;
                return;
            }

            // Vertical gravity when not stacked
            if (!IsStackedOnPartner)
            {
                if (Elevation > 0 || Vy > 0)
                {
                    Vy -= 560.0 * dt;
                    Elevation += Vy * dt;
                    if (Elevation <= 0)
                    {
                        Elevation = 0;
                        if (Math.Abs(Vy) > 40.0)
                        {
                            TriggerSquash(0.80);
                        }
                        Vy = 0;
                    }
                }
            }

            // Music dance rhythm (~118 BPM => ~1.96 beats/sec)
            bool fullDance = IsMusicDancing && (Activity == PetActivity.Idle || Activity == PetActivity.Offline);
            bool workGroove = IsMusicDancing && (Activity == PetActivity.Working || Activity == PetActivity.Thinking);
            if (fullDance)
            {
                IsLoafing = false;
                _idleSeconds = 0;
                bool oddSlot = (SlotIndex % 2 == 1);
                double phaseOffset = oddSlot ? Math.PI : 0.0;
                double beatPos = animTime * 1.96;
                int beatIdx = (int)Math.Floor(beatPos);
                DanceTiltDeg = Math.Sin(beatPos * Math.PI + phaseOffset) * 6.5;

                if (beatIdx != _lastDanceBeat)
                {
                    _lastDanceBeat = beatIdx;
                    // Every 4th beat: joyful mini dance hop! Otherwise rhythmic squash bounce!
                    if ((beatIdx + (oddSlot ? 2 : 0)) % 4 == 0)
                    {
                        Jump(112.0);
                    }
                    else
                    {
                        TriggerSquash(0.88);
                    }
                    // Synchronized cute turn-around every 4 beats!
                    if (beatIdx % 4 == 0)
                    {
                        FacingRight = ((beatIdx / 4) % 2 == 0) ? !oddSlot : oddSlot;
                    }
                }
            }
            else if (workGroove && !IsStackedOnPartner)
            {
                double beatPos = animTime * 1.96;
                double phaseOffset = (SlotIndex % 2 == 1) ? Math.PI : 0.0;
                DanceTiltDeg = Math.Sin(beatPos * Math.PI + phaseOffset) * 2.8;
            }
            else
            {
                DanceTiltDeg *= Math.Max(0.0, 1.0 - dt * 12.0);
                if (Math.Abs(DanceTiltDeg) < 0.1) DanceTiltDeg = 0;
            }

            // Horizontal movement logic (respects laneMinX..laneMaxX so Cat and Dragon never overlap!)
            if (forcedTargetX.HasValue)
            {
                IsLoafing = false;
                _idleSeconds = 0;
                double diff = forcedTargetX.Value - X;
                if (Math.Abs(diff) > 2.0)
                {
                    double speed = IsDualSynergy ? 135.0 : 95.0;
                    double step = Math.Sign(diff) * Math.Min(Math.Abs(diff), speed * dt);
                    X += step;
                    Vx = step / Math.Max(dt, 0.001);
                    FacingRight = diff > 0;
                }
                else
                {
                    X = forcedTargetX.Value;
                    Vx = 0;
                    if (forcedFacingRight.HasValue) FacingRight = forcedFacingRight.Value;
                }
            }
            else if (fullDance)
            {
                // Gentle side-step groove inside own lane while dancing!
                double laneCenter = (laneMinX + laneMaxX) * 0.5;
                double swayAmp = Math.Min(16.0, (laneMaxX - laneMinX) * 0.35);
                double phase = (SlotIndex % 2 == 1) ? Math.PI : 0.0;
                double desiredX = laneCenter + Math.Sin(animTime * 1.96 * 0.5 * Math.PI + phase) * swayAmp;
                double diff = desiredX - X;
                double step = Math.Sign(diff) * Math.Min(Math.Abs(diff), 65.0 * dt);
                X += step;
                Vx = step / Math.Max(dt, 0.001);
            }
            else if (Activity == PetActivity.Offline)
            {
                Vx = 0;
                IsLoafing = true;
            }
            else if (Activity == PetActivity.Idle)
            {
                _idleSeconds += dt;
                if (_idleSeconds > 24.0 && HappyTimer <= 0)
                {
                    IsLoafing = true;
                    _isWandering = false;
                    Vx = 0;
                }
                else
                {
                    IsLoafing = false;
                    if (_isWandering)
                    {
                        double diff = _wanderTargetX - X;
                        if (Math.Abs(diff) < 3.0)
                        {
                            _isWandering = false;
                            Vx = 0;
                            _wanderPauseTimer = 2.5 + _rng.NextDouble() * 4.5;
                        }
                        else
                        {
                            double speed = 42.0;
                            double step = Math.Sign(diff) * Math.Min(Math.Abs(diff), speed * dt);
                            X += step;
                            Vx = step / Math.Max(dt, 0.001);
                            FacingRight = diff > 0;
                        }
                    }
                    else
                    {
                        Vx = 0;
                        _wanderPauseTimer -= dt;
                        if (_wanderPauseTimer <= 0)
                        {
                            double span = Math.Max(6.0, laneMaxX - laneMinX);
                            _wanderTargetX = laneMinX + _rng.NextDouble() * span;
                            _isWandering = true;
                        }
                    }
                }
            }
            else if (Activity == PetActivity.NeedsAttention)
            {
                Vx = 0;
                _attentionHopTimer -= dt;
                if (_attentionHopTimer <= 0)
                {
                    Jump(155.0);
                    _attentionHopTimer = 1.15;
                }
            }
            else if (Activity == PetActivity.Completed)
            {
                Vx = 0;
                if (_celebrateTimer > 1.8 && Elevation <= 0.5 && Math.Sin(animTime * 9.0) > 0.85)
                {
                    Jump(135.0);
                }
            }
            else if (Activity == PetActivity.Working || Activity == PetActivity.Thinking)
            {
                Vx = 0;
                _workPulseTimer += dt;
                double interval = (Activity == PetActivity.Working) ? (IsDualSynergy ? 0.55 : 0.95) : 1.8;
                if (_workPulseTimer >= interval)
                {
                    _workPulseTimer = 0;
                    TriggerSquash((Activity == PetActivity.Working) ? 0.91 : 0.95);
                }
            }

            if (!forcedTargetX.HasValue)
            {
                if (X < laneMinX) X = laneMinX;
                if (X > laneMaxX) X = laneMaxX;
            }
        }

        public PetPose GetPose(double animTime)
        {
            if (IsDragged) return PetPose.Dangle;
            if (Elevation > 3.0 && !IsStackedOnPartner) return PetPose.Jump;

            bool fullDance = IsMusicDancing && (Activity == PetActivity.Idle || Activity == PetActivity.Offline);
            if (fullDance)
            {
                int step = ((int)Math.Floor(animTime * 3.92)) % 2;
                return (step == 0) ? PetPose.WalkA : PetPose.WalkB;
            }

            if (IsLoafing || Activity == PetActivity.Offline) return PetPose.Loaf;

            if (Math.Abs(Vx) > 6.0)
            {
                return (((int)(animTime * 8.0)) % 2 == 0) ? PetPose.WalkA : PetPose.WalkB;
            }

            if (Activity == PetActivity.Working)
            {
                double rate = IsDualSynergy ? 11.0 : 8.5;
                return (((int)(animTime * rate)) % 2 == 0) ? PetPose.WorkA : PetPose.WorkB;
            }

            return PetPose.Stand;
        }

        public EyeExpression GetEyeExpression()
        {
            bool fullDance = IsMusicDancing && (Activity == PetActivity.Idle || Activity == PetActivity.Offline);
            if (fullDance) return (_blinkDuration > 0) ? EyeExpression.Blink : EyeExpression.Happy;
            if (IsLoafing || Activity == PetActivity.Offline) return EyeExpression.Sleep;
            if (Activity == PetActivity.NeedsAttention) return EyeExpression.Alert;
            if (HappyTimer > 0 || Activity == PetActivity.Completed) return EyeExpression.Happy;
            if (_blinkDuration > 0) return EyeExpression.Blink;
            if (Activity == PetActivity.Working || Activity == PetActivity.Thinking) return EyeExpression.Focused;
            return EyeExpression.Normal;
        }

        public Rect GetHitBounds(double floorY, double scale)
        {
            double spriteW = 16.0 * scale;
            double spriteH = 11.0 * scale;
            double left = X - spriteW * 0.5;
            double top = floorY - Elevation - spriteH;
            return new Rect(left - 6, top - 6, spriteW + 12, spriteH + 12);
        }
    }
}
