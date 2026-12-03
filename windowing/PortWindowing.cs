using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using Waylith.Windowing;

namespace PortWindowing
{
	/// <summary>
	/// Waylith.Windowing backend for the Android NativeActivity host (1.7.5028+, where the engine moved from
	/// Brutal.Glfw to Waylith.Windowing). Built as a separate assembly (PortWindowing.dll) and loaded by
	/// hooks/StartupHook.cs only when Waylith.Windowing.dll is next to the game, so PortHooks.dll keeps zero
	/// dependency on Waylith.Windowing and stays compatible with 1.7.4982-5005.
	///
	/// Everything on the native side stays in libglfw.so (host/glfw/glfw_android.c): the activity's ANativeWindow,
	/// the raw finger queue (PortMobile.Touch), injected mouse/key/scroll events, soft keyboard (TextInputView),
	/// render-size scaling (ResolutionChoice), cutouts, clipboard, URL/folder openers and performance hints.
	/// This adapter wraps libglfw.so as a Waylith.Windowing IPlatform + IWindow so the entire mobile layer works
	/// unchanged.
	/// </summary>
	public static class Entry
	{
		private static bool started;

		public static void Start(Harmony harmony)
		{
			if (started)
			{
				return;
			}
			started = true;
			MethodInfo run = AccessTools.Method(typeof(WindowingPlatform), nameof(WindowingPlatform.Run), new[] { typeof(IApplicationHandler), typeof(PlatformOptions) });
			if (run == null)
			{
				Console.WriteLine("[port17] windowing: WindowingPlatform.Run not found; left as it is");
				return;
			}
			harmony.Patch(run, prefix: new HarmonyMethod(typeof(Entry), nameof(BeforeRun)));
			Console.WriteLine("[port17] windowing: Waylith.Windowing routed through the Android host (libglfw.so)");
		}

		public static bool BeforeRun(IApplicationHandler app, PlatformOptions options, ref int __result)
		{
			if (options != null && (options.Backend == Backend.Headless || options.Backend == Backend.Offscreen))
			{
				return true;
			}
			__result = AndroidGlfwPlatform.Run(app, options ?? new PlatformOptions());
			return false;
		}
	}

	internal static class Native
	{
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void SizeCb(IntPtr win, int w, int h);
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void CloseCb(IntPtr win);
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void FocusCb(IntPtr win, int focused);
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void CursorCb(IntPtr win, double x, double y);
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void ButtonCb(IntPtr win, int button, int action, int mods);
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void ScrollCb(IntPtr win, double dx, double dy);
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void KeyCb(IntPtr win, int key, int scancode, int action, int mods);
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void CharCb(IntPtr win, uint codepoint);
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void SurfaceCb(IntPtr nativeWindow, int width, int height);

		[DllImport("glfw")] public static extern int glfwInit();
		[DllImport("glfw")] public static extern void glfwTerminate();
		[DllImport("glfw")] public static extern int glfwVulkanSupported();
		[DllImport("glfw")] public static extern IntPtr glfwCreateWindow(int width, int height, [MarshalAs(UnmanagedType.LPUTF8Str)] string title, IntPtr monitor, IntPtr share);
		[DllImport("glfw")] public static extern void glfwDestroyWindow(IntPtr win);
		[DllImport("glfw")] public static extern int glfwWindowShouldClose(IntPtr win);
		[DllImport("glfw")] public static extern void glfwSetWindowShouldClose(IntPtr win, int value);
		[DllImport("glfw")] public static extern void glfwSetWindowTitle(IntPtr win, [MarshalAs(UnmanagedType.LPUTF8Str)] string title);
		[DllImport("glfw")] public static extern void glfwGetFramebufferSize(IntPtr win, out int width, out int height);
		[DllImport("glfw")] public static extern void glfwSetWindowSize(IntPtr win, int width, int height);
		[DllImport("glfw")] public static extern void glfwGetCursorPos(IntPtr win, out double x, out double y);
		[DllImport("glfw")] public static extern void glfwSetCursorPos(IntPtr win, double x, double y);
		[DllImport("glfw")] public static extern void glfwPollEvents();
		[DllImport("glfw")] public static extern void glfwWaitEventsTimeout(double timeout);
		[DllImport("glfw")] public static extern void glfwPostEmptyEvent();
		[DllImport("glfw")] public static extern void glfwSetClipboardString(IntPtr win, [MarshalAs(UnmanagedType.LPUTF8Str)] string text);
		[DllImport("glfw")] public static extern IntPtr glfwGetClipboardString(IntPtr win);

		[DllImport("glfw")] public static extern IntPtr glfwSetFramebufferSizeCallback(IntPtr win, SizeCb cb);
		[DllImport("glfw")] public static extern IntPtr glfwSetWindowCloseCallback(IntPtr win, CloseCb cb);
		[DllImport("glfw")] public static extern IntPtr glfwSetWindowFocusCallback(IntPtr win, FocusCb cb);
		[DllImport("glfw")] public static extern IntPtr glfwSetCursorPosCallback(IntPtr win, CursorCb cb);
		[DllImport("glfw")] public static extern IntPtr glfwSetMouseButtonCallback(IntPtr win, ButtonCb cb);
		[DllImport("glfw")] public static extern IntPtr glfwSetScrollCallback(IntPtr win, ScrollCb cb);
		[DllImport("glfw")] public static extern IntPtr glfwSetKeyCallback(IntPtr win, KeyCb cb);
		[DllImport("glfw")] public static extern IntPtr glfwSetCharCallback(IntPtr win, CharCb cb);

		[DllImport("glfw")] public static extern void glfwAndroidViewSize(out int width, out int height);
		[DllImport("glfw")] public static extern float glfwAndroidDisplayRate();
		[DllImport("glfw")] public static extern IntPtr glfwAndroidGetNativeWindow();
		[DllImport("glfw")] public static extern void glfwAndroidSetSurfaceCallback(SurfaceCb cb);
		[DllImport("glfw")] public static extern int glfwAndroidOpenUrl(byte[] url);
		[DllImport("glfw")] public static extern int glfwAndroidOpenFolder(byte[] path);
	}

	internal sealed class AndroidGlfwPlatform : IPlatform
	{
		private static readonly string[] VulkanExtensions = { "VK_KHR_surface", "VK_KHR_android_surface" };

		private readonly int appThreadId;
		private readonly ConcurrentQueue<Action> posted = new ConcurrentQueue<Action>();
		private readonly List<IWindow> windows = new List<IWindow>();
		private readonly List<IWindowEventObserver> observers = new List<IWindowEventObserver>();
		private readonly GlfwMonitor monitor = new GlfwMonitor();
		private readonly GlfwClipboard clipboard = new GlfwClipboard();
		private readonly GlfwCursorFactory cursors = new GlfwCursorFactory();
		private readonly GlfwKeyboardLayout keyboardLayout = new GlfwKeyboardLayout();
		private readonly GlfwSystemServices systemServices = new GlfwSystemServices();
		private readonly GlfwInputInjector injector = new GlfwInputInjector();

