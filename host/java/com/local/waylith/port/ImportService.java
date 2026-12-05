package com.local.waylith.port;

import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.app.Service;
import android.content.Context;
import android.content.Intent;
import android.content.pm.ServiceInfo;
import android.graphics.drawable.Icon;
import android.os.Build;
import android.os.IBinder;
import android.util.Log;

/**
 * Keeps the game's process alive while the player's game is imported (MainActivity.prepareGame): a foreground service
 * of its own process, doing nothing. Without it the system's file chooser, or the player looking at another app while
 * the game is copied, leaves the process in the background, and a phone short of memory ends it there within a minute
 * or two (a tester's Redmi Note 13 Pro, 2026-10-20: killed again and again, the import never finished). SetupService
 * does the same for its own process with notification() below.
 */
public final class ImportService extends Service
{
    private static final String CHANNEL = "import";
    static final int ID = 17, SETUP_ID = 18;

    static void start(Context context)
    {
        try
        {
            context.startService(new Intent(context, ImportService.class));
        }
        catch (Throwable problem)
        {
            Log.w("port17", "import service not started", problem);
        }
    }

    static void stop(Context context)
    {
        try
        {
            context.stopService(new Intent(context, ImportService.class));
        }
        catch (Throwable ignored)
        {
        }
    }

    /** The notification of the import; shown only where the player allows the app's notifications, the service runs either way. */
    static Notification notification(Context context, String text)
    {
        return notification(context, CHANNEL, "导入游戏", android.R.drawable.stat_sys_download, text, true, false);
    }

    /** An ongoing notification in a quiet channel of its own (made the first time). */
    static Notification notification(Context context, String channel, String channelName, int icon, String text)
    {
        return notification(context, channel, channelName, icon, text, false, false);
    }

    /** Ongoing notification with optional Export Logs / Re-import actions for phones whose launcher hides icon shortcuts. */
    static Notification notification(Context context, String channel, String channelName, int icon, String text, boolean withExport, boolean withReimport)
    {
        NotificationManager manager = context.getSystemService(NotificationManager.class);
        if (manager != null && manager.getNotificationChannel(channel) == null)
        {
            manager.createNotificationChannel(new NotificationChannel(channel, channelName, NotificationManager.IMPORTANCE_LOW));
        }
        Notification.Builder builder = new Notification.Builder(context, channel)
            .setSmallIcon(icon)
            .setContentTitle("Port17")
            .setContentText(text)
            .setOngoing(true);
        int piFlags = PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE;
        if (withExport)
        {
            Intent exp = new Intent(context, ExportLogsActivity.class).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            PendingIntent pi = PendingIntent.getActivity(context, 101, exp, piFlags);
            builder.addAction(new Notification.Action.Builder(
                Icon.createWithResource(context, android.R.drawable.ic_menu_save), "导出日志", pi).build());
        }
        if (withReimport && PortToolsActivity.canReimport(context))
        {
            Intent re = new Intent(context, ReimportActivity.class).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            PendingIntent pi = PendingIntent.getActivity(context, 102, re, piFlags);
            builder.addAction(new Notification.Action.Builder(
                Icon.createWithResource(context, android.R.drawable.ic_menu_rotate), "重新导入游戏", pi).build());
        }
        return builder.build();
    }

    /** Makes the service a foreground one (a data transfer); false where the system does not allow it now. */
    static boolean goForeground(Service service, int id, String text)
    {
        return goForeground(service, id, notification(service, text));
    }

    static boolean goForeground(Service service, int id, Notification notification)
    {
        try
        {
            if (Build.VERSION.SDK_INT >= 29)
            {
                service.startForeground(id, notification, ServiceInfo.FOREGROUND_SERVICE_TYPE_DATA_SYNC);
            }
            else
            {
                service.startForeground(id, notification);
            }
            return true;
        }
        catch (Throwable problem)
        {
            Log.w("port17", "not a foreground service", problem);
            return false;
        }
    }

    @Override
    public int onStartCommand(Intent intent, int flags, int startId)
    {
        goForeground(this, ID, "正在导入游戏文件，请稍候");
        return START_NOT_STICKY;
    }

    /** Swiped away in the recent apps while the game is imported: the import ends (MainActivity.endImport). */
    @Override
    public void onTaskRemoved(Intent rootIntent)
    {
        MainActivity.endImport(this, "the app was swiped away in the recent apps");
    }

    @Override
    public IBinder onBind(Intent intent)
    {
        return null;
    }
}
