package io.github.lyh11123.pointrunner;

import java.util.ArrayList;

/** Runs on the main looper. Coordinates never leave this session. */
public final class Session {
    private final ArrayList<TapSequence.Point> steps = new ArrayList<>();
    private final TapSequence flow = new TapSequence();
    private String owner;
    private boolean paused;

    public void window(String next) {
        if (next != null && next.trim().isEmpty()) next = null;
        if (next == null || !next.equals(owner)) {
            flow.clear();
            paused = false;
            steps.clear();
            owner = next;
        }
    }

    public boolean add(int x,int y,int ms) {
        if (active() || owner == null || x < 0 || y < 0 || ms < 0) return false;
        return steps.add(new TapSequence.Point(x,y,ms));
    }

    public boolean start(int rounds) {
        if (active() || owner == null || steps.isEmpty()) return false;
        paused = false;
        flow.start(steps.toArray(new TapSequence.Point[0]), rounds);
        return true;
    }

    public TapSequence.Tap take(long now) { return flow.take(now); }
    public void finish(long id, boolean ok, long now) { flow.finish(id,ok,now); }
    public boolean active() { return flow.active(); }
    public void pause(long now) { flow.pause(now); paused = active(); }
    public void resume(long now) { flow.resume(now); paused = false; }
    public void stop() { flow.stop(); paused = false; }
    public boolean paused() { return active() && paused; }
    public long completed() { return flow.completed(); }
    public void undo() { if (!active() && !steps.isEmpty()) steps.remove(steps.size()-1); }
    public TapSequence.Point point(int index) { return steps.get(index); }
    public void delay(int i,int ms) {
        if (active() || ms < 0) return;
        TapSequence.Point p = steps.get(i);
        steps.set(i,new TapSequence.Point(p.x,p.y,ms));
    }
    public int size() { return steps.size(); }
}
