using System;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using Waylith.Rendering;

namespace PortMobile
{
	/// <summary>
	/// Textures drawn through a descriptor set the engine keeps from frame to frame are marked used while they are drawn,
	/// as the engine marks those of the sets it writes.
	///
	/// The engine notes a texture's last use (GpuTextureAllocation.MarkUsed: the frame, and an order number for "least
	/// recently used") when it writes the texture into a descriptor set. Sets written anew each frame do that each frame,
	/// but MeshBatchRenderer keeps two kinds from frame to frame (a material's persistent set, GetOrCreateCachedMaterialSet;
	/// an instanced draw's, GetOrCreateInstancedMaterialSet) and hands them out again without marking anything. So a
	/// building or a pawn on screen the whole time keeps the use of the frame its set was written in, and looks unused to
	/// the two that let textures go by their last use: the engine's residency, which on a phone (no slower memory to move
	/// a texture to) lets the least recently used go when graphics memory runs short, and ColdTextures (not drawn for ten
	/// minutes). Either let go a texture still being drawn; the next frame wrote the set again, read the texture back from
	/// the cache and put it up again. A tester's Dimensity 820 (7.5 GB, 88 mods, 1.7.4985, 2026-11-08) let 20 409 textures
	/// go in 8.6 hours and put 19 554 up again (130 s of the main thread, up to 44 ms for one); with the camera still for
	/// minutes 1 to 13 came back every 10 s, and once memory was short one Milira body texture came back every 2 to 7 s.
	/// The test package on 1.7.5000 (a quick test map, paused, the camera still for two minutes): of the textures
	/// ColdTextures then took for not drawn for 120 s, 64 came back within 20 s before this, none with it.
	/// Each kept set is looked through every 16th frame, the sets taking turns by their binding's number: the engine counts
	/// a texture idle only after 60 frames without a use, and looking through all of them every frame would cost about
	/// 140 us of the render thread there (545 sets a frame, 257 ns each); this way about a sixteenth of that.
	/// Only on engines that sort what they let go by a copy of the use order taken before the sort (1.7.4998 on): the
	/// older ones read the live numbers while sorting, and marking them from the render thread meanwhile would make their
	/// "IComparer.Compare() method returns inconsistent results" (the same tester's 1.7.4985 crash) more likely.
	/// mobile.txt markKeptSets=0 leaves the engine as it is; keptSetsTiming=1 reports the counts and the cost every minute.
	/// </summary>
	internal static class KeptSetUse
	{
		private const int Slots = 16;
		// A power of two, well below the engine's 60 frames (TextureResidency.MayEvict).
		private const int Every = 16;
		private static Func<long> frameSerial;
		private static Func<GpuTextureAllocation, long> lastUseFrame;

		public static void Start(Harmony harmony)
		{
			try
			{
				if (Settings.Get("markKeptSets", 1) == 0)
				{
					Console.WriteLine("[mobile] kept sets: left as the engine has them (markKeptSets=0 in mobile.txt)");
					return;
				}
				BindingFlags any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
				Assembly waylith = typeof(Texture).Assembly;
				// 1.7.4998 on: List<(Texture, GpuTextureAllocation, long)>, the long being the use order copied before the sort.
				FieldInfo candidates = waylith.GetType("Waylith.Rendering.TextureResidency")?.GetField("Candidates", any);
				Type item = candidates != null && candidates.FieldType.IsGenericType ? candidates.FieldType.GetGenericArguments()[0] : null;
				if (item == null || !item.IsGenericType || item.GetGenericArguments().Length != 3)
				{
					Console.WriteLine("[mobile] kept sets: this engine sorts by the live use order; left as it is");
					return;
				}
				MethodInfo serialGetter = waylith.GetType("Waylith.Rendering.GpuTextureService")?.GetProperty("RenderFrameSerial", any)?.GetGetMethod(true);
				MethodInfo usedGetter = typeof(GpuTextureAllocation).GetProperty("LastUseFrame", any)?.GetGetMethod(true);
				MethodInfo cached = AccessTools.Method(typeof(MeshBatchRenderer), "GetOrCreateCachedMaterialSet", new[] { typeof(MaterialBinding) });
				MethodInfo instanced = AccessTools.Method(typeof(MeshBatchRenderer), "GetOrCreateInstancedMaterialSet", new[] { typeof(FinalDrawItem), typeof(InstancedDrawInfo) });
				if (serialGetter == null || usedGetter == null || cached == null || instanced == null)
				{
					Console.WriteLine("[mobile] kept sets: the engine is not as expected; left as it is");
					return;
				}
				frameSerial = (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), serialGetter);
				lastUseFrame = (Func<GpuTextureAllocation, long>)Delegate.CreateDelegate(typeof(Func<GpuTextureAllocation, long>), usedGetter);
				harmony.Patch(cached, postfix: new HarmonyMethod(typeof(KeptSetUse), nameof(AfterCachedSet)));
				harmony.Patch(instanced, postfix: new HarmonyMethod(typeof(KeptSetUse), nameof(AfterInstancedSet)));
				Console.WriteLine("[mobile] kept sets: textures drawn through a descriptor set kept from frame to frame are marked used while drawn (each set every " + Every + " frames)");
			}
			catch (Exception e)
			{
				Console.WriteLine("[mobile] kept sets: not installed: " + e.Message);
			}
		}