		private readonly PlatformCapabilities capabilities = new PlatformCapabilities
		{
			SupportsClipboard = true,
			Fullscreen = FullscreenModes.Borderless,
			SupportsTextInput = true,
		};

		private GlfwWindow mainWindow;
		private volatile bool exitRequested;
		private int exitCode;
		private AppState appState = AppState.Resumed;
		private LoopMode loopMode = LoopMode.Continuous;
		private DiagnosticTopics diagnosticTopics;

		public Backend Backend => Backend.Android;
		public LoopMode LoopMode { get => loopMode; set => loopMode = value; }
		public AppState AppState => appState;
		public bool IsActive => appState == AppState.Resumed;
		public ModalLoop ModalLoop => ModalLoop.None;
		public IReadOnlyList<IWindow> Windows => windows;
		public IReadOnlyList<IMonitor> Monitors => new IMonitor[] { monitor };
		public IMonitor PrimaryMonitor => monitor;
		public PlatformCapabilities Capabilities => capabilities;
		public IClipboard Clipboard => clipboard;
		public ICursorFactory Cursors => cursors;
		public IKeyboardLayout KeyboardLayout => keyboardLayout;
		public ISystemServices System => systemServices;
		public IClipboard PrimarySelection => null;
		public IInputInjector InputInjector => injector;
		public IReadOnlyList<string> RequiredVulkanInstanceExtensions => VulkanExtensions;
		public IHeadlessControl Headless => null;
		public NativePlatformHandle NativeHandle => null;
		public DiagnosticTopics DiagnosticTopics { get => diagnosticTopics; set => diagnosticTopics = value; }
		public bool IsApplicationThread => Environment.CurrentManagedThreadId == appThreadId;

		public event Action ConnectionLost { add { } remove { } }

		private AndroidGlfwPlatform()
		{
			appThreadId = Environment.CurrentManagedThreadId;
		}

		public static int Run(IApplicationHandler app, PlatformOptions options)
		{
			if (Native.glfwInit() == 0)
			{
				throw new InvalidOperationException("glfwInit failed on Android host");
			}
			// Load our Vulkan interposer inside libglfw.so so request_render_size reaches port17_vulkan_render_size.
			Native.glfwVulkanSupported();

			var platform = new AndroidGlfwPlatform();
			platform.monitor.Refresh();

			try
			{
				app.OnStarted(platform);
				while (!platform.exitRequested)
				{
					platform.PumpEvents();
					platform.DrainPosted();
					if (platform.exitRequested)
					{
						break;
					}
					app.OnUpdate(platform);
				}
			}
			finally
			{
				try
				{
					app.OnExiting(platform);
				}
				catch (Exception e)
				{
					Console.WriteLine("[port17] windowing: OnExiting threw: " + e);
				}
				if (platform.mainWindow != null && !platform.mainWindow.IsDisposed)
				{
					platform.mainWindow.Dispose();
				}
				Native.glfwTerminate();
			}
			return platform.exitCode;
		}

		private void PumpEvents()
		{
			if (loopMode.Kind == LoopModeKind.Continuous)
			{
				Native.glfwPollEvents();
			}
			else if (loopMode.Kind == LoopModeKind.WaitForEvents)
			{
				Native.glfwWaitEventsTimeout(0.05);
			}
			else if (loopMode.Kind == LoopModeKind.WaitUntil)
			{
				double remaining = (loopMode.Deadline - Stopwatch.GetElapsedTime(0L)).TotalSeconds;
				if (remaining > 0.0005)
				{
					Native.glfwWaitEventsTimeout(Math.Min(remaining, 0.1));
				}
				else
				{
					Native.glfwPollEvents();
				}
			}
		}

		private void DrainPosted()
		{
			while (posted.TryDequeue(out Action action))
			{
				action();
			}
		}

		public void RequestExit(int code = 0)
		{
			exitCode = code;
			exitRequested = true;
			Wake();
		}

		public IWindow CreateWindow(WindowOptions options, IWindowHandler handler)
		{
			var window = new GlfwWindow(this, monitor, options, handler);
			mainWindow = window;
			windows.Add(window);
			clipboard.SetWindow(window.GlfwHandle);
			window.AnnounceInitialSurface();
			return window;
		}

		internal void RemoveWindow(GlfwWindow window)
		{
			windows.Remove(window);
			if (ReferenceEquals(mainWindow, window))
			{
				mainWindow = null;
			}
		}

		internal void SetFocused(bool focused)
		{
			appState = focused ? AppState.Resumed : AppState.Background;
		}

		public IDisposable AddEventObserver(IWindowEventObserver observer)
		{
			if (observer != null)
			{
				observers.Add(observer);
			}
			return new ObserverHandle(this, observer);
		}

		private sealed class ObserverHandle : IDisposable
		{
			private readonly AndroidGlfwPlatform platform;
			private readonly IWindowEventObserver observer;
			public ObserverHandle(AndroidGlfwPlatform p, IWindowEventObserver o) { platform = p; observer = o; }
			public void Dispose() { platform.observers.Remove(observer); }
		}

		public bool TryPost(Action action)
		{
			if (action == null || exitRequested)
			{
				return false;
			}
			posted.Enqueue(action);
			Wake();
			return true;
		}

		public void PostAndWait(Action action)
		{
			if (action == null)
			{
				return;
			}
			if (IsApplicationThread)
			{
				action();
				return;
			}
			using var done = new ManualResetEventSlim(false);
			Exception caught = null;
			posted.Enqueue(() =>
			{
				try { action(); }
				catch (Exception e) { caught = e; }
				finally { done.Set(); }
			});
			Wake();
			done.Wait();
			if (caught != null)
			{
				throw caught;
			}
		}

		public void Wake()
		{
			Native.glfwPostEmptyEvent();
		}
	}

	internal sealed class GlfwMonitor : IMonitor
	{
		private PhysicalSize size = new PhysicalSize(1920, 1080);
		private RefreshRate refreshRate = Waylith.Windowing.RefreshRate.FromHz(60);

		public string Id => "android-0";
		public string Name => "Android display";
		public string Connector => "DSI-1";
		public PhysicalSize Size => size;
		public double ScaleFactor => 1.0;
		public RefreshRate? RefreshRate => refreshRate;
		public PhysicalRect? Bounds => new PhysicalRect(new PhysicalPosition(0, 0), size);
		public PhysicalRect? WorkArea => new PhysicalRect(new PhysicalPosition(0, 0), size);
		public IReadOnlyList<VideoMode> Modes => new[] { CurrentMode };
		public VideoMode CurrentMode => new VideoMode(size, refreshRate, 1.0);
		public bool IsPrimary => true;
		public bool IsConnected => true;

