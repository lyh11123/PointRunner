package io.github.lyh11123.pointrunner;

public final class SessionTest {
    private static void expect(boolean ok, String reason) {
        if (!ok) throw new AssertionError(reason);
        System.out.println("PASS " + reason);
    }

    public static void main(String[] args) {
        Session s = new Session();
        expect(!s.start(1) && !s.add(32,45,300),"unknown window cannot be recorded");
        s.window("sample.app");
        expect(s.add(32,45,300) && s.add(12,91,200),"accept a pair of positions");
        expect(s.start(2) && !s.start(1),"one playback per target");
        TapSequence.Tap first=s.take(100);
        expect(first.point.x==32 && !s.add(90,12,0),"plan frozen during playback");
        s.finish(first.id,true,130);
        s.window("sample.app");
        expect(s.active() && s.take(429)==null && s.take(430).point.y==91,"same package preserves progress");
        s.window("different.app");
        expect(s.completed()==0, "old count cleared on target change");
        expect(!s.active() && s.size()==0 && !s.start(1),"app switch clears stale points");
        expect(!s.add(-1,40,500) && !s.add(20,0,-4),"reject bad capture");
        s.window("");
        expect(!s.add(50,40,400),"blank identity cannot be targeted");
        s.window("target");
        s.add(40,40,500);
        s.add(20,20,100);
        s.undo();
        expect(s.size()==1 && s.point(0).x==40 && s.start(0),"undo removes last point");
        TapSequence.Tap a=s.take(500);
        s.finish(a.id,true,550);
        s.pause(600);
        expect(s.paused() && s.take(2100)==null && s.completed()==1,"pause from overlay");
        s.resume(2100);
        expect(!s.paused() && s.take(2549)==null,"resume preserves wait");
        a=s.take(2550);
        s.stop();
        expect(!s.active() && s.size()==1 && s.start(1),"user stop permits explicit restart");
        TapSequence.Tap b=s.take(2600);
        s.finish(a.id,false,2620);
        expect(s.active() && s.completed()==0,"late cancellation ignored");
        s.finish(b.id,false,2700);
        expect(!s.active() && s.completed()==0,"cancel stops this run");
        s.start(0);
        s.window(null);
        expect(!s.active() && s.size()==0 && s.take(3000)==null,"lost or locked target disarms playback");
        s.window("example");
        s.add(10,20,500);
        s.delay(0,1200);
        expect(s.point(0).delay==1200 && s.point(0).x==10,"edit one delay and preserve coordinates");
        s.start(1);
        s.delay(0,300);
        expect(s.point(0).delay==1200,"do not edit a running plan");
    }
}
