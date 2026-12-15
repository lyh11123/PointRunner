package io.github.lyh11123.pointrunner;

public final class TapSequenceTest {
    private static void check(boolean ok, String reason) {
        if (!ok) throw new AssertionError(reason);
        System.out.println("PASS " + reason);
    }
    private static boolean rejected(TapSequence seq, TapSequence.Point[] plan, int rounds) {
        try {
            seq.start(plan, rounds);
            return false;
        } catch (IllegalArgumentException expected) {
            return !seq.active();
        }
    }
    public static void main(String[] args) {
        TapSequence flow = new TapSequence();
        TapSequence.Point[] points = {
            new TapSequence.Point(14, 25, 500),
            new TapSequence.Point(30, 47, 200)
        };
        check(flow.take(0) == null, "idle on launch");
        flow.start(points, 2);
        TapSequence.Tap tap = flow.take(100);
        check(tap != null && tap.point.x == 14 && tap.point.y == 25, "first position");
        check(flow.take(200) == null, "one gesture at a time");
        flow.finish(tap.id, true, 300);
        check(flow.take(799) == null, "delay starts at completion");
        tap = flow.take(800);
        check(tap != null && tap.point.x == 30, "next position at deadline");
        flow.finish(tap.id, true, 810);
        check(flow.take(1009) == null && (tap=flow.take(1010)).point.x==14, "delay across rounds");
        flow.finish(tap.id, true, 1060);
        tap=flow.take(1560);
        check(tap.point.x==30, "last position");
        flow.finish(tap.id, true, 1600);
        check(!flow.active() && flow.take(9999)==null && flow.completed()==4, "stop at round limit");

        flow.start(points,1);
        TapSequence.Tap cancelled = flow.take(100);
        flow.finish(cancelled.id, false, 140);
        check(!flow.active() && flow.completed()==0 && flow.take(5000)==null,
                "cancelled gestures stop without advancing");
        flow.start(points,1);
        TapSequence.Tap next = flow.take(5100);
        flow.finish(cancelled.id, true, 5150);
        check(flow.completed()==0 && flow.take(7000)==null, "late callback leaves the new gesture pending");
        flow.finish(next.id, true, 7010);
        flow.finish(next.id, true, 7020);
        check(flow.completed()==1, "duplicate callback ignored");

        flow.pause(7110);
        check(flow.take(9000)==null, "paused wait prevents delivery");
        flow.resume(10000);
        check(flow.take(10399)==null, "pause freezes the remaining 400 milliseconds");
        tap=flow.take(10400);
        check(tap!=null && tap.point.x==30, "resume delivers the expected point");
        flow.stop();
        flow.finish(tap.id,true,11000);
        flow.resume(11010);
        check(flow.take(12000)==null && flow.completed()==1, "stop rejects late completion and resume");
        flow.start(points,0);
        tap=flow.take(12100);
        flow.pause(12105);
        flow.finish(tap.id,true,12120);
        flow.resume(13000);
        check(flow.take(13499)==null && (tap=flow.take(13500)).point.x==30, "full delay after a paused gesture finishes");
        flow.finish(tap.id,true,13600);
        check(flow.take(13800).point.x==14, "continuous playback wraps");
        flow.stop();
        check(!flow.active() && flow.take(15000)==null, "stop exits continuous playback");

        check(rejected(flow,new TapSequence.Point[0],1), "reject empty plans");
        check(rejected(flow,null,1) && rejected(flow,new TapSequence.Point[]{null},1), "reject missing points");
        check(rejected(flow,points,-1), "reject negative rounds");
        check(rejected(flow,new TapSequence.Point[]{new TapSequence.Point(-1,20,50)},1), "reject negative coordinates");
        check(rejected(flow,new TapSequence.Point[]{new TapSequence.Point(20,20,-5)},1), "reject negative waits");
        flow.start(points,1);
        points[0]=new TapSequence.Point(7,8,9);
        check(flow.take(20000).point.x==14, "editing an array cannot change a running plan");
        boolean blocked=false;
        try {flow.start(points,1);} catch (IllegalStateException expected) {blocked=true;}
        check(blocked && flow.take(20001)==null,"reject overlapping starts");
        flow.stop();
    }
}