		public void Refresh()
		{
			Native.glfwAndroidViewSize(out int w, out int h);
			if (w > 0 && h > 0)
			{
				size = new PhysicalSize(w, h);
			}
			float rate = Native.glfwAndroidDisplayRate();
			if (rate >= 20f && rate <= 480f)
			{
				refreshRate = Waylith.Windowing.RefreshRate.FromMillihertz((uint)Math.Round(rate * 1000.0));
			}
		}
	}

	internal sealed class GlfwWindow : IWindow, IKeyboardState
	{
		private delegate PresentScope PresentScopeMaker(ulong frameId, bool canPresent);
		private static readonly PresentScopeMaker MakePresentScope = BuildPresentScopeMaker();

		private static PresentScopeMaker BuildPresentScopeMaker()
		{
			ConstructorInfo ctor = null;
			foreach (ConstructorInfo c in typeof(PresentScope).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
			{
				ParameterInfo[] p = c.GetParameters();
				if (p.Length == 3 && p[1].ParameterType == typeof(ulong) && p[2].ParameterType == typeof(bool))
				{
					ctor = c;
					break;
				}
			}
			if (ctor == null)
			{
				throw new MissingMethodException("Waylith.Windowing.PresentScope..ctor(WindowBase, ulong, bool)");
			}
			var dm = new DynamicMethod("Port17_MakePresentScope", typeof(PresentScope), new[] { typeof(ulong), typeof(bool) }, typeof(PresentScope), true);
			ILGenerator il = dm.GetILGenerator();
			il.Emit(OpCodes.Ldnull);
			il.Emit(OpCodes.Ldarg_0);
			il.Emit(OpCodes.Ldarg_1);
			il.Emit(OpCodes.Newobj, ctor);
			il.Emit(OpCodes.Ret);
			return (PresentScopeMaker)dm.CreateDelegate(typeof(PresentScopeMaker));
		}

		private readonly AndroidGlfwPlatform platform;
		private readonly GlfwMonitor monitor;
		private readonly IWindowHandler handler;
		private readonly GlfwTextInput textInput = new GlfwTextInput();
		private readonly bool[] keysDown = new bool[512];
		private readonly object surfaceLock = new object();

		// Keep delegate references alive while native callbacks point to them.
		private readonly Native.SizeCb onFbSize;
		private readonly Native.CloseCb onClose;
		private readonly Native.FocusCb onFocus;
		private readonly Native.CursorCb onCursor;
		private readonly Native.ButtonCb onButton;
		private readonly Native.ScrollCb onScroll;
		private readonly Native.KeyCb onKey;
		private readonly Native.CharCb onChar;
		private readonly Native.SurfaceCb onSurface;

		private IntPtr glfwWin;
		private AndroidSurfaceHandle surface;
		private PhysicalSize surfaceSize;
		private LogicalSize logicalSize;
		private long frameCounter;

		private string title;
		private bool disposed;
		private bool focused = true;
		private bool visible = true;
		private double cursorX, cursorY;
		private PointerButtons pressedButtons;
		private Modifiers modifiers;
		private FullscreenRequest fullscreen;
		private WindowStates state = WindowStates.None;
		private ScalingPolicy scalingPolicy = ScalingPolicy.KeepLogicalSize;
		private PointerConstraint pointerConstraint = PointerConstraint.None;
		private bool cursorVisible = true;
		private ICursor cursor;
		private Icon icon;
		private FrameRateRange? preferredFrameRate;
		private Orientations allowedOrientations = Orientations.Landscape;

		public IntPtr GlfwHandle => glfwWin;
		public IPlatform Platform => platform;
		public WindowKind Kind => WindowKind.Toplevel;
		public IWindow Parent => null;
		public bool IsDisposed => disposed;
		public string PersistentId { get; }
		public WindowCapabilities Capabilities => WindowCapabilities.Fullscreen;
		public string Title
		{
			get => title;
			set
			{
				title = value ?? "";
				if (glfwWin != IntPtr.Zero) Native.glfwSetWindowTitle(glfwWin, title);
			}
		}
		public bool Resizable { get; set; }
		public bool Decorated { get; set; }
		public bool AlwaysOnTop { get; set; }
		public LogicalSize? MinSize { get; set; }
		public LogicalSize? MaxSize { get; set; }
		public double? AspectRatio { get; set; }
		public double Opacity { get; set; } = 1.0;
		public bool PassThroughInput { get; set; }
		public double ScaleFactor => 1.0;
		public LogicalSize Size { get { lock (surfaceLock) return logicalSize; } }
		public PhysicalSize SurfaceSize { get { lock (surfaceLock) return surfaceSize; } }
		public PhysicalPosition? OuterPosition => new PhysicalPosition(0, 0);
		public LogicalPosition? PositionInParent => null;
		public ScalingPolicy ScalingPolicy { get => scalingPolicy; set => scalingPolicy = value; }
		public bool IsFocused => focused;
		public bool IsPointerOver => true;
		public WindowStates State => state;
		public WindowStates RequestedState => state;
		public FullscreenRequest Fullscreen => fullscreen;
		public bool IsVisible => visible;
		public bool IsOccluded => !ShouldPresent;
		public bool IsInResizeSession => false;
		public Modifiers Modifiers => modifiers;
		public LogicalInsets SafeAreaInsets => default;
		public IMonitor CurrentMonitor => monitor;
		public SurfaceHandle Surface { get { lock (surfaceLock) return surface; } }
		public bool ShouldPresent { get { lock (surfaceLock) return !disposed && surface != null && !surfaceSize.IsZero; } }
		public IKeyboardState Keyboard => this;
		public PointerButtons PressedButtons => pressedButtons;
		public bool CursorVisible { get => cursorVisible; set => cursorVisible = value; }
		public PointerConstraint PointerConstraint { get => pointerConstraint; set => pointerConstraint = value; }
		public bool IsPointerConstraintActive => false;
		public ICursor Cursor { get => cursor; set => cursor = value; }
		public Icon Icon { get => icon; set => icon = value; }
		public ITextInput TextInput => textInput;
		public FrameTiming FrameTiming => default;
		public bool FrameCallbacksEnabled { get; set; }
		public TimeSpan? NextFrameDue => null;
		public FrameRateRange? PreferredFrameRate { get => preferredFrameRate; set => preferredFrameRate = value; }
		public Orientation Orientation => surfaceSize.Width >= surfaceSize.Height ? Orientation.LandscapeLeft : Orientation.Portrait;
		public Orientations AllowedOrientations { get => allowedOrientations; set => allowedOrientations = value; }
		public NativeWindowHandle NativeHandle => null;

		public GlfwWindow(AndroidGlfwPlatform platform, GlfwMonitor monitor, WindowOptions options, IWindowHandler handler)
		{
			this.platform = platform;
			this.monitor = monitor;
			this.handler = handler;
			PersistentId = options?.PersistentId ?? "main";
			title = options?.Title ?? "RimWorld";

			PhysicalSize asked = options != null ? options.Size.ToPhysical(1.0) : new PhysicalSize(1920, 1080);
			glfwWin = Native.glfwCreateWindow(asked.Width > 0 ? asked.Width : 1920, asked.Height > 0 ? asked.Height : 1080, title, IntPtr.Zero, IntPtr.Zero);
			if (glfwWin == IntPtr.Zero)
			{
				throw new InvalidOperationException("glfwCreateWindow failed (no ANativeWindow)");
			}

			monitor.Refresh();
			Native.glfwGetFramebufferSize(glfwWin, out int w, out int h);
			if (w <= 0 || h <= 0)
			{
				w = monitor.Size.Width;
				h = monitor.Size.Height;
			}
			IntPtr nativeWin = Native.glfwAndroidGetNativeWindow();
			lock (surfaceLock)
			{
				surfaceSize = new PhysicalSize(w, h);
				logicalSize = new LogicalSize(w, h);
				surface = nativeWin != IntPtr.Zero ? new AndroidSurfaceHandle(nativeWin) : null;
			}

			onFbSize = HandleFramebufferSize;
			onClose = HandleClose;
			onFocus = HandleFocus;
			onCursor = HandleCursor;
			onButton = HandleButton;
			onScroll = HandleScroll;
			onKey = HandleKey;
			onChar = HandleChar;
			onSurface = HandleSurface;

			Native.glfwSetFramebufferSizeCallback(glfwWin, onFbSize);
			Native.glfwSetWindowCloseCallback(glfwWin, onClose);
			Native.glfwSetWindowFocusCallback(glfwWin, onFocus);
			Native.glfwSetCursorPosCallback(glfwWin, onCursor);
			Native.glfwSetMouseButtonCallback(glfwWin, onButton);
			Native.glfwSetScrollCallback(glfwWin, onScroll);
			Native.glfwSetKeyCallback(glfwWin, onKey);
			Native.glfwSetCharCallback(glfwWin, onChar);
			Native.glfwAndroidSetSurfaceCallback(onSurface);
		}

		internal void AnnounceInitialSurface()
		{
			AndroidSurfaceHandle initial;
			PhysicalSize size;
			LogicalSize lsize;
			lock (surfaceLock)
			{
				initial = surface;
				size = surfaceSize;
				lsize = logicalSize;
			}
			if (initial != null)
			{
				handler.OnSurfaceCreated(this, initial);
				handler.OnResized(this, new ResizeEvent(lsize, size, 1.0, ResizeReason.Platform));
			}
		}

		private void HandleSurface(IntPtr nativeWindow, int width, int height)
		{
			if (disposed) return;
			if (nativeWindow == IntPtr.Zero)
			{
				bool had;
				lock (surfaceLock)
				{
					had = surface != null;
					surface = null;
					surfaceSize = default;
					logicalSize = default;
				}
				if (had)
				{
					handler.OnSurfaceDestroyed(this, SurfaceDestroyReason.Lost);
					handler.OnResized(this, new ResizeEvent(default, default, 1.0, ResizeReason.Platform));
				}
				return;
			}

			AndroidSurfaceHandle prev;
			lock (surfaceLock)
			{
				prev = surface;
			}
			if (prev != null && prev.NativeWindow == nativeWindow)
			{
				HandleFramebufferSize(glfwWin, width, height);
				return;
			}
			if (prev != null)
			{
				lock (surfaceLock)
				{
					surface = null;
					surfaceSize = default;
					logicalSize = default;
				}
				handler.OnSurfaceDestroyed(this, SurfaceDestroyReason.Lost);
			}

			monitor.Refresh();
			var next = new AndroidSurfaceHandle(nativeWindow);
			var ps = new PhysicalSize(width, height);
			var ls = new LogicalSize(width, height);
			lock (surfaceLock)
			{
				surface = next;
				surfaceSize = ps;
				logicalSize = ls;
			}
			handler.OnSurfaceCreated(this, next);
			handler.OnResized(this, new ResizeEvent(ls, ps, 1.0, ResizeReason.Platform));
		}

		private void HandleFramebufferSize(IntPtr win, int width, int height)
		{
			if (disposed || width <= 0 || height <= 0) return;
			bool changed;
			lock (surfaceLock)
			{
				changed = width != surfaceSize.Width || height != surfaceSize.Height;
				if (changed)
				{
					surfaceSize = new PhysicalSize(width, height);
					logicalSize = new LogicalSize(width, height);
				}
			}
			if (changed)
			{
				monitor.Refresh();
				handler.OnResized(this, new ResizeEvent(new LogicalSize(width, height), new PhysicalSize(width, height), 1.0, ResizeReason.Platform));
			}
		}

		private void HandleClose(IntPtr win)
		{
			if (disposed) return;
			if (handler.OnCloseRequested(this))
			{
				platform.RequestExit(0);
			}
		}

		private void HandleFocus(IntPtr win, int isFocused)
		{
			if (disposed) return;
			focused = isFocused != 0;
			platform.SetFocused(focused);
			handler.OnFocusChanged(this, focused);
		}

		private void HandleCursor(IntPtr win, double x, double y)
		{
			if (disposed) return;
			double dx = x - cursorX;
			double dy = y - cursorY;
			cursorX = x;
			cursorY = y;
			var ev = new PointerEvent
			{
				Id = PointerId.Mouse,
				Kind = PointerKind.Mouse,
				Position = ScaledPoint.FromPhysical(new PixelPoint(x, y), 1.0),
				Delta = ScaledPoint.FromPhysical(new PixelPoint(dx, dy), 1.0),
				Buttons = pressedButtons,
				IsPrimary = true,
				Modifiers = modifiers,
				Time = Stopwatch.GetElapsedTime(0L),
			};
			handler.OnPointerMoved(this, in ev);
		}

		private void HandleButton(IntPtr win, int button, int action, int mods)
		{
			if (disposed) return;
			PointerButton? mapped = MapButton(button, out PointerButtons bit);
			if (!mapped.HasValue) return;
			bool down = action != 0;
			if (down) pressedButtons |= bit;
			else pressedButtons &= ~bit;
			UpdateModifiersFromGlfw(mods);

			var ev = new PointerEvent
			{
				Id = PointerId.Mouse,
				Kind = PointerKind.Mouse,
				Position = ScaledPoint.FromPhysical(new PixelPoint(cursorX, cursorY), 1.0),
				Buttons = pressedButtons,
				Button = mapped.Value,
				ClickCount = down ? 1 : 0,
				IsPrimary = true,
				Modifiers = modifiers,
				Time = Stopwatch.GetElapsedTime(0L),
			};
			if (down) handler.OnPointerPressed(this, in ev);
			else handler.OnPointerReleased(this, in ev);
		}

		private void HandleScroll(IntPtr win, double dx, double dy)
		{
			if (disposed) return;
			var ev = new ScrollEvent
			{
				Id = PointerId.Mouse,
				Position = ScaledPoint.FromPhysical(new PixelPoint(cursorX, cursorY), 1.0),
				Delta = ScrollDelta.Lines(dx, dy),
				TicksX = (int)Math.Round(dx),
				TicksY = (int)Math.Round(dy),
				Source = ScrollSource.Wheel,
				Phase = ScrollPhase.None,
				Modifiers = modifiers,
				Time = Stopwatch.GetElapsedTime(0L),
			};
			handler.OnScrolled(this, in ev);
		}

		private void HandleKey(IntPtr win, int key, int scancode, int action, int mods)
		{
			if (disposed) return;
			PhysicalKey pk = MapKey(key);
			bool down = action != 0;
			bool repeat = action == 2;
			if ((int)pk >= 0 && (int)pk < keysDown.Length)
			{
				keysDown[(int)pk] = down;
			}
			UpdateModifiersFromGlfw(mods);
			UpdateModifierFromKey(pk, down);

			LogicalKey lk = GlfwKeyboardLayout.ToLogical(pk, modifiers);
			var ev = new KeyEvent
			{
				Physical = pk,
				NativeCode = (uint)scancode,
				Logical = lk,
				ShortcutKey = lk,
				Modifiers = modifiers,
				IsRepeat = repeat,
				Time = Stopwatch.GetElapsedTime(0L),
			};
			if (down) handler.OnKeyDown(this, in ev);
			else handler.OnKeyUp(this, in ev);
		}

		private void HandleChar(IntPtr win, uint codepoint)
		{
			if (disposed || codepoint == 0) return;
			string text;
			try { text = char.ConvertFromUtf32((int)codepoint); }
			catch { return; }
			var ev = new TextInputEvent(text.AsSpan());
			handler.OnTextInput(this, in ev);
		}

		private void UpdateModifiersFromGlfw(int mods)
		{
			// Preserve key-tracked modifiers (e.g. ShiftKey/KeyWheel inject modifier keys with mods == 0),
			// while also honoring modifier bits sent by physical keyboards.
			Modifiers m = Modifiers.None;
			if ((mods & 1) != 0 || IsDown(PhysicalKey.ShiftLeft) || IsDown(PhysicalKey.ShiftRight)) m |= Modifiers.Shift;
			if ((mods & 2) != 0 || IsDown(PhysicalKey.ControlLeft) || IsDown(PhysicalKey.ControlRight)) m |= Modifiers.Control;
			if ((mods & 4) != 0 || IsDown(PhysicalKey.AltLeft) || IsDown(PhysicalKey.AltRight)) m |= Modifiers.Alt;
			if ((mods & 8) != 0 || IsDown(PhysicalKey.MetaLeft) || IsDown(PhysicalKey.MetaRight)) m |= Modifiers.Super;
			if ((mods & 16) != 0) m |= Modifiers.CapsLock;
			if ((mods & 32) != 0) m |= Modifiers.NumLock;
			modifiers = m;
		}

		private void UpdateModifierFromKey(PhysicalKey pk, bool down)
		{
			switch (pk)
			{
				case PhysicalKey.ShiftLeft:
				case PhysicalKey.ShiftRight:
					if (down || IsDown(PhysicalKey.ShiftLeft) || IsDown(PhysicalKey.ShiftRight)) modifiers |= Modifiers.Shift;
					else modifiers &= ~Modifiers.Shift;
					break;
				case PhysicalKey.ControlLeft:
				case PhysicalKey.ControlRight:
					if (down || IsDown(PhysicalKey.ControlLeft) || IsDown(PhysicalKey.ControlRight)) modifiers |= Modifiers.Control;
					else modifiers &= ~Modifiers.Control;
					break;
				case PhysicalKey.AltLeft:
				case PhysicalKey.AltRight:
					if (down || IsDown(PhysicalKey.AltLeft) || IsDown(PhysicalKey.AltRight)) modifiers |= Modifiers.Alt;
					else modifiers &= ~Modifiers.Alt;
					break;
				case PhysicalKey.MetaLeft:
				case PhysicalKey.MetaRight:
					if (down || IsDown(PhysicalKey.MetaLeft) || IsDown(PhysicalKey.MetaRight)) modifiers |= Modifiers.Super;
					else modifiers &= ~Modifiers.Super;
					break;
			}
		}

		public bool IsDown(PhysicalKey key)
		{
			int i = (int)key;
			return i >= 0 && i < keysDown.Length && keysDown[i];
		}

		public void Show() { visible = true; }
		public void Hide() { visible = false; }
		public void Minimize() { }
		public void Maximize() { }
		public void Restore() { }
		public void RequestFocus() { }
		public void RequestAttention() { }

		public void RequestSize(WindowSize size)
		{
			if (glfwWin == IntPtr.Zero) return;
			PhysicalSize ps = size.ToPhysical(1.0);
			if (ps.Width > 0 && ps.Height > 0)
			{
				Native.glfwSetWindowSize(glfwWin, ps.Width, ps.Height);
			}
		}

		public void RequestOuterPosition(PhysicalPosition position) { }
		public void RequestGeometry(PhysicalPosition outerPosition, WindowSize size) { RequestSize(size); }

		public void SetFullscreen(FullscreenRequest request)
		{
			fullscreen = request;
			state = request != null ? WindowStates.Fullscreen : WindowStates.None;
			if (request is FullscreenRequest.Exclusive ex && ex.Resolution.HasValue && glfwWin != IntPtr.Zero)
			{
				PhysicalSize ps = ex.Resolution.Value;
				if (ps.Width > 0 && ps.Height > 0)
				{
					Native.glfwSetWindowSize(glfwWin, ps.Width, ps.Height);
				}
			}
			handler.OnStateChanged(this, state);
		}

		public void Reposition(PopupPositioner positioner) { }
		public void SetHitTestRegions(ReadOnlySpan<HitTestRegion> regions) { }

		public void WarpPointer(LogicalPosition position)
		{
			cursorX = position.X;
			cursorY = position.Y;
			if (glfwWin != IntPtr.Zero) Native.glfwSetCursorPos(glfwWin, cursorX, cursorY);
		}

		public WindowPlacement GetPlacement()
		{
			return new WindowPlacement(monitor.Id, new LogicalPosition(0, 0), Size, state, fullscreen != null ? monitor.Id : null, null);
		}

		public void BeginMove() { }
		public void BeginResize(ResizeEdge edge) { }
		public void ShowWindowMenu(LogicalPosition position) { }
		public string ExportHandle() => null;
		public Task<DropEffect> StartDragAsync(DataTransfer data, DragImage image, DropEffects allowed) => Task.FromResult(DropEffect.None);

		public PresentScope BeginPresent(PhysicalSize extent)
		{
			bool can;
			lock (surfaceLock)
			{
				can = !disposed && surface != null && !surfaceSize.IsZero;
			}
			ulong id = (ulong)Interlocked.Increment(ref frameCounter);
			return MakePresentScope(id, can);
		}

		public void RequestRedraw()
		{
			handler.OnRedrawRequested(this);
		}

		public void RequestClose()
		{
			if (glfwWin != IntPtr.Zero) Native.glfwSetWindowShouldClose(glfwWin, 1);
			if (handler.OnCloseRequested(this))
			{
				platform.RequestExit(0);
			}
		}

		public void Dispose()
		{
			if (disposed) return;
			disposed = true;
			Native.glfwAndroidSetSurfaceCallback(null);
			if (glfwWin != IntPtr.Zero)
			{
				Native.glfwSetFramebufferSizeCallback(glfwWin, null);
				Native.glfwSetWindowCloseCallback(glfwWin, null);
				Native.glfwSetWindowFocusCallback(glfwWin, null);
				Native.glfwSetCursorPosCallback(glfwWin, null);
				Native.glfwSetMouseButtonCallback(glfwWin, null);
				Native.glfwSetScrollCallback(glfwWin, null);
				Native.glfwSetKeyCallback(glfwWin, null);
				Native.glfwSetCharCallback(glfwWin, null);
			}
			bool hadSurface;
			lock (surfaceLock)
			{
				hadSurface = surface != null;
				surface = null;
				surfaceSize = default;
				logicalSize = default;
			}
			if (hadSurface)
			{
				try { handler.OnSurfaceDestroyed(this, SurfaceDestroyReason.WindowClosing); }
				catch { }
			}
			if (glfwWin != IntPtr.Zero)
			{
				Native.glfwDestroyWindow(glfwWin);
				glfwWin = IntPtr.Zero;
			}
			platform.RemoveWindow(this);
		}

		private static PointerButton? MapButton(int glfwButton, out PointerButtons bit)
		{
			switch (glfwButton)
			{
				case 0: bit = PointerButtons.Left; return PointerButton.Left;
				case 1: bit = PointerButtons.Right; return PointerButton.Right;
				case 2: bit = PointerButtons.Middle; return PointerButton.Middle;
				case 3: bit = PointerButtons.Back; return PointerButton.Back;
				case 4: bit = PointerButtons.Forward; return PointerButton.Forward;
				default: bit = PointerButtons.None; return null;
			}
		}

		internal static PhysicalKey MapKey(int k)
		{
			if (k >= 'A' && k <= 'Z') return (PhysicalKey)((int)PhysicalKey.KeyA + (k - 'A'));
			if (k >= '0' && k <= '9') return (PhysicalKey)((int)PhysicalKey.Digit0 + (k - '0'));
			if (k >= 290 && k <= 313) return (PhysicalKey)((int)PhysicalKey.F1 + (k - 290));
			if (k >= 320 && k <= 329) return (PhysicalKey)((int)PhysicalKey.Numpad0 + (k - 320));
			switch (k)
			{
				case 32: return PhysicalKey.Space;
				case 39: return PhysicalKey.Quote;
				case 44: return PhysicalKey.Comma;
				case 45: return PhysicalKey.Minus;
				case 46: return PhysicalKey.Period;
				case 47: return PhysicalKey.Slash;
				case 59: return PhysicalKey.Semicolon;
				case 61: return PhysicalKey.Equal;
				case 91: return PhysicalKey.BracketLeft;
				case 92: return PhysicalKey.Backslash;
				case 93: return PhysicalKey.BracketRight;
				case 96: return PhysicalKey.Backquote;
				case 161: return PhysicalKey.IntlBackslash;
				case 256: return PhysicalKey.Escape;
				case 257: return PhysicalKey.Enter;
				case 258: return PhysicalKey.Tab;
				case 259: return PhysicalKey.Backspace;
				case 260: return PhysicalKey.Insert;
				case 261: return PhysicalKey.Delete;
				case 262: return PhysicalKey.ArrowRight;
				case 263: return PhysicalKey.ArrowLeft;
				case 264: return PhysicalKey.ArrowDown;
				case 265: return PhysicalKey.ArrowUp;
				case 266: return PhysicalKey.PageUp;
				case 267: return PhysicalKey.PageDown;
				case 268: return PhysicalKey.Home;
				case 269: return PhysicalKey.End;
				case 280: return PhysicalKey.CapsLock;
				case 281: return PhysicalKey.ScrollLock;
				case 282: return PhysicalKey.NumLock;
				case 283: return PhysicalKey.PrintScreen;
				case 284: return PhysicalKey.Pause;
				case 330: return PhysicalKey.NumpadDecimal;
				case 331: return PhysicalKey.NumpadDivide;
				case 332: return PhysicalKey.NumpadMultiply;
				case 333: return PhysicalKey.NumpadSubtract;
				case 334: return PhysicalKey.NumpadAdd;
				case 335: return PhysicalKey.NumpadEnter;
				case 336: return PhysicalKey.NumpadEqual;
				case 340: return PhysicalKey.ShiftLeft;
				case 341: return PhysicalKey.ControlLeft;
				case 342: return PhysicalKey.AltLeft;
				case 343: return PhysicalKey.MetaLeft;
				case 344: return PhysicalKey.ShiftRight;
				case 345: return PhysicalKey.ControlRight;
				case 346: return PhysicalKey.AltRight;
				case 347: return PhysicalKey.MetaRight;
				case 348: return PhysicalKey.ContextMenu;
				default: return PhysicalKey.Unidentified;
			}
		}
	}

