package io.github.lyh11123.pointrunner;

import android.accessibilityservice.AccessibilityService;
import android.accessibilityservice.GestureDescription;
import android.app.KeyguardManager;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.content.res.Configuration;
import android.graphics.Path;
import android.graphics.PixelFormat;
import android.graphics.Rect;
import android.os.Build;
import android.os.Handler;
import android.os.Looper;
import android.os.PowerManager;
import android.os.SystemClock;
import android.view.Gravity;
import android.view.MotionEvent;
import android.view.View;
import android.view.WindowManager;
import android.view.accessibility.AccessibilityEvent;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;
import android.widget.Toast;
import static io.github.lyh11123.pointrunner.Ui.*;

public final class RunnerService extends AccessibilityService {
    static RunnerService live;
    private final Session session = new Session();
    private final Handler handler = new Handler(Looper.getMainLooper());
    private final Runnable tick = this::advance;
    private WindowManager wm;
    private WindowManager.LayoutParams pos;
    private LinearLayout bar;
    private TextView counter, pick, play, edit, stop, hide;
    private View sheet;
    private String owner;
    private int rounds=1;
    private long awaiting;
    private final BroadcastReceiver screen = new BroadcastReceiver(){
        @Override public void onReceive(Context c,Intent i){dismiss();}
    };
    private String tr(String zh,String en){return t(this,zh,en);}
    private void hint(String zh,String en){Toast.makeText(this,tr(zh,en),Toast.LENGTH_SHORT).show();}

    @Override protected void onServiceConnected(){
        if(live==this)return;
        super.onServiceConnected();
        wm=getSystemService(WindowManager.class);
        IntentFilter filter=new IntentFilter(Intent.ACTION_SCREEN_OFF);
        if(Build.VERSION.SDK_INT>=33) registerReceiver(screen,filter,Context.RECEIVER_NOT_EXPORTED);
        else registerReceiver(screen,filter);
        live=this;
    }
    @Override public void onDestroy(){
        if(live==this){dismiss();unregisterReceiver(screen);live=null;}
        super.onDestroy();
    }
    @Override public boolean onUnbind(Intent intent){
        if(live==this){dismiss();unregisterReceiver(screen);live=null;}
        return super.onUnbind(intent);
    }
    @Override public void onInterrupt(){dismiss();}
    @Override public void onConfigurationChanged(Configuration config){
        super.onConfigurationChanged(config);
        if(visible())dismiss();
    }
    private boolean unlocked(){
        return getSystemService(PowerManager.class).isInteractive()
            && !getSystemService(KeyguardManager.class).isKeyguardLocked();
    }

    @Override public void onAccessibilityEvent(AccessibilityEvent event){
        if(!visible() || event==null || event.getEventType()!=AccessibilityEvent.TYPE_WINDOW_STATE_CHANGED)return;
        if(!unlocked()){dismiss();return;}
        CharSequence id=event.getPackageName();
        String pkg=id==null?null:id.toString();
        if(getPackageName().equals(pkg)){
            // Ignore the toolbar's own windows, but disarm on returning to the editor.
            if(!MainActivity.class.getName().contentEquals(String.valueOf(event.getClassName())))return;
            pkg=null;
        }
        if(pkg==null || pkg.isEmpty() || pkg.equals("android") || pkg.equals("com.android.systemui")
            || pkg.equals("com.android.settings") || pkg.endsWith(".permissioncontroller")
            || pkg.endsWith(".packageinstaller")) pkg=null;
        if(pkg!=null && pkg.equals(owner))return;
        boolean hadPoints=session.size()>0;
        cancelPending();
        owner=pkg; rounds=1; session.window(owner);
        closeSheet();
        render();
        if(hadPoints)hint("已换应用，点位已清空","App changed. Points cleared.");
    }

