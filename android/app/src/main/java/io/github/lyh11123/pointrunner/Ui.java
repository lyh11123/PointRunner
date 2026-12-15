package io.github.lyh11123.pointrunner;

import android.content.Context;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.view.Gravity;
import android.view.View;
import android.widget.LinearLayout;
import android.widget.TextView;

final class Ui {
    static final int INK=0xff123c3e, GREEN=0xff006d60, MINT=0xffb9f2dd, WHITE=0xffffffff;
    static String t(Context c,String zh,String en) {
        return "zh".equals(c.getResources().getConfiguration().getLocales().get(0).getLanguage()) ? zh : en;
    }
    static int dp(Context c,int n) {return Math.round(n*c.getResources().getDisplayMetrics().density);}
    static GradientDrawable bg(Context c,int color,int radius) {
        GradientDrawable shape=new GradientDrawable();
        shape.setColor(color);
        shape.setCornerRadius(dp(c,radius));
        return shape;
    }
    static TextView text(Context c,String s,int size,int color,boolean bold) {
        TextView v=new TextView(c);
        v.setText(s); v.setTextColor(color); v.setTextSize(size);
        if(bold)v.setTypeface(Typeface.DEFAULT_BOLD);
        v.setLineSpacing(0,1.08f);
        return v;
    }
    static TextView button(Context c,String s,int color,int foreground,View.OnClickListener action) {
        TextView v=text(c,s,15,foreground,true);
        v.setGravity(Gravity.CENTER);
        v.setPadding(dp(c,5),dp(c,6),dp(c,5),dp(c,6));
        v.setMinHeight(dp(c,46)); v.setFocusable(true);
        v.setBackground(bg(c,color,12)); v.setOnClickListener(action);
        return v;
    }
    static void add(LinearLayout host,View child,int margin) {
        LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,-2);
        p.topMargin=dp(host.getContext(),margin);
        host.addView(child,p);
    }
}