	internal sealed class GlfwTextInput : ITextInput
	{
		// Soft keyboard visibility is owned by PortMobile.Interface (with search-box focus guards and hardware keyboard
		// detection); here we only track the engine's TextInputBridge state so it does not fight the mobile layer.
		public bool IsActive { get; private set; }
		public TextInputOptions Options { get; private set; }
		public bool IsComposing => false;
		public bool SystemDrawsComposition => true;
		public LogicalRect InputPaneArea => default;

		public void Start(TextInputOptions options) { Options = options; IsActive = true; }
		public void Update(in TextInputState state) { }
		public void Stop() { IsActive = false; }
		public void CommitComposition() { }
		public void CancelComposition() { }
		public void ShowSoftKeyboard() { }
	}

	internal sealed class GlfwClipboard : IClipboard
	{
		private static readonly IReadOnlyList<DataFormat> TextFormats = new DataFormat[] { DataFormat.Text };
		private IntPtr win;

		public void SetWindow(IntPtr handle) => win = handle;
		public IReadOnlyList<DataFormat> Formats => TextFormats;
		public bool Contains(DataFormat format) => format == DataFormat.Text;

		public ValueTask<string> ReadTextAsync()
		{
			IntPtr ptr = Native.glfwGetClipboardString(win);
			string text = ptr != IntPtr.Zero ? Marshal.PtrToStringUTF8(ptr) ?? "" : "";
			return new ValueTask<string>(text);
		}

