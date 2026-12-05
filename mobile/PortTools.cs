using System;
using System.IO;
using System.Runtime.InteropServices;
using RimWorld;
using UnityEngine;
using Verse;

namespace PortMobile
{
	/// <summary>
	/// In-game access to the APK's helper tools ("导出日志", "重新导入游戏", "存档和 Mod", and pinning standalone
	/// desktop shortcuts): on some HyperOS 4 and HarmonyOS launchers, long-pressing the app icon shows no shortcuts.
	/// Drawn as a compact row at the bottom of Options -> Interface (Counters.OptionRow), and also hides the native
	/// startup corner button once the main menu is up (NotifyGameReady).
	/// </summary>
	internal static class PortTools
	{
		[DllImport("glfw")] private static extern int glfwAndroidExportLogs();
		[DllImport("glfw")] private static extern int glfwAndroidReimportGame();
		[DllImport("glfw")] private static extern int glfwAndroidOpenPlaces();
		[DllImport("glfw")] private static extern int glfwAndroidOpenPortTools();
		[DllImport("glfw")] private static extern void glfwAndroidHideBootTools();

		private static bool? reimportAvailable;

		/// <summary>True on tester builds (which carry setup/PortSetup.dll beside the game folder).</summary>
		public static bool CanReimport()
		{
			if (!reimportAvailable.HasValue)
			{
				try
				{
					string setup = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "setup", "PortSetup.dll"));
					reimportAvailable = File.Exists(setup);
				}
				catch (Exception)
				{
					reimportAvailable = false;
				}
			}
			return reimportAvailable.Value;
		}

		/// <summary>Called once the main menu starts: hides the pre-boot corner "工具" button on MainActivity.</summary>
		public static void NotifyGameReady()
		{
			try
			{
				glfwAndroidHideBootTools();
			}
			catch (Exception)
			{
				// Older APK without glfwAndroidHideBootTools.
			}
		}

		public static void OpenExportLogs()
		{
			Invoke("exportLogs", glfwAndroidExportLogs);
		}

		public static void OpenReimport()
		{
			Invoke("reimportGame", glfwAndroidReimportGame);
		}

		public static void OpenPlaces()
		{
			Invoke("openPlaces", glfwAndroidOpenPlaces);
		}

		public static void OpenNativeTools()
		{
			Invoke("openPortTools", glfwAndroidOpenPortTools);
		}

		private static void Invoke(string name, Func<int> call)
		{
			try
			{
				if (call() != 0)
				{
					return;
				}
			}
			catch (EntryPointNotFoundException)
			{
				Messages.Message(Texts.Chinese
					? "当前安装的是旧版安装包，请覆盖安装最新版 Port17 安装包以在游戏内使用此功能。"
					: "This APK is older than the in-game tool buttons; install the latest Port17 APK to use them here.",
					MessageTypeDefOf.RejectInput, historical: false);
				return;
			}
			catch (Exception e)
			{
				Console.WriteLine("[mobile] port tools (" + name + "): " + e.Message);
			}
			Messages.Message(Texts.Chinese ? "未能打开工具窗口，请稍后重试。" : "Could not open the tool window.", MessageTypeDefOf.RejectInput, historical: false);
		}

		/// <summary>Compact row at the bottom of Options -> Interface (Counters.OptionRow).</summary>
		public static void OptionRow(Listing_Standard listing)
		{
			bool chinese = Texts.Chinese;
			bool reimport = CanReimport();
			listing.Gap(6f);
			listing.Label(chinese ? "移植工具（桌面无法长按图标时可在此使用）" : "Port tools (when the launcher hides icon shortcuts)");
			Rect row = listing.GetRect(30f);
			int count = reimport ? 4 : 3;
			float gap = 6f;
			float width = (row.width - gap * (count - 1)) / count;
			int idx = 0;

			if (Widgets.ButtonText(new Rect(row.x + (width + gap) * idx++, row.y, width, row.height), chinese ? "导出日志" : "Export logs"))
			{
				OpenExportLogs();
			}
			if (reimport && Widgets.ButtonText(new Rect(row.x + (width + gap) * idx++, row.y, width, row.height), chinese ? "重新导入游戏" : "Reimport game"))
			{
				OpenReimport();
			}
			if (Widgets.ButtonText(new Rect(row.x + (width + gap) * idx++, row.y, width, row.height), chinese ? "存档和 Mod" : "Saves & Mods"))
			{
				OpenPlaces();
			}
			if (Widgets.ButtonText(new Rect(row.x + (width + gap) * idx++, row.y, width, row.height), chinese ? "桌面图标…" : "Shortcuts…"))
			{
				OpenNativeTools();
			}
			listing.Gap(listing.verticalSpacing);
		}
	}
}
