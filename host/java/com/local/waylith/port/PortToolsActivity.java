package com.local.waylith.port;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.Context;
import android.content.DialogInterface;
import android.content.Intent;
import android.content.pm.ShortcutInfo;
import android.content.pm.ShortcutManager;
import android.graphics.drawable.Icon;
import android.os.Build;
import android.os.Bundle;
import android.widget.Toast;

import java.io.File;
import java.io.InputStream;
import java.util.ArrayList;
import java.util.List;

/**
 * Fallback tools menu for phones whose launcher hides or blocks app-icon long-press shortcuts (e.g. HyperOS 4,
 * HarmonyOS / DroidTong). Reachable from:
 *   - in-game Options -> Interface ("移植工具"),
 *   - the subtle startup corner button before the main menu loads,
 *   - the ongoing notification actions (GameService / ImportService),
 *   - Android System Settings -> App Info -> Additional settings in the app (APPLICATION_PREFERENCES).
 * Offers Export Logs, Re-import Game (on tester builds), Open Saves & Mods folder, and pinning standalone desktop
 * shortcuts via ShortcutManager.requestPinShortcut when the launcher supports it.
 */
public final class PortToolsActivity extends Activity
{
    @Override
    protected void onCreate(Bundle savedInstanceState)
    {
        super.onCreate(savedInstanceState);
        showDialog(this, true, null);
    }

    /** True on tester builds (which carry setup/PortSetup.dll or assets/version.txt). */
    static boolean canReimport(Context context)
    {
        try
        {
            File ext = context.getExternalFilesDir(null);
            if (ext != null && new File(ext, "setup/PortSetup.dll").exists())
            {
                return true;
            }
            InputStream in = context.getAssets().open("version.txt");
            in.close();
            return true;
        }
        catch (Throwable ignored)
        {
            return false;
        }
    }

    /** Opens FilesProvider's "存档和 Mod" view, or explains when the phone has no system Files app for it. */
    static void openPlaces(final Context context)
    {
        try
        {
            Intent files = FilesProvider.placesIntent(context);
            if (files != null)
            {
                if (!(context instanceof Activity))
                {
                    files.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                }
                context.startActivity(files);
                return;
            }
        }
        catch (Throwable ignored)
        {
        }
        Toast.makeText(context.getApplicationContext(), "这部手机没有可打开「存档和 Mod」的系统文件应用，请在游戏内用「导入存档 / 导入 Mod」。", Toast.LENGTH_LONG).show();
    }

    /** Resolves one of our bundled vector drawables by name, falling back to a framework icon if absent. */
    static Icon shortcutIcon(Context context, String drawableName, int fallbackRes)
    {
        int id = 0;
        try
        {
            id = context.getResources().getIdentifier(drawableName, "drawable", context.getPackageName());
        }
        catch (Throwable ignored)
        {
        }
        return Icon.createWithResource(context, id != 0 ? id : fallbackRes);
    }

    /** Pins a standalone launcher icon for an action (for launchers that block icon long-press menus). */
    static void pinShortcut(Context context, String id, String label, String iconName, int fallbackRes, Class<?> target)
    {
        if (Build.VERSION.SDK_INT < 26)
        {
            return;
        }
        try
        {
            ShortcutManager manager = context.getSystemService(ShortcutManager.class);
            if (manager == null || !manager.isRequestPinShortcutSupported())
            {
                Toast.makeText(context.getApplicationContext(), "当前桌面不支持创建独立快捷方式，请直接在游戏内「选项 → 界面」或通知栏使用。", Toast.LENGTH_LONG).show();
                return;
            }
            Intent intent = new Intent(Intent.ACTION_VIEW).setClassName(context.getPackageName(), target.getName());
            ShortcutInfo info = new ShortcutInfo.Builder(context, id)
                .setShortLabel(label)
                .setLongLabel(label)
                .setIcon(shortcutIcon(context, iconName, fallbackRes))
                .setIntent(intent)
                .build();
            boolean accepted = manager.requestPinShortcut(info, null);
            Toast.makeText(context.getApplicationContext(), accepted
                ? "已请求在桌面添加「" + label + "」图标（如未出现，请在系统权限里开启「桌面快捷方式」）。"
                : "当前桌面未允许添加快捷方式，请直接在游戏内「选项 → 界面」或通知栏使用。", Toast.LENGTH_LONG).show();
        }
        catch (Throwable t)
        {
            Toast.makeText(context.getApplicationContext(), "未能添加桌面快捷方式：" + t.getMessage(), Toast.LENGTH_LONG).show();
        }
    }

    /** Shows the Port17 tools dialog on the given activity. onHideBootButton may be null when not shown from the boot pill. */
    static void showDialog(final Activity activity, final boolean finishOnDismiss, final Runnable onHideBootButton)
    {
        if (activity.isFinishing() || activity.isDestroyed())
        {
            return;
        }
        final boolean reimport = canReimport(activity);
        final boolean canPin;
        if (Build.VERSION.SDK_INT >= 26)
        {
            ShortcutManager sm = activity.getSystemService(ShortcutManager.class);
            canPin = sm != null && sm.isRequestPinShortcutSupported();
        }
        else
        {
            canPin = false;
        }

        final List<String> labels = new ArrayList<String>();
        final List<Runnable> actions = new ArrayList<Runnable>();

        labels.add("导出诊断日志（保存到 Download/Port17）");
        actions.add(new Runnable()
        {
            @Override
            public void run()
            {
                activity.startActivity(new Intent(activity, ExportLogsActivity.class));
            }
        });

        if (reimport)
        {
            labels.add("重新导入游戏（更换或更新游戏本体）");
            actions.add(new Runnable()
            {
                @Override
                public void run()
                {
                    activity.startActivity(new Intent(activity, ReimportActivity.class));
                }
            });
        }

        labels.add("打开存档和 Mod 目录（系统文件应用）");
        actions.add(new Runnable()
        {
            @Override
            public void run()
            {
                openPlaces(activity);
            }
        });

        if (canPin)
        {
            labels.add("添加桌面图标：导出日志");
            actions.add(new Runnable()
            {
                @Override
                public void run()
                {
                    pinShortcut(activity, "pin-export-logs", "Port17 导出日志", "ic_shortcut_export", android.R.drawable.ic_menu_save, ExportLogsActivity.class);
                }
            });
            if (reimport)
            {
                labels.add("添加桌面图标：重新导入游戏");
                actions.add(new Runnable()
                {
                    @Override
                    public void run()
                    {
                        pinShortcut(activity, "pin-reimport-game", "Port17 重新导入", "ic_shortcut_reimport", android.R.drawable.ic_menu_rotate, ReimportActivity.class);
                    }
                });
            }
        }

        if (onHideBootButton != null)
        {
            labels.add("暂时隐藏左下角「工具」按钮");
            actions.add(onHideBootButton);
        }

        AlertDialog.Builder builder = new AlertDialog.Builder(activity, android.R.style.Theme_DeviceDefault_Dialog_Alert)
            .setTitle("Port17 工具")
            .setItems(labels.toArray(new String[0]), new DialogInterface.OnClickListener()
            {
                @Override
                public void onClick(DialogInterface dialog, int which)
                {
                    if (which >= 0 && which < actions.size())
                    {
                        actions.get(which).run();
                    }
                }
            })
            .setNegativeButton("关闭", null);
        if (finishOnDismiss)
        {
            builder.setOnDismissListener(new DialogInterface.OnDismissListener()
            {
                @Override
                public void onDismiss(DialogInterface dialog)
                {
                    activity.finish();
                }
            });
        }
        builder.show();
    }
}
