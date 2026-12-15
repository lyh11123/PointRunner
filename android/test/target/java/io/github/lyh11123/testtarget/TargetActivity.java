package io.github.lyh11123.testtarget;

import android.app.Activity;
import android.os.Bundle;
import android.os.SystemClock;
import android.util.Log;
import android.view.Gravity;
import android.view.View;
import android.widget.Button;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.TextView;

import static android.view.ViewGroup.LayoutParams.MATCH_PARENT;
import static android.view.ViewGroup.LayoutParams.WRAP_CONTENT;

public final class TargetActivity extends Activity {
    private final StringBuilder received = new StringBuilder();
    private TextView result;

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        if (state != null) received.append(state.getString("received", ""));

        FrameLayout root = new FrameLayout(this);
        root.setFitsSystemWindows(true);
        LinearLayout column = new LinearLayout(this);
        column.setOrientation(LinearLayout.VERTICAL);
        // Reserve the right edge for the controller, even in landscape.
        column.setPadding(dp(12), dp(8), dp(104), dp(8));
        root.addView(column, MATCH_PARENT, MATCH_PARENT);

        // Fixed result height keeps both tap coordinates stable as the text wraps.
        result = new TextView(this);
        result.setGravity(Gravity.CENTER_VERTICAL);
        result.setTextSize(18);
        showResult();
        column.addView(result, MATCH_PARENT, dp(72));
        column.addView(button("A", v -> record("A")), new LinearLayout.LayoutParams(MATCH_PARENT, 0, 1));
        column.addView(button("B", v -> record("B")), new LinearLayout.LayoutParams(MATCH_PARENT, 0, 1));
        column.addView(button("Clear", v -> {
            received.setLength(0);
            showResult();
        }), MATCH_PARENT, WRAP_CONTENT);
        setContentView(root);
    }

    private Button button(String label, View.OnClickListener listener) {
        Button button = new Button(this);
        button.setAllCaps(false);
        button.setText(label);
        button.setOnClickListener(listener);
        return button;
    }

    private void record(String label) {
        long elapsedMs = SystemClock.elapsedRealtime();
        received.append(label);
        Log.i("PointRunnerFixture", "tap=" + label + " index=" + received.length()
                + " elapsedMs=" + elapsedMs);
        showResult();
    }

    private void showResult() {
        result.setText("Received: " + received);
    }

    @Override
    protected void onSaveInstanceState(Bundle state) {
        state.putString("received", received.toString());
        super.onSaveInstanceState(state);
    }

    private int dp(int value) {
        return Math.round(value * getResources().getDisplayMetrics().density);
    }
}