		public static void AfterCachedSet(MaterialBinding binding)
		{
			Turn(binding, in binding.Resources);
		}

		public static void AfterInstancedSet(FinalDrawItem draw)
		{
			Turn(draw.Binding, in draw.Resources);
		}

		private static void Turn(MaterialBinding binding, in MaterialTextureResourceSet<Texture> resources)
		{
			long now = frameSerial();
			// Counted without a lock: the render thread asks for sets, and so does the main thread when it bakes a portrait
			// (CameraTextureBaker); a count may be a little off, nothing more.
			calls++;
			if (binding != null && ((binding.Id + now) & (Every - 1)) == 0)
			{
				looked++;
				marks += MarkSet(in resources, now);
			}
			if (now != countedFrame)
			{
				if (countedFrame >= 0 && ++frames >= 3600)
				{
					if (timing || !told)
					{
						told = true;
						Console.WriteLine("[mobile] kept sets over " + frames + " frames: " + (calls / frames) + " sets handed out a frame, " + (looked / frames) + " looked through, " + (marks / frames) + " textures marked"
							+ (timing ? Cost(in resources, now) : ""));
					}
					frames = 0;
					calls = looked = marks = 0;
				}
				countedFrame = now;
			}
		}

		private static int MarkSet(in MaterialTextureResourceSet<Texture> resources, long now)
		{
			int marked = 0;
			for (int i = 0; i < Slots; i++)
			{
				GpuTextureAllocation gpu = resources[i]?.GpuResource;
				// Once a frame is enough (a texture drawn by many draws).
				if (gpu != null && lastUseFrame(gpu) != now)
				{
					gpu.MarkUsed();
					marked++;
				}
			}
			return marked;
		}

		// keptSetsTiming=1: what looking through one set costs, timed over 10 000 rounds of the set at hand (marked already,
		// as most are), and what the timer itself costs.
		private static string Cost(in MaterialTextureResourceSet<Texture> resources, long now)
		{
			const int Rounds = 10000;
			long t0 = Stopwatch.GetTimestamp();
			for (int k = 0; k < Rounds; k++)
			{
				MarkSet(in resources, now);
			}
			long t1 = Stopwatch.GetTimestamp();
			long empty = 0;
			for (int k = 0; k < 1000; k++)
			{
				long a = Stopwatch.GetTimestamp();
				empty += Stopwatch.GetTimestamp() - a;
			}
			double ns = 1e9 / Stopwatch.Frequency;
			return ", " + ((t1 - t0) * ns / Rounds).ToString("0", CultureInfo.InvariantCulture) + " ns a set looked through (the timer " + (empty * ns / 1000).ToString("0", CultureInfo.InvariantCulture) + " ns)";
		}

		private static readonly bool timing = Settings.Get("keptSetsTiming", 0) != 0;
		private static bool told;
		private static long calls, looked, marks, countedFrame = -1;
		private static int frames;
	}
}
