package com.pccreatormobile.pccreatorx;

import android.content.ContentResolver;
import android.content.ContentValues;
import android.content.Context;
import android.net.Uri;
import android.os.Build;
import android.os.VibrationEffect;
import android.os.Vibrator;
import android.provider.MediaStore;
import java.io.File;
import java.io.FileInputStream;
import java.io.OutputStream;

// One bridge per game instance. Never retain the Unity Activity across a recreation.
public final class PcxDevice {
    private final Context context;
    private Vibrator motor;
    private final VibrationEffect[] effects = new VibrationEffect[3];
    private final long[] warning = {0, 18, 60, 18};

    public PcxDevice(Context activity) {
        context = activity.getApplicationContext();
        try {
            motor = (Vibrator)context.getSystemService(Context.VIBRATOR_SERVICE);
            if (motor == null || !motor.hasVibrator()) { motor = null; return; }
            boolean adjustable = motor.hasAmplitudeControl();
            effects[0] = VibrationEffect.createOneShot(15, adjustable ? 74 : -1);
            effects[1] = VibrationEffect.createOneShot(30, adjustable ? 128 : -1);
            effects[2] = VibrationEffect.createWaveform(warning, -1);
        } catch (RuntimeException unavailable) { motor = null; }
    }

    @SuppressWarnings("deprecation")
    public void pulse(int index) {
        if (motor == null) return;
        try {
            motor.vibrate(effects[index]);
        } catch (RuntimeException unsupported) {
            try {
                if (index == 2) motor.vibrate(warning, -1);
                else motor.vibrate(index == 0 ? 15 : 30);
            } catch (RuntimeException denied) { motor = null; }
        }
    }

    public boolean publish(String path) {
        if (Build.VERSION.SDK_INT < 29) return false;
        File file = new File(path);
        ContentResolver resolver = context.getContentResolver();
        Uri row = null;
        try {
            ContentValues values = new ContentValues();
            values.put(MediaStore.Images.Media.DISPLAY_NAME, file.getName());
            values.put(MediaStore.Images.Media.MIME_TYPE, "image/png");
            values.put(MediaStore.Images.Media.RELATIVE_PATH, "Pictures/PC Creator X");
            values.put(MediaStore.Images.Media.IS_PENDING, 1);
            row = resolver.insert(MediaStore.Images.Media.getContentUri(MediaStore.VOLUME_EXTERNAL_PRIMARY), values);
            if (row == null) return false;
            try (FileInputStream in = new FileInputStream(file);
                 OutputStream out = resolver.openOutputStream(row, "w")) {
                if (out == null) return false;
                byte[] buffer = new byte[65536];
                int n;
                while ((n = in.read(buffer)) != -1) out.write(buffer, 0, n);
            }
            values.clear();
            values.put(MediaStore.Images.Media.IS_PENDING, 0);
            if (resolver.update(row, values, null, null) != 1) return false;
            row = null;
            return true;
        } catch (Exception failed) {
            return false;
        } finally {
            if (row != null) {
                try { resolver.delete(row, null, null); } catch (RuntimeException ignored) {}
            }
        }
    }
}
