package io.github.lyh11123.pointrunner;

/** Single-threaded playback. Times are monotonic milliseconds, rounds=0 means continuous. */
public final class TapSequence {
    public static final class Point {
        public final int x, y, delay;
        public Point(int x, int y, int delay) {
            this.x=x; this.y=y; this.delay=delay;
        }
    }
    public static final class Tap {
        public final long id;
        public final Point point;
        Tap(long id, Point point) { this.id=id; this.point=point; }
    }
    private Point[] points;
    private int index, remaining;
    private long due, serial, completed;
    private Tap pending;
    private boolean paused;
    private long rest;

    public void start(Point[] plan, int rounds) {
        if (active()) throw new IllegalStateException("Stop the current sequence first");
        if (rounds < 0 || plan == null || plan.length == 0)
            throw new IllegalArgumentException("Expected points and non-negative rounds");
        Point[] copy = plan.clone();
        for (Point p : copy) {
            if (p == null || p.x < 0 || p.y < 0 || p.delay < 0)
                throw new IllegalArgumentException("Invalid tap position or delay");
        }
        points = copy;
        paused = false;
        remaining = rounds;
        index = 0;
        due = completed = 0;
        pending = null;
    }

    public Tap take(long now) {
        if (!active() || paused || pending != null || now < due) return null;
        pending = new Tap(++serial, points[index]);
        return pending;
    }

    public void finish(long id, boolean success, long now) {
        if (pending == null || pending.id != id) return;
        if (!success) {
            stop();
            return;
        }
        if (paused) rest = pending.point.delay;
        else due = now + pending.point.delay;
        pending = null;
        completed++;
        if (++index == points.length) {
            index = 0;
            if (remaining > 0 && --remaining == 0) stop();
        }
    }

    public void pause(long now) {
        if (!active() || paused) return;
        rest = Math.max(0L, due - now);
        paused = true;
    }

    public void resume(long now) {
        if (!active() || !paused) return;
        due = now + rest;
        paused = false;
    }

    public void clear() {
        stop();
        completed = 0;
    }

    public void stop() {
        pending = null;
        points = null;
    }

    public boolean active() { return points != null; }
    public long completed() { return completed; }
}