		public ValueTask<IReadOnlyList<string>> ReadFilesAsync() => new ValueTask<IReadOnlyList<string>>((IReadOnlyList<string>)null);

		public ValueTask<T> ReadAsync<T>(DataFormat<T> format) where T : class
		{
			if (format == DataFormat.Text)
			{
				return new ValueTask<T>(ReadTextAsync().Result as T);
			}
			return new ValueTask<T>((T)null);
		}

		public void SetText(string text)
		{
			Native.glfwSetClipboardString(win, text ?? "");
		}

		public void Set(DataTransfer data)
		{
			if (data == null)
			{
				Clear();
				return;
			}
			foreach (DataTransferItem item in data.Items)
			{
				string text = item.TryGetValue(DataFormat.Text);
				if (text != null)
				{
					SetText(text);
					return;
				}
			}
		}

		public void Clear()
		{
			Native.glfwSetClipboardString(win, "");
		}
	}

	internal sealed class GlfwKeyboardLayout : IKeyboardLayout
	{
		public string Name => "US";

		public string GetDisplayName(PhysicalKey key)
		{
			LogicalKey lk = ToLogical(key, Modifiers.None);
			return lk.IsCharacter ? lk.Character.ToString().ToUpperInvariant() : null;
		}

		public LogicalKey GetLogicalKey(PhysicalKey key, Modifiers modifiers = Modifiers.None) => ToLogical(key, modifiers);

