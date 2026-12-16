package com.mindarena.updater;

import android.app.Activity;
import android.content.Intent;
import android.net.Uri;
import android.os.Build;
import android.provider.Settings;

import java.io.File;

/**
 * Native Android APK installer bridge invoked from Unity C# via AndroidJavaClass.
 * Handles API 26+ Unknown App Sources permission check and launches Android PackageInstaller.
 */
public class ApkInstaller {

    public static String getUpdateDirectory(Activity activity) {
        File dir = activity.getExternalFilesDir("updates");
        if (dir == null) {
            dir = new File(activity.getFilesDir(), "updates");
        }
        if (!dir.exists()) {
            dir.mkdirs();
        }
        return dir.getAbsolutePath();
    }

    public static boolean canInstallPackages(Activity activity) {
        if (activity == null) return false;
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            return activity.getPackageManager().canRequestPackageInstalls();
        }
        return true;
    }

    public static void openInstallPermissionSettings(final Activity activity) {
        if (activity == null) return;
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            activity.runOnUiThread(new Runnable() {
                @Override
                public void run() {
                    Intent intent = new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES);
                    intent.setData(Uri.parse("package:" + activity.getPackageName()));
                    intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                    activity.startActivity(intent);
                }
            });
        }
    }

    /**
     * Launches Android Package Installer for the given APK filename inside getUpdateDirectory().
     * Returns: "OK", "NEED_PERMISSION", or "ERROR:<reason>".
     */
    public static String installApk(final Activity activity, final String fileName) {
        if (activity == null || fileName == null || fileName.isEmpty()) {
            return "ERROR:Invalid arguments";
        }
        if (!canInstallPackages(activity)) {
            openInstallPermissionSettings(activity);
            return "NEED_PERMISSION";
        }

        File dir = new File(getUpdateDirectory(activity));
        File apk = new File(dir, fileName);
        if (!apk.exists() || apk.length() <= 0) {
            return "ERROR:APK file not found at " + apk.getAbsolutePath();
        }

        final String authority = activity.getPackageName() + ".apkprovider";
        final Uri contentUri = new Uri.Builder()
                .scheme("content")
                .authority(authority)
                .appendPath(fileName)
                .build();

        try {
            activity.runOnUiThread(new Runnable() {
                @Override
                public void run() {
                    Intent intent = new Intent(Intent.ACTION_VIEW);
                    intent.setDataAndType(contentUri, "application/vnd.android.package-archive");
                    intent.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION | Intent.FLAG_ACTIVITY_NEW_TASK);
                    activity.startActivity(intent);
                }
            });
            return "OK";
        } catch (Exception e) {
            return "ERROR:" + e.getMessage();
        }
    }
}