    private WindowManager.LayoutParams layout(int width,int height){
        WindowManager.LayoutParams p=new WindowManager.LayoutParams(width,height,
            WindowManager.LayoutParams.TYPE_ACCESSIBILITY_OVERLAY,
            WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE | WindowManager.LayoutParams.FLAG_NOT_TOUCH_MODAL,
            PixelFormat.TRANSLUCENT);
        p.gravity=Gravity.TOP|Gravity.LEFT;
        return p;
    }
    boolean visible(){return bar!=null;}
    void showBar(){
        if(visible() || !unlocked())return;
        bar=new LinearLayout(this); bar.setOrientation(LinearLayout.VERTICAL);
        int pad=dp(this,5);
        bar.setPadding(pad,pad,pad,pad);
        bar.setBackground(bg(this,INK,18));
        counter=text(this,"",13,MINT,true);
        counter.setGravity(Gravity.CENTER);counter.setMinHeight(dp(this,46));
        counter.setOnTouchListener(new View.OnTouchListener(){
            float x,y;
            @Override public boolean onTouch(View v,MotionEvent e){
                if(session.active())return true;
                if(e.getActionMasked()==MotionEvent.ACTION_DOWN){
                    x=e.getRawX()-pos.x;y=e.getRawY()-pos.y;
                } else if(e.getActionMasked()==MotionEvent.ACTION_MOVE){
                    pos.x=Math.max(0,Math.min((int)(e.getRawX()-x),getResources().getDisplayMetrics().widthPixels-bar.getWidth()));
                    pos.y=Math.max(0,Math.min((int)(e.getRawY()-y),getResources().getDisplayMetrics().heightPixels-bar.getHeight()));
                    wm.updateViewLayout(bar,pos);
                }
                return true;
            }
        });
        add(bar,counter,0);
        pick=button(this,tr("取点","Pick"),WHITE,INK,v->capture());
        edit=button(this,tr("设置","Edit"),WHITE,INK,v->editor());
        play=button(this,"",MINT,INK,v->toggle());
        stop=button(this,tr("停止","Stop"),0xffffd8cb,0xff932e18,v->halt());
        hide=button(this,tr("收起","Hide"),0xff285755,WHITE,v->dismiss());
        for(TextView b:new TextView[]{pick,edit,play,stop,hide})add(bar,b,4);
        pos=layout(dp(this,86),-2);
        pos.x=Math.max(0,getResources().getDisplayMetrics().widthPixels-dp(this,94));
        pos.y=dp(this,50);
        wm.addView(bar,pos); render();
    }

    void dismiss(){
        cancelPending();
        session.window(null); owner=null; rounds=1;
        closeSheet();
        if(bar!=null){wm.removeViewImmediate(bar);bar=null;}
    }
    private void cancelPending(){
        handler.removeCallbacks(tick); awaiting=0;
    }
    private void halt(){
        cancelPending();
        session.stop();
        render();
    }
    private void render(){
        if(bar==null)return;
        counter.setText((session.active()?session.paused()?tr("暂停","Paused"):tr("运行","Live"):
            owner==null?tr("切换应用","Open app"):session.size()+tr(" 点"," pts"))
            +"\n"+session.completed()+"  ·  "+(rounds==0?"∞":rounds+"×"));
        pick.setEnabled(!session.active());
        pick.setAlpha(pick.isEnabled()?1f:.45f);
        edit.setEnabled(!session.active());edit.setAlpha(pick.getAlpha());
        play.setText(session.active()?session.paused()?tr("继续","Resume"):tr("暂停","Pause"):tr("开始","Start"));
    }
    private void closeSheet(){
        if(sheet!=null){wm.removeViewImmediate(sheet);sheet=null;}
        if(bar!=null)bar.setVisibility(View.VISIBLE);
    }
    private void show(View page){
        bar.setVisibility(View.INVISIBLE);
        sheet=page;wm.addView(page,layout(-1,-1));
    }
    private void capture(){
        if(owner==null){hint("请先打开目标应用","Open the target app first");return;}
        TextView page=text(this,tr("轻触取点 · 长按取消","Tap a point · Hold to cancel"),17,WHITE,true);
        page.setShadowLayer(5,1,1,0xff000000);
        page.setBackgroundColor(0x44006d60);
        page.setGravity(Gravity.TOP|Gravity.CENTER_HORIZONTAL);
        page.setPadding(0,dp(this,28),0,0);
        page.setOnTouchListener((v,e)->{
            if(e.getActionMasked()==MotionEvent.ACTION_UP){
                if(e.getEventTime()-e.getDownTime()<700 && unlocked()){
                    session.add((int)e.getRawX(),(int)e.getRawY(),500);
                }
                closeSheet();render();
            }else if(e.getActionMasked()==MotionEvent.ACTION_CANCEL || e.getActionMasked()==MotionEvent.ACTION_POINTER_DOWN) closeSheet();
            return true;
        });
        show(page);
    }