		public static LogicalKey ToLogical(PhysicalKey key, Modifiers mods)
		{
			bool shift = (mods & Modifiers.Shift) != 0;
			bool caps = (mods & Modifiers.CapsLock) != 0;
			if (key >= PhysicalKey.KeyA && key <= PhysicalKey.KeyZ)
			{
				char c = (char)(((shift ^ caps) ? 'A' : 'a') + (key - PhysicalKey.KeyA));
				return LogicalKey.FromCharacter(c);
			}
			if (key >= PhysicalKey.Digit0 && key <= PhysicalKey.Digit9)
			{
				const string shifted = ")!@#$%^&*(";
				int d = key - PhysicalKey.Digit0;
				return LogicalKey.FromCharacter(shift ? shifted[d] : (char)('0' + d));
			}
			if (key >= PhysicalKey.Numpad0 && key <= PhysicalKey.Numpad9)
			{
				return LogicalKey.FromCharacter((char)('0' + (key - PhysicalKey.Numpad0)));
			}
			switch (key)
			{
				case PhysicalKey.Space: return LogicalKey.FromCharacter(' ');
				case PhysicalKey.Minus: return LogicalKey.FromCharacter(shift ? '_' : '-');
				case PhysicalKey.Equal: return LogicalKey.FromCharacter(shift ? '+' : '=');
				case PhysicalKey.BracketLeft: return LogicalKey.FromCharacter(shift ? '{' : '[');
				case PhysicalKey.BracketRight: return LogicalKey.FromCharacter(shift ? '}' : ']');
				case PhysicalKey.Backslash: return LogicalKey.FromCharacter(shift ? '|' : '\\');
				case PhysicalKey.Semicolon: return LogicalKey.FromCharacter(shift ? ':' : ';');
				case PhysicalKey.Quote: return LogicalKey.FromCharacter(shift ? '"' : '\'');
				case PhysicalKey.Backquote: return LogicalKey.FromCharacter(shift ? '~' : '`');
				case PhysicalKey.Comma: return LogicalKey.FromCharacter(shift ? '<' : ',');
				case PhysicalKey.Period: return LogicalKey.FromCharacter(shift ? '>' : '.');
				case PhysicalKey.Slash: return LogicalKey.FromCharacter(shift ? '?' : '/');
				case PhysicalKey.NumpadDecimal: return LogicalKey.FromCharacter('.');
				case PhysicalKey.NumpadDivide: return LogicalKey.FromCharacter('/');
				case PhysicalKey.NumpadMultiply: return LogicalKey.FromCharacter('*');
				case PhysicalKey.NumpadSubtract: return LogicalKey.FromCharacter('-');
				case PhysicalKey.NumpadAdd: return LogicalKey.FromCharacter('+');
				case PhysicalKey.NumpadEqual: return LogicalKey.FromCharacter('=');
				case PhysicalKey.Enter:
				case PhysicalKey.NumpadEnter: return LogicalKey.FromNamed(NamedKey.Enter);
				case PhysicalKey.Escape: return LogicalKey.FromNamed(NamedKey.Escape);
				case PhysicalKey.Tab: return LogicalKey.FromNamed(NamedKey.Tab);
				case PhysicalKey.Backspace: return LogicalKey.FromNamed(NamedKey.Backspace);
				case PhysicalKey.Delete: return LogicalKey.FromNamed(NamedKey.Delete);
				case PhysicalKey.Insert: return LogicalKey.FromNamed(NamedKey.Insert);
				case PhysicalKey.Home: return LogicalKey.FromNamed(NamedKey.Home);
				case PhysicalKey.End: return LogicalKey.FromNamed(NamedKey.End);
				case PhysicalKey.PageUp: return LogicalKey.FromNamed(NamedKey.PageUp);
				case PhysicalKey.PageDown: return LogicalKey.FromNamed(NamedKey.PageDown);
				case PhysicalKey.ArrowLeft: return LogicalKey.FromNamed(NamedKey.ArrowLeft);
				case PhysicalKey.ArrowRight: return LogicalKey.FromNamed(NamedKey.ArrowRight);
				case PhysicalKey.ArrowUp: return LogicalKey.FromNamed(NamedKey.ArrowUp);
				case PhysicalKey.ArrowDown: return LogicalKey.FromNamed(NamedKey.ArrowDown);
				case PhysicalKey.ShiftLeft:
				case PhysicalKey.ShiftRight: return LogicalKey.FromNamed(NamedKey.Shift);
				case PhysicalKey.ControlLeft:
				case PhysicalKey.ControlRight: return LogicalKey.FromNamed(NamedKey.Control);
				case PhysicalKey.AltLeft: return LogicalKey.FromNamed(NamedKey.Alt);
				case PhysicalKey.AltRight: return LogicalKey.FromNamed(NamedKey.AltGraph);
				case PhysicalKey.MetaLeft:
				case PhysicalKey.MetaRight: return LogicalKey.FromNamed(NamedKey.Meta);
				case PhysicalKey.CapsLock: return LogicalKey.FromNamed(NamedKey.CapsLock);
				case PhysicalKey.NumLock: return LogicalKey.FromNamed(NamedKey.NumLock);
				case PhysicalKey.ScrollLock: return LogicalKey.FromNamed(NamedKey.ScrollLock);
				case PhysicalKey.Pause: return LogicalKey.FromNamed(NamedKey.Pause);
				case PhysicalKey.ContextMenu: return LogicalKey.FromNamed(NamedKey.ContextMenu);
				default: return LogicalKey.FromNamed(NamedKey.Unidentified);
			}
		}
	}

