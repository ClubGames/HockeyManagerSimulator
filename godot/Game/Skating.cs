using System;

namespace HockeyManagerSimulator.Game;

/// <summary>Port of src/game/skating.ts, shared by the played and watched rink.</summary>
public static class Skating
{
    public readonly record struct Options(double Acc, double? Brake = null, double? Grip = null,
        bool Plain = false, double? Scrub = null, double? Burst = null);
    public readonly record struct Result(double Dvx, double Dvy, bool Stop);
    public readonly record struct CoastResult(double Dvx, double Dvy);
    private static double Hypot(double x, double y) => Math.Sqrt(x * x + y * y);

    public static Result Steer(double vx, double vy, double wx, double wy, double dt, Options o) {
        if (!(dt > 0) || !(o.Acc > 0)) return new Result(0, 0, false);
        double dvx = wx - vx, dvy = wy - vy;
        double sp = Hypot(vx, vy), dl = Hypot(dvx, dvy);
        if (dl < 1e-9) return new Result(0, 0, false);
        double brake = o.Brake ?? 1.7;
        if (o.Plain || sp < 1.2) {
            double lim = o.Acc * dt * (o.Plain ? (sp > .5 && dvx * vx + dvy * vy < 0 ? brake : 1) : 1 + (o.Burst ?? .3) * (1 - sp / 4));
            if (dl > lim) { dvx *= lim / dl; dvy *= lim / dl; }
            return new Result(dvx, dvy, false);
        }
        double tx = vx / sp, ty = vy / sp;
        double along = dvx * tx + dvy * ty, across = -dvx * ty + dvy * tx;
        double wsp = Hypot(wx, wy), dot = wx * tx + wy * ty;
        bool stop = (sp > 3 && wsp < .8) || dot < -.26 * wsp;
        if (!stop) { double sc = o.Scrub ?? 0; along = (1 - sc) * (wsp - sp) + sc * along; }
        double limA = o.Acc * dt * (along >= 0 ? 1 + (o.Burst ?? .3) * Math.Max(0, 1 - sp / 4) : stop ? brake * 1.25 : brake);
        double limN = o.Acc * dt * (stop ? .35 : (o.Grip ?? 1.6));
        if (stop) along = Math.Min(along, 0);
        double e = Hypot(along / limA, across / limN);
        if (e > 1) { along /= e; across /= e; }
        dvx = along * tx - across * ty; dvy = along * ty + across * tx;
        double nx = vx + dvx, ny = vy + dvy, next = Hypot(nx, ny);
        double maxSpeed = sp + Math.Max(0, Math.Min(wsp - sp, limA));
        if (next > maxSpeed && next > 0) { dvx = nx * maxSpeed / next - vx; dvy = ny * maxSpeed / next - vy; }
        return new Result(dvx, dvy, stop);
    }
    public static CoastResult Coast(double vx, double vy, double dt) {
        double speed = Hypot(vx, vy);
        if (!(dt > 0) || speed < 1e-9) return new CoastResult(0, 0);
        const double bladeDrag = .35, airDrag = .06;
        double next = Math.Max(0, (speed + bladeDrag / airDrag) * Math.Exp(-airDrag * dt) - bladeDrag / airDrag);
        double factor = next / speed - 1;
        return new CoastResult(vx * factor, vy * factor);
    }
}
