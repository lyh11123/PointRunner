package io.github.lyh11123.smoke;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.DialogInterface;
import android.os.Looper;
import android.view.View;
import android.widget.TextView;

import java.util.ArrayList;
import java.util.List;

import io.github.lyh11123.pointrunner.MainActivity;
import io.github.lyh11123.testtarget.TargetActivity;
import org.junit.Test;
import org.junit.runner.RunWith;
import org.robolectric.Robolectric;
import org.robolectric.RobolectricTestRunner;
import org.robolectric.android.controller.ActivityController;
import org.robolectric.annotation.Config;
import org.robolectric.shadows.ShadowAlertDialog;
import org.robolectric.shadows.ShadowLog;

import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertFalse;
import static org.junit.Assert.assertNotNull;
import static org.junit.Assert.assertNull;
import static org.junit.Assert.assertTrue;
import static org.robolectric.Shadows.shadowOf;

@RunWith(RobolectricTestRunner.class)
@Config(manifest = Config.NONE, sdk = 35)
public class ActivitySmokeTest {
    @Test
    public void fixtureRecordsClicksInOrderAndRestoresTheResult() {
        try (ActivityController<TargetActivity> fixture =
                     Robolectric.buildActivity(TargetActivity.class).setup()) {
            TargetActivity activity = fixture.get();
            assertEquals("Received: ", visible(activity, "Received:").getText().toString());
            View a = visible(activity, "A");
            View b = visible(activity, "B");
            int gutter = Math.round(95 * activity.getResources().getDisplayMetrics().density);
            int limit = activity.getWindow().getDecorView().getWidth() - gutter;
            assertTrue(a.getHeight() > 0 && b.getHeight() > 0 && a.getBottom() <= b.getTop());
            assertTrue(a.getRight() <= limit && b.getRight() <= limit);
            assertTrue(a.performClick());
            assertEquals("Received: A", visible(activity, "Received:").getText().toString());
            assertTrue(b.performClick());
            assertEquals("Received: AB", visible(activity, "Received:").getText().toString());

            List<ShadowLog.LogItem> logs = ShadowLog.getLogsForTag("PointRunnerFixture");
            assertEquals(2, logs.size());
            assertTrue(logs.get(0).msg.matches("tap=A index=1 elapsedMs=[0-9]+"));
            assertTrue(logs.get(1).msg.matches("tap=B index=2 elapsedMs=[0-9]+"));

            activity = fixture.recreate().get();
            assertEquals("Received: AB", visible(activity, "Received:").getText().toString());
            assertTrue(visible(activity, "Clear").performClick());
            assertEquals("Received: ", visible(activity, "Received:").getText().toString());
        }
    }

    @Test
    public void mainActivityShowsPointRunner() {
        try (ActivityController<MainActivity> app =
                     Robolectric.buildActivity(MainActivity.class).setup()) {
            assertEquals("PointRunner", visible(app.get(), "PointRunner").getText().toString());
        }
    }

    @Test
    @Config(qualifiers = "en-rUS")
    public void cancellingConsentLeavesTheServiceDisconnectedAndSettingsClosed() {
        try (ActivityController<MainActivity> app =
                     Robolectric.buildActivity(MainActivity.class).setup()) {
            MainActivity activity = app.get();
            visible(activity, "Service disconnected");
            assertTrue(visible(activity, "Enable accessibility").performClick());
            AlertDialog dialog = ShadowAlertDialog.getLatestAlertDialog();
            assertNotNull(dialog);
            assertTrue(dialog.isShowing());
            assertEquals("Before enabling", shadowOf(dialog).getTitle().toString());
            assertNull(shadowOf(activity).getNextStartedActivity());

            assertTrue(dialog.getButton(DialogInterface.BUTTON_NEGATIVE).performClick());
            shadowOf(Looper.getMainLooper()).idle();
            assertFalse(dialog.isShowing());
            assertNull(shadowOf(activity).getNextStartedActivity());
            assertNull(shadowOf(activity).getNextStartedService());
            visible(activity, "Service disconnected");
        }
    }

    private static TextView visible(Activity activity, String prefix) {
        ArrayList<View> matches = new ArrayList<>();
        View content = activity.findViewById(android.R.id.content);
        content.findViewsWithText(matches, prefix, View.FIND_VIEWS_WITH_TEXT);
        for (View view : matches) {
            if (view instanceof TextView && view.isShown()) {
                TextView text = (TextView) view;
                if (text.getText().toString().startsWith(prefix)) return text;
            }
        }
        throw new AssertionError("Missing visible text beginning with " + prefix);
    }
}