	internal sealed class GlfwCursor : ICursor
	{
		public SystemCursor? Shape { get; }
		public bool IsFallback => true;
		public GlfwCursor(SystemCursor? shape) { Shape = shape; }
		public void Dispose() { }
	}

	internal sealed class GlfwCursorFactory : ICursorFactory
	{
		public ICursor System(SystemCursor shape) => new GlfwCursor(shape);
		public ICursor FromImage(IReadOnlyList<CursorImage> images, LogicalPosition hotspot) => new GlfwCursor(null);
		public ICursor FromCallback(Func<CursorRenderRequest, CursorImage> render, LogicalPosition hotspot) => new GlfwCursor(null);
	}

	internal sealed class GlfwSystemSettings : ISystemSettings
	{
		public ColorScheme ColorScheme => ColorScheme.Dark;
		public bool? HighContrast => null;
		public Color? AccentColor => null;
		public Color? WindowBackground => null;
		public bool? ReducedMotion => null;
		public bool? ReducedTransparency => null;
		public bool? ScreenReaderActive => null;
		public double TextScale => 1.0;
		public TimeSpan DoubleClickTime => TimeSpan.FromMilliseconds(500);
		public double DoubleClickDistance => 8.0;
		public double DragThreshold => 8.0;
		public TimeSpan? CaretBlinkInterval => null;
		public int? WheelScrollLines => 3;
		public bool? MiddleClickPaste => false;
		public string UiFontFamily => null;
		public double UiFontSize => 14.0;
		public string CursorTheme => null;
		public int CursorSize => 24;
		public TitlebarLayout TitlebarLayout => TitlebarLayout.Default;
	}