    private void editor(){
        ScrollView pane=new ScrollView(this);
        pane.setBackgroundColor(0xfff1f6f3);
        LinearLayout box=new LinearLayout(this);
        int pad=dp(this,18);box.setPadding(pad,pad,pad,pad);
        box.setOrientation(LinearLayout.VERTICAL);pane.addView(box);
        add(box,text(this,tr("点按顺序","Tap sequence"),24,INK,true),6);
        add(box,button(this,tr("完成","Done"),GREEN,WHITE,v->{closeSheet();render();}),14);
        add(box,text(this,tr("总轮数 · 减至 0 为持续循环","Rounds · 0 repeats until stopped"),15,INK,true),16);
        adjust(box,rounds,1,0,9999,n->rounds=n);
        add(box,text(this,tr("完成每点后等待的毫秒数","Delay after each point in ms"),15,INK,true),14);
        for(int i=0;i<session.size();i++){
            int index=i;
            TapSequence.Point point=session.point(i);
            add(box,text(this,(i+1)+"   ·   ("+point.x+", "+point.y+")",14,GREEN,true),12);
            adjust(box,point.delay,100,100,60000,n->session.delay(index,n));
        }
        if(session.size()>0){
            add(box,button(this,tr("撤销最后一点","Undo last point"),WHITE,INK,v->{
                session.undo();closeSheet();render();editor();
            }),16);
            add(box,button(this,tr("清空点位","Clear points"),0xffffd8cb,0xff932e18,v->{
                while(session.size()>0)session.undo();
                closeSheet();render();
            }),10);
        }
        show(pane);
    }
    private void adjust(LinearLayout box,int value,int step,int min,int max,java.util.function.IntConsumer change){
        LinearLayout row=new LinearLayout(this);row.setGravity(Gravity.CENTER_VERTICAL);
        TextView label=text(this,String.valueOf(value),18,INK,true);label.setGravity(Gravity.CENTER);
        for(int n:new int[]{-10,-1,0,1,10}){
            TextView child=n==0?label:button(this,(n>0?"+":"")+(n*step),WHITE,INK,v->{
                int now=Integer.parseInt(label.getText().toString());
                int next=Math.max(min,Math.min(max,now+n*step));
                label.setText(Integer.toString(next));change.accept(next);
            });
            child.setTextSize(n==0?17:13);
            LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(0,-2,n==0?1.3f:1f);
            p.setMargins(3,1,3,1);row.addView(child,p);
        }
        add(box,row,6);
    }
    private boolean validPositions(){
        if(owner==null || !unlocked() || !visible() || !bar.isShown() || sheet!=null)return false;
        int[] loc=new int[2];bar.getLocationOnScreen(loc);
        Rect occupied=new Rect(loc[0],loc[1],loc[0]+bar.getWidth(),loc[1]+bar.getHeight());
        Rect display=new Rect();bar.getWindowVisibleDisplayFrame(display);
        for(int i=0;i<session.size();i++){
            TapSequence.Point p=session.point(i);
            if(occupied.contains(p.x,p.y) || !display.contains(p.x,p.y))return false;
        }
        return true;
    }
    private void toggle(){
        long now=SystemClock.uptimeMillis();
        if(session.active() && !session.paused()){
            session.pause(now);
            handler.removeCallbacks(tick);render();return;
        }
        if(session.size()==0){hint("先点「取点」添加位置","Pick a position first");return;}
        if(!validPositions()){hint("请将悬浮条移开，检查点位","Move the toolbar away from your points");return;}
        if(session.paused())session.resume(now);
        else if(!session.start(rounds))return;
        render();
        handler.removeCallbacks(tick);handler.postDelayed(tick,220);
    }
    private void advance(){
        if(!session.active() || session.paused() || awaiting!=0)return;
        if(!validPositions()){halt();return;}
        TapSequence.Tap tap=session.take(SystemClock.uptimeMillis());
        if(tap==null){ handler.postDelayed(tick,35);return; }
        Path p=new Path();p.moveTo(tap.point.x,tap.point.y);
        GestureDescription gesture=new GestureDescription.Builder()
            .addStroke(new GestureDescription.StrokeDescription(p,0,58)).build();
        awaiting=tap.id;
        try{
            boolean sent=dispatchGesture(gesture,new GestureResultCallback(){
                @Override public void onCompleted(GestureDescription g){result(tap.id,true);}
                @Override public void onCancelled(GestureDescription g){result(tap.id,false);}
            },handler);
            if(!sent)result(tap.id,false);
            else handler.postDelayed(()->{if(awaiting==tap.id)result(tap.id,false);},2500);
        } catch(IllegalStateException|SecurityException ex){result(tap.id,false);}
    }
    private void result(long id,boolean ok){
        if(id!=awaiting)return;
        awaiting=0;session.finish(id,ok,SystemClock.uptimeMillis());render();
        if(!ok)hint("手势未完成，已停止","Gesture interrupted. Stopped.");
        if(session.active() && !session.paused()){
            handler.removeCallbacks(tick);handler.post(tick);
        }
    }
}
