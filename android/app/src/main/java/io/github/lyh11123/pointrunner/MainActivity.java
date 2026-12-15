package io.github.lyh11123.pointrunner;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.Intent;
import android.os.Bundle;
import android.provider.Settings;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;
import static io.github.lyh11123.pointrunner.Ui.*;

public final class MainActivity extends Activity {
    private TextView status,control;
    private String words(String zh,String en){return t(this,zh,en);}
    @Override protected void onCreate(Bundle saved) {
        super.onCreate(saved);
        ScrollView page=new ScrollView(this);
        page.setBackgroundColor(0xfff1f6f3);
        LinearLayout body=new LinearLayout(this);
        body.setOrientation(LinearLayout.VERTICAL);
        int p=dp(this,22);
        body.setPadding(p,p,p,p);
        if (android.os.Build.VERSION.SDK_INT >= 30) {
            page.setOnApplyWindowInsetsListener((v,i)->{
                android.graphics.Insets bounds=i.getInsets(android.view.WindowInsets.Type.systemBars()
                    | android.view.WindowInsets.Type.displayCutout());
                v.setPadding(bounds.left,bounds.top,bounds.right,bounds.bottom);
                return i;
            });
        } else {
            page.setFitsSystemWindows(true);
        }
        page.addView(body);
        add(body,text(this,"PointRunner",32,INK,true),8);
        add(body,text(this,words("多点连点器  ·  安卓预览版 0.1.0","Multi-point tapper  ·  Android preview 0.1.0"),15,GREEN,true),3);
        LinearLayout card=new LinearLayout(this);
        card.setOrientation(LinearLayout.VERTICAL);
        card.setPadding(p,p,p,p); card.setBackground(bg(this,INK,22));
        status=text(this,"",19,MINT,true);
        add(card,status,0);
        add(card,text(this,words("服务只在你主动开启后工作。点按会占用触摸输入，切换应用会清空点位。","Enable the service manually. Taps can interrupt touch input. Switching apps clears your points."),15,WHITE,false),10);
        control=button(this,"",MINT,INK,v->toggle());
        add(card,control,18); add(body,card,22);
        add(body,text(this,words("第一次试跑","Your first run"),21,INK,true),26);
        row(body,"01","显示悬浮条，打开目标应用。拖动顶部计数区，让悬浮条避开点位。","Show the toolbar and open your target app. Drag the counter clear of your tap positions.");
        row(body,"02","点「取点」，再轻触目标位置。取点时不会点击下方按钮。用「设置」调整每点等待和总轮数。","Tap Pick and touch a position to record it without activating the button. Set delays and rounds in Edit.");
        row(body,"03","先跑一轮。点「暂停」保留进度，点「停止」结束。切勿在支付、发送消息、删除等界面使用。","Try one round first. Pause preserves progress. Stop ends the run. Avoid payments, messaging or destructive actions.");
        add(body,button(this,words("系统无障碍设置","Accessibility settings"),WHITE,GREEN,v->settings()),22);
        add(body,text(this,words("不联网，不读取屏幕文字。点位仅存在内存中。在系统设置中关闭服务即可撤销权限。","No network or screen text access. Points stay in memory. Disable the service in system settings to revoke access."),13,0xff496261,false),14);
        setContentView(page);
    }
    private void row(LinearLayout body,String no,String zh,String en) {
        add(body,text(this,no+"   "+words(zh,en),16,INK,false),13);
    }
    private void settings() {
        startActivity(new Intent(Settings.ACTION_ACCESSIBILITY_SETTINGS));
    }
    private void toggle() {
        RunnerService service=RunnerService.live;
        if(service==null){
            new AlertDialog.Builder(this).setTitle(words("启用前请确认","Before enabling"))
                .setMessage(words("无障碍服务会读取前台窗口的应用标识，用于在切换时停止。服务会按你的指令发送触摸手势，可能打断手动操作。不会读取聊天文字或上传数据。","The service observes app identifiers to stop when you switch apps. It sends gestures only at your request and may interrupt your touch. It does not read chat text or upload data."))
                .setNegativeButton(android.R.string.cancel,null)
                .setPositiveButton(words("去设置","Open settings"),(d,w)->settings()).show();
        } else {
            if(service.visible()) service.dismiss(); else service.showBar();
            refresh();
        }
    }
    @Override protected void onResume(){super.onResume();refresh();}
    @Override public void onWindowFocusChanged(boolean focus){super.onWindowFocusChanged(focus);if(focus)refresh();}
    private void refresh() {
        if(status==null)return;
        RunnerService service=RunnerService.live;
        boolean shown=service!=null && service.visible();
        status.setText(service==null?words("无障碍服务未连接","Service disconnected"):
            shown?words("悬浮条已显示","Toolbar visible"):words("已连接，等待操作","Connected and idle"));
        control.setText(service==null?words("启用无障碍服务","Enable accessibility"):
            shown?words("收起悬浮条","Hide toolbar"):words("显示悬浮条","Show toolbar"));
    }
}
