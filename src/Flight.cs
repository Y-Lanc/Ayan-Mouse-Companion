using System;
using System.Drawing;

namespace Ayan
{
    // Logical centre is on the ground plane. The renderer subtracts Lift once.
    // All distances and screen coordinates are physical pixels, times are seconds.
    internal class Flight
    {
        public double X, Y, Size = 148, Vx, Vy, Time, Age;
        public double GazeX, GazeY, Yaw, Pitch, Heading, Stride, Speed, Lift, Squash, Swing;
        public string State = "idle";
        public bool Follow = true, AutoSleep = true, Dragging, Quiet;
        public RectangleF Box;
        public double BoxAlpha;

        bool sampled, automaticJump, clickJump;
        Rectangle clickArea;
        double clickX, clickY;
        double lastX, lastY, restX, restY, lastMove, resumeAt, watchUntil;
        double dragDX, dragDY, springV, runLength, nextJump = 1.6;
        double takeX, takeY, landX, landY;
        double strokeStart, strokePeak, strokeTime, spinTime, spinStart, rotation, inspectUntil;
        int strokeDir, reversals, corner, cornersHit;
        bool stroking;
        double left, top, right, bottom;
        const double Tau = Math.PI * 2;

        static double Clamp(double v, double a, double b) { return Math.Max(a, Math.Min(b, v)); }
        static double Len(double x, double y) { return Math.Sqrt(x * x + y * y); }
        static double Smooth(double x) { x = Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
        static double Approach(double x, double target, double rate, double dt)
        {
            return target + (x - target) * Math.Exp(-rate * dt);
        }
        static double Short(double a) { return Math.Atan2(Math.Sin(a), Math.Cos(a)); }
        double MaxSpeed { get { return Clamp(424 * Math.Sqrt(Size / 148), 275, 760); } }
        double LimitX(double x) { return Clamp(x, left, right); }
        double LimitY(double y) { return Clamp(y, top, bottom); }

        void Bounds(Rectangle area)
        {
            double halfW = Math.Min(area.Width * .5, .435 * Size + 2);
            double halfH = Math.Min(area.Height * .5, .51 * Size + 2);
            left = area.Left + halfW; right = area.Right - halfW;
            top = area.Top + halfH; bottom = area.Bottom - halfH;
            X = LimitX(X); Y = LimitY(Y);
        }

        void Set(string s)
        {
            if (s == State) return;
            Age = 0; State = s;
            if (s != "box") BoxAlpha = 0;
            if (s != "chase") runLength = 0;
            if (s != "pounce") Lift = Squash = 0;
        }

        void ForgetGestures()
        {
            stroking = false; strokeDir = reversals = 0;
            rotation = 0; inspectUntil = 0;
        }

        void Start(string state)
        {
            ForgetGestures();
            clickJump = false;
            Set(state); Age = 0; Dragging = state == "drag";
            Vx = Vy = 0; lastMove = Time; watchUntil = 0;
            restX = lastX; restY = lastY;
            if (state == "idle") resumeAt = Time + .32;
        }

        public void Act(string state)
        {
            switch (state)
            {
                case "drag": BeginDrag(sampled ? lastX : X, sampled ? lastY : Y); return;
                case "pounce": Pounce(sampled ? lastX : X, sampled ? lastY : Y); return;
                case "box": if (Box.Width > 0 && Box.Height > 0) PlayBox(Box); return;
                case "happy": case "heart": case "wave": case "ink": case "dizzy":
                case "sleep": case "idle": case "chase": case "curious":
                    Start(state);
                    if (state == "curious") watchUntil = Time + 1.25;
                    if (state == "sleep") Speed = 0;
                    return;
            }
        }

        public void BeginDrag(double mx, double my)
        {
            // Catching her in mid-air must preserve the visible grip point.
            Y -= Lift;
            dragDX = X - mx; dragDY = Y - my;
            Start("drag"); Speed = 0;
        }

        public void EndDrag()
        {
            if (!Dragging) return;
            Start("idle");
            resumeAt = Time + .65;
        }

        public void PlayBox(RectangleF box)
        {
            if (box.Width < 0) { box.X += box.Width; box.Width = -box.Width; }
            if (box.Height < 0) { box.Y += box.Height; box.Height = -box.Height; }
            if (box.Width < 14 && box.Height < 14) { Pounce(box.X, box.Y); return; }
            Start("box"); Box = box; BoxAlpha = 1; cornersHit = 0;
            bool east = X >= Box.Left + Box.Width / 2;
            bool south = Y >= Box.Top + Box.Height / 2;
            // Start at the nearest corner so entering the game does not cut across the box.
            corner = south ? (east ? 0 : 1) : (east ? 3 : 2);
        }

        public void Pounce(double tx, double ty) { Jump(tx, ty, false); }

        // A desktop click is an explicit destination, independent of cursor tracking.
        // The shorter menu/automatic jumps retain their original distance limit.
        public void ClickPounce(double tx, double ty, Rectangle area)
        {
            if (area.Width <= 0 || area.Height <= 0 || !(Size > 0)) return;
            Y -= Lift; // Re-target a jump from the current visible centre.
            Bounds(area);
            takeX = X; takeY = Y;
            clickX = tx; clickY = ty; clickArea = area;
            double dx = X - tx, dy = Y - ty, d = Len(dx, dy);
            double approach = Math.Atan2(dy, dx), radius = .535 * Size;
            // Very close: arrive beside the point, with a small forward component
            // even when starting inside the normal stand-off distance.
            double offset = Math.Acos(Clamp((d - .065 * Size) / radius, -.12, 1));
            double best = -1;
            for (int i = 0; i < 48; i++)
            {
                // Try the preferred side, its mirror, then sweep to a clear spot.
                double a = approach + ((i & 1) == 0 ? 1 : -1) * (offset + (i / 2) * Tau / 48);
                double x = LimitX(tx + radius * Math.Cos(a));
                double y = LimitY(ty + radius * Math.Sin(a));
                double gap = Len(x - tx, y - ty);
                if (gap > best) { best = gap; landX = x; landY = y; }
                if (gap >= .53 * Size) break;
            }
            Start("pounce"); automaticJump = false; clickJump = true;
            nextJump = Time + 5.7; Lift = Squash = 0;
        }
        void Jump(double tx, double ty, bool automatic)
        {
            double dx = tx - X, dy = ty - Y, d = Len(dx, dy);
            double travel = Clamp(d - .60 * Size, 0, Size * 2.5) / Math.Max(.001, d);
            takeX = X; takeY = Y; landX = X + dx * travel; landY = Y + dy * travel;
            Start("pounce"); automaticJump = automatic; nextJump = Time + 5.7;
            Lift = Squash = 0;
        }

        void Arc()
        {
            // Brief anticipation, ballistic flight, then a damped landing response.
            double u = Clamp((Age - .09) / .58, 0, 1), phase = Smooth(u);
            X = LimitX(takeX + (LimitX(landX) - takeX) * phase);
            Y = LimitY(takeY + (LimitY(landY) - takeY) * phase);
            if (clickJump)
            {
                // At the top edge, crouch down first to create headroom. Keep the
                // shadow on the lower arc as she springs back up to the boundary.
                double room = Math.Max(0, .14 * Size - (Y - top));
                Y = LimitY(Y + room * Smooth(Age / .09) * (1 - phase));
            }
            Lift = Math.Min(Y - top, Size * .34 * 4 * u * (1 - u));
            if (Age < .09) Squash = .12 * Math.Sin(Math.PI * Age / .09);
            else if (Age < .67) Squash = -.072 * Math.Sin(Math.PI * u);
            else
            {
                double t = Age - .67;
                Squash = .20 * Math.Sin(35 * t) * Math.Exp(-10 * t);
            }
        }

        // Stop at the target without stepping past it, even after a frame stall.
        bool Move(double dt, double tx, double ty, double maxSpeed)
        {
            double dx = LimitX(tx) - X, dy = LimitY(ty) - Y;
            double d = Len(dx, dy);
            if (d < Math.Max(1, .011 * Size)) { Vx = Vy = 0; return false; }
            double gain = Math.Min(5.8, maxSpeed / d);
            Vx = Approach(Vx, dx * gain, 16, dt); Vy = Approach(Vy, dy * gain, 16, dt);
            if ((Vx * dx + Vy * dy) * dt >= d * d)
            {
                X = LimitX(tx); Y = LimitY(ty); Vx = Vy = 0;
                return false;
            }
            X = LimitX(X + Vx * dt); Y = LimitY(Y + Vy * dt);
            return true;
        }

        void AroundBox(double dt, out double tx, out double ty)
        {
            BoxAlpha = Smooth((4.8 - Age) / .8);
            tx = (corner == 0 || corner == 3) ? Box.Right : Box.Left;
            ty = corner < 2 ? Box.Bottom : Box.Top;
            Move(dt, tx, ty, MaxSpeed * 1.4);
            // Only advance after reaching the current corner. A giant box may take
            // longer than one loop, in which case the companion won't cut a diagonal.
            if (Len(LimitX(tx) - X, LimitY(ty) - Y) < .08 * Size &&
                Age >= .23 + 1.11 * cornersHit)
            {
                corner = (corner + 1) % 4; cornersHit++;
            }
        }

        void Track(double dt, double mx, double my)
        {
            double dx = mx - X, dy = my - Y, d = Len(dx, dy);
            bool pursuing = State == "chase";
            if (Follow && Time >= resumeAt && Time >= inspectUntil &&
                d > Size * (pursuing ? .606 : .78))
            {
                if (!Quiet && pursuing && runLength > Size * 2.35 && Time >= nextJump &&
                    Time - lastMove > .12 && d > Size * 1.03 && d < Size * 1.65 && Y - top > .22 * Size)
                {
                    Jump(mx, my, true); return;
                }
                double stop = .60 * Size / d;
                if (Move(dt, mx - dx * stop, my - dy * stop, MaxSpeed))
                {
                    Set("chase");
                    runLength += Len(Vx, Vy) * dt;
                    return;
                }
            }
            Vx = Vy = 0;
            if (pursuing) watchUntil = Time + 1.25;
            if (Time - lastMove < .15 && d > Size * .12 && d < Size * .84 && Time > resumeAt)
                watchUntil = Time + 1.25;
            Set(Time < watchUntil ? "curious" : "idle");
            if (AutoSleep && Time - lastMove >= 15 && State == "idle") Start("sleep");
        }

        void Gestures(double dt, double mx, double my)
        {
            if (Quiet || !(State == "chase" || State == "curious" || State == "idle"))
            {
                ForgetGestures(); return;
            }
            double x = mx - X, y = my - Y, r = Len(x, y);
            double px = lastX - X, py = lastY - Y;
            double distance = Len(mx - lastX, my - lastY);
            if (Time - spinTime > .22 || Time - spinStart > 3.2) rotation = 0;
            if (r > Size * .21 && r < Size * 1.95 && Len(px, py) > Size * .20 && distance > .25)
            {
                // Both vectors use this same centre. Movement of the character alone
                // can never turn a stationary cursor into a circular gesture.
                double turn = Math.Atan2(px * y - py * x, px * x + py * y);
                double a = Math.Abs(turn);
                if (a < 1.35 && a > .65 * dt && a * r >= distance * .52)
                {
                    if (rotation * turn < 0 && a > .06) rotation = 0;
                    if (rotation == 0) spinStart = Time;
                    rotation += turn; spinTime = Time;
                    if (Math.Abs(rotation) > .55) inspectUntil = Time + .19;
                    if (Math.Abs(rotation) >= 2.95 * Math.PI)
                    {
                        Start("dizzy"); return;
                    }
                }
            }
            bool near = Math.Abs(x) <= Size * .36 && y >= -Size * .47 && y <= Size * .09;
            if (!near || Time - strokeTime > .53) stroking = false;
            if (!near) return;
            if (!stroking)
            {
                stroking = true; strokeStart = strokePeak = mx;
                strokeDir = reversals = 0; strokeTime = Time; return;
            }
            if (Math.Abs(mx - lastX) > .3) strokeTime = Time;
            if (strokeDir == 0)
            {
                if (Math.Abs(mx - strokeStart) > Size * .12)
                {
                    strokeDir = Math.Sign(mx - strokeStart); strokePeak = mx;
                }
            }
            else if ((mx - strokePeak) * strokeDir >= 0) strokePeak = mx;
            else if ((strokePeak - mx) * strokeDir > Size * .11)
            {
                strokePeak = mx; strokeDir = -strokeDir;
                if (++reversals >= 2) Start("happy");
            }
        }

        static double Duration(string state)
        {
            switch (state)
            {
                case "happy": return 1.55;
                case "heart": return 2.60;
                case "wave": return 2.45;
                case "ink": return 3.60;
                case "dizzy": return 3.50;
                case "pounce": return .93;
                case "box": return 4.80;
                default: return double.PositiveInfinity;
            }
        }

        void Step(double dt, double mx, double my)
        {
            Time += dt; Age += dt;
            if (Age >= Duration(State) || (State == "pounce" && automaticJump && (!Follow || Quiet)))
                Start("idle");

            double x0 = X, y0 = Y, tx = mx, ty = my;
            switch (State)
            {
                case "drag":
                    X = LimitX(mx + dragDX); Y = LimitY(my + dragDY);
                    lastMove = Time;
                    break;
                case "box": AroundBox(dt, out tx, out ty); break;
                case "pounce":
                    Arc();
                    if (clickJump) { tx = clickX; ty = clickY; }
                    break;
                case "idle": case "chase": case "curious": Track(dt, mx, my); break;
            }

            Vx = (X - x0) / dt; Vy = (Y - y0) / dt;
            double v = Dragging ? 0 : Clamp(Len(Vx, Vy) / MaxSpeed, 0, 1);
            Speed = Approach(Speed, v, 13, dt);
            if (Speed > .025) Stride += dt * (6.0 + 14.5 * Speed) * Math.Min(1, Speed * 5);
            double targetAngle = v > .09 ? Math.Atan2(Vx, Vy * 1.12) : 0;
            Heading = Short(Heading + Short(targetAngle - Heading) * (1 - Math.Exp(-8.5 * dt)));
            // Eyes arrive first, head second. The hair and pendant trail on a spring.
            double gx = Clamp((tx - X) / (.65 * Size), -1, 1);
            double gy = Clamp((ty - Y + Lift + .10 * Size) / (.63 * Size), -1, 1);
            if (State == "sleep" || State == "dizzy") gx = gy = 0;
            GazeX = Approach(GazeX, gx, 20, dt); GazeY = Approach(GazeY, gy, 20, dt);
            Yaw = Approach(Yaw, GazeX, 7.4, dt); Pitch = Approach(Pitch, GazeY, 6.8, dt);
            double wind = Clamp(Vx / MaxSpeed, -1, 1) * (Dragging ? 1 : .74);
            springV += ((wind - Swing) * 147 - 13 * springV) * dt;
            Swing = Clamp(Swing + springV * dt, -1, 1);
        }

        // Do not treat the motion used to navigate a menu as a wake-up gesture.
        public void ResumePointer(double mx,double my)
        {
            lastX=restX=mx;lastY=restY=my;sampled=true;
            lastMove=Time; ForgetGestures();
        }

        public void Tick(double dt, double mx, double my, Rectangle area)
        {
            if (clickJump) area = clickArea;
            if (area.Width <= 0 || area.Height <= 0 || !(dt > 0) || !(Size > 0)) return;
            Bounds(area);
            // Bound integration cost on resume; short substeps keep the spring and
            // stopping distance stable at 15, 30 and 60 Hz.
            dt = Math.Min(.25, dt);
            if (!sampled)
            {
                sampled = true; lastX = restX = mx; lastY = restY = my;
            }
            double drift = Len(mx - restX, my - restY);
            if (State == "sleep")
            {
                if (drift >= Math.Max(7, .06 * Size)) Start("idle");
            }
            else if (drift >= Math.Max(2, .012 * Size))
            {
                lastMove = Time; restX = mx; restY = my;
            }
            Gestures(dt, mx, my);
            int n = (int)Math.Ceiling(dt * 90);
            for (int i = 1; i <= n; i++)
            {
                // During dragging only, interpolate the incoming pointer to preserve
                // its velocity across all substeps instead of one large impulse.
                double f = Dragging ? (double)i / n : 1;
                Step(dt / n, lastX + (mx - lastX) * f, lastY + (my - lastY) * f);
            }
            lastX = mx; lastY = my;
        }
    }
}