	internal sealed class GlfwDialogs : IDialogs
	{
		public Task<FileDialogResult> OpenFileAsync(FileDialogOptions options) => Task.FromResult(FileDialogResult.Canceled);
		public Task<FileDialogResult> SaveFileAsync(FileDialogOptions options) => Task.FromResult(FileDialogResult.Canceled);
		public Task<FileDialogResult> PickFolderAsync(FileDialogOptions options) => Task.FromResult(FileDialogResult.Canceled);
		public Task<MessageBoxButton> MessageBoxAsync(MessageBoxOptions options) => Task.FromResult<MessageBoxButton>(null);
	}

	internal sealed class NoopDisposable : IDisposable
	{
		public static readonly NoopDisposable Instance = new NoopDisposable();
		public void Dispose() { }
	}

	internal sealed class GlfwInhibitor : IIdleInhibitor, ISessionEndInhibitor
	{
		public bool IsInhibited => false;
		public IDisposable Inhibit(string reason, IdleInhibit kind = IdleInhibit.Display) => NoopDisposable.Instance;
		public IDisposable Inhibit(string reason) => NoopDisposable.Instance;
	}

	internal sealed class GlfwSystemServices : ISystemServices
	{
		private readonly GlfwSystemSettings settings = new GlfwSystemSettings();
		private readonly GlfwDialogs dialogs = new GlfwDialogs();
		private readonly GlfwInhibitor inhibitor = new GlfwInhibitor();

		public ISystemSettings Settings => settings;
		public ColorScheme DecorationColorScheme { get; set; } = ColorScheme.Dark;
		public IDialogs Dialogs => dialogs;
		public IIdleInhibitor IdleInhibitor => inhibitor;
		public ISessionEndInhibitor SessionEndInhibitor => inhibitor;
		public IMenubar Menubar => null;
		public Icon ApplicationIcon { get; set; }
		public IReadOnlyList<string> PreferredLanguages => Array.Empty<string>();
		public INotifications Notifications => null;
		public ISystemFonts Fonts => null;

		public bool OpenUrl(Uri uri, UrlSchemes allowed = UrlSchemes.Web)
		{
			if (uri == null) return false;
			return Native.glfwAndroidOpenUrl(Encoding.UTF8.GetBytes(uri.AbsoluteUri + "\0")) != 0;
		}

		public void OpenFile(string path)
		{
			if (!string.IsNullOrEmpty(path)) Native.glfwAndroidOpenFolder(Encoding.UTF8.GetBytes(path + "\0"));
		}

		public void RevealInFileManager(string path)
		{
			if (!string.IsNullOrEmpty(path)) Native.glfwAndroidOpenFolder(Encoding.UTF8.GetBytes(path + "\0"));
		}
	}

	internal sealed class GlfwInputInjector : IInputInjector
	{
		public bool Exclusive { get; set; }
		public void MovePointer(IWindow window, LogicalPosition position, PointerKind kind = PointerKind.Mouse, PointerId? id = null, float? pressure = null, TimeSpan? time = null) { }
		public void PressButton(IWindow window, PointerButton button, PointerKind kind = PointerKind.Mouse, PointerId? id = null, float? pressure = null, TimeSpan? time = null) { }
		public void ReleaseButton(IWindow window, PointerButton button, PointerKind kind = PointerKind.Mouse, PointerId? id = null, TimeSpan? time = null) { }
		public void ExitPointer(IWindow window, PointerKind kind = PointerKind.Mouse, PointerId? id = null, TimeSpan? time = null) { }
		public void CancelPointer(IWindow window, PointerKind kind, PointerId id, TimeSpan? time = null) { }
		public void Scroll(IWindow window, ScrollDelta delta, TimeSpan? time = null) { }
		public void Gesture(IWindow window, GestureKind kind, GesturePhase phase, double delta = 0.0, LogicalPosition translation = default, int fingers = 2, TimeSpan? time = null) { }
		public void KeyDown(PhysicalKey key, LogicalKey logical, string text, TimeSpan? time = null) { }
		public void KeyDown(PhysicalKey key, TimeSpan? time = null) { }
		public void KeyDownThroughKeymap(PhysicalKey key, TimeSpan? time = null) { }
		public void KeyUp(PhysicalKey key, TimeSpan? time = null) { }
		public void TypeText(string text) { }
		public void SetFocused(IWindow window, bool focused) { }
	}
}
