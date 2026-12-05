# Changelog

[中文](CHANGELOG.md) · **English**

This file lists what changed in Port17 each day, newest first. It is a shorter English version of the [Chinese changelog](CHANGELOG.md), which was put together from the development log and the notes sent to testers at the time. Testers' personal details are left out, and so are answers meant for a single tester (such as "this error comes from the mod itself").

- Each day has its own section. "Commits" links to all of that day's commits on GitHub. The code as it stood at the end of each day is tagged `vYYYY.MM.DD`, and each day has an entry on the [Releases](https://github.com/samilry/rimworld-android-port/releases) page.
- The **tester APK** has no game files in it; players import their own copy of the game. This repository does not ship APKs: build one yourself with [BUILDING.md](BUILDING.md).
- **Game versions** are build numbers of RimWorld 1.7 (synced to the 1.7 official release 1.7.5028 rev893 on 2026-12-05; earlier entries track Steam's unstable branch).
- There were no commits on 10-17, 10-18, 10-31, 11-01 and 11-05; after 11-06, commits were made on 11-09, 12-03 and 12-05.

## 2026-12-05: RimWorld 1.7 official release (1.7.5028 rev893), launcher shortcuts and fallback tools for HyperOS 4 and HarmonyOS

Game 1.7.5028 rev893 official release (older builds from 1.7.4982 on also work) · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.12.03...v2026.12.05) · [Code at the end of the day](https://github.com/samilry/rimworld-android-port/tree/v2026.12.05)

**RimWorld 1.7 official release (1.7.5028 rev893)**
- Compared with 1.7.5028 rev48, the official release updates the core assemblies, `Assets.zip`, `RimWorld.deps.json`, and 127 official language packs across all six content packs (Core, Royalty, Ideology, Biotech, Anomaly and Odyssey, including official 1.7 Simplified Chinese).
- Compatibility check: all 3,324 native P/Invokes, `WaylithClr` members, `Waylith.Windowing` interfaces and game assembly signatures had no breaking changes, so no port code changes were needed; `PortHooks.dll` and `PortMobile.dll` pass `RefCheck` / `NameCheck` with 0 missing across all 10 kept builds from 1.7.4982 to 1.7.5028.
- Checked on the side-by-side test package (142 mods, including updated VEF and Harmony 3.0.4): steady 61 FPS / 59–60 TPS on a 250×250 map, official 1.7 Chinese and touch UI working, 0 port errors; main install 61.3 s to the main menu, 0 ERROR / 0 CRIT.

**Fixed and added (HyperOS 4 / HarmonyOS shortcuts and fallback tools)**
- Some HyperOS 4 and HarmonyOS phones could not use "Export logs", "Re-import game" or "Saves & Mods" by long-pressing the launcher icon: previously the app registered only dynamic `ShortcutInfo` entries without icons or static `res/xml/shortcuts.xml` declarations, which some launchers ignore, while HarmonyOS NEXT (DroidTong) and some desktop modes block app-icon shortcut menus altogether.
- **Native shortcuts fixed**: added static `host/res/xml/shortcuts.xml` (`host/res-tester/xml/shortcuts.xml` for the tester APK) and three bundled vector drawables (`ic_shortcut_export`, `ic_shortcut_reimport`, `ic_shortcut_files`), compiled with `aapt2 compile` in `host/build.sh`. Static entries use `static-export-logs` / `static-reimport-game` IDs so upgrading over an older APK never collides with legacy dynamic IDs; remaining dynamic entries are deduplicated at launch, carry vector icons, and refresh right after first import.
- **In-game entry points**: added a compact "Port tools" row at the bottom of Options → Interface ("Export logs", "Reimport game" on tester builds, "Saves & Mods", and "Shortcuts…" to pin standalone desktop icons via `ShortcutManager.requestPinShortcut`), plus a direct "Reimport game" button on the main-menu version notice dialog. The five new native exports catch `EntryPointNotFoundException` on older APKs without crashing.
- **Boot-time, crash-time and system-settings fallbacks**: during loading, a non-focusable `PopupWindow` (avoiding `NativeActivity`'s `takeSurface`/`takeInputQueue` hiding `addContentView`) shows a subtle bottom-left "Tools" pill clear of the camera cutout, which hides automatically once the main menu opens; crash and newer-game dialogs now include a "Reimport game" button; `PortToolsActivity` registers `APPLICATION_PREFERENCES` so Android System Settings → App Info → Additional settings opens the tools dialog without launching the game.
- **Notification actions**: the ongoing `GameService` notification adds "Export logs" and (on tester builds) "Reimport game" action buttons, and `ImportService` adds "Export logs".
- Checked on real hardware: after upgrading over an older install, `ShortcutService` publishes the static vector-icon shortcut with 0 conflicts; all fallback entry points (System Settings dialog, boot-time corner pill tap and auto-hide at main menu, notification actions, in-game Options → Interface exporting a log zip to `Download/Port17`) were verified; main install boots in 46 s with 0 ERROR / 0 CRIT.

## 2026-12-03: RimWorld 1.7.5028 (Waylith.Windowing) and Harmony 3.0.4, field injection emulation on stock CoreCLR

Game 1.7.5028 rev48 (older builds from 1.7.4982 on also work) · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.11.09...v2026.12.03) · [Code at the end of the day](https://github.com/samilry/rimworld-android-port/tree/v2026.12.03)

**RimWorld 1.7.5028 and Harmony 3.0.4**
- Build 1.7.5028 removed `Brutal.Glfw.dll` in favour of a 2.78 MB managed `Waylith.Windowing.dll` handling windows, input and surface recreation; `Rendering/` and `ResolutionUtility.ResolveUIScale` were removed, and `EngineApplication.OnResolutionChanged` ignores resolution changes in borderless mode.
- Added a separate host adapter `windowing/PortWindowing.cs` (`PortWindowing.dll`, ~40 KB), loaded on demand by `PortHooks` only when `Waylith.Windowing.dll` is present (keeping zero new dependencies on 1.7.4982–1.7.5005). A prefix on `WindowingPlatform.Run` (letting `Headless`/`Offscreen` pass) bridges `IPlatform`, `IWindow`, `IMonitor`, clipboard, keyboard/text input and cursors to the existing `libglfw.so` touch layer, with `ANativeWindow*` and surface callbacks in `host/glfw/glfw_android.c` driving 5028's native `DetachSurface`/`AttachSurface` resume path.
- `mobile/ResolutionChoice.cs` calls `glfwSetWindowSize` after `ResolutionUtility.SetResolutionRaw` so 1080p/720p render-resolution choices keep working in borderless mode.
- Harmony 3.0.4 compatibility: its new `HarmonyMod.RuntimeIL.dll` references `WaylithClr.*` types and `MethodBodyUpdater.PrepareMethodBody` in `System.Private.CoreLib`. Added the stand-in in `hooks/WaylithClr.cs` and `RedirectWaylithClr` in `patch/ModPrep.cs` (rules v15).
- Checked on the side-by-side test package (131 mods): 74.8 s to the main menu, 147 ms swapchain rebuild after returning from background, 59.9 FPS / 59–60 TPS on a 250×250 `-quicktest` map, 0 ERROR / 0 CRIT.

**Added: field injection emulation on stock CoreCLR (fixes map load failures with updated VEF)**
- Updated Vanilla Expanded Framework (VEF) dropped the old `0PrepatcherAPI.dll` and declared 5 injected fields using RimWorld 1.7's `Waylith.Injection` / `PrepatcherCompat`. With `WaylithClr.FieldInjection` disabled on stock CoreCLR, bodyless `static extern ref` accessors threw `BadImageFormatException` during map loading and every `OnGUI` frame, aborting `Map.FinalizeLoading()`.
- Implemented general emulation without modifying `libcoreclr.so`:
  - `patch/ModPrep.cs` (rules v16, `EmulateInjectedFields`): scans `[Waylith.Injection.InjectedField]` / `[Prepatcher.PrepatcherField]` static methods (including bodyless `static extern`, `[DefaultValue]`, `[ValueInitializer]`, `[InjectComponent]`, base-parameter/derived-return initializer thunks, generic target types) and C# 14 extension properties, initializes per-field slots in `.cctor` and rewrites accessor IL idempotently.
  - `hooks/FieldInjection.cs`: provides `InjectedFieldSlot<TTarget, TField>` backed by `ConditionalWeakTable<object, InjectedFieldBox<TField>>` (GC-safe per-instance boxes returning real `ref TField`, throwing `NullReferenceException` on null targets to match `ldfld`), intercepts `Waylith.Injection.InjectionProcessor.Process` via pure reflection to validate emulated fields, hooks `[InjectComponent]` lifecycle methods and suppresses the disabled-injection error.
- Checked with PC unit tests covering all 7 patterns, `RefCheck`/`NameCheck` 0 missing across all 13 builds (1.7.4976–1.7.5028), and the side-by-side test package (142 mods with updated VEF and Harmony 3.0.4): all 5 VEF fields emulated, 60 FPS / 60 TPS on a 250×250 map, 0 ERROR / 0 CRIT.

## 2026-11-09: RimWorld 1.7.5000, mark textures in kept descriptor sets as used

Game 1.7.5000 (older builds from 1.7.4982 on also work) · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.11.06...v2026.11.09) · [Code at the end of the day](https://github.com/samilry/rimworld-android-port/tree/v2026.11.09)

**RimWorld 1.7.5000**
- The Prepatcher compatibility layer added a call to `WaylithClr.GetDefinitionHandle(MethodBase)` (resolving a method definition handle by metadata token); added the stand-in via `ResolveMethodDef` in `hooks/WaylithClr.cs`. The rest of 5000 (ImGui group hit clipping, scroll pass without pre-layout, HZB cull and internal method-body transformer changes) needed no port changes.
- Checked on the side-by-side test package (131 mods): 84 s to the main menu, list swiping, map pawn selection and inspector sub-tabs, and profiler toggle at 3× speed (360 TPS), all with 0 errors.

**Fixed**
- On long sessions or under memory pressure, textures still drawn on screen were repeatedly evicted and read back: an 8.6-hour Dimensity 820 log showed 20,409 cold evictions and 19,554 readbacks (130 s on the main thread), with 1–13 textures reloaded every 10 s even with the camera still.
  - Cause: `MeshBatchRenderer` reuses persistent material descriptor sets (`materialSetCache`) and instanced draw sets (`cachedInstancedMaterialSet`) across frames without calling `MarkUsed`, leaving visible textures stamped with the frame their set was first written. `ColdTextures` (10 min) and the engine's LRU residency under memory pressure then evicted them, only for the next frame to reload them.
  - Fix (`mobile/KeptSetUse.cs`): postfixes on both set-lookup methods mark the 16 resource slots used, staggered every 16th frame by binding id (29 of 472 sets per frame, ~266 ns each, ~8–10 µs per frame instead of ~140 µs). Enabled only from 1.7.4998 on (where residency sorts a snapshot of use order instead of live numbers, avoiding the older engine's `IComparer` crash); switchable via `markKeptSets=0` in `mobile.txt`.
  - Checked on the test package (quick-test map paused two minutes before eviction): 64 readbacks within 20 s before the fix, 0 after.

## 2026-11-06: crashes with Nivarian Race: the WhiteFallback exception fixed, the GPU loss very likely too

Game 1.7.4998 (older builds from 1.7.4982 on also work) · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.11.04...v2026.11.06) · [Code at the end of the day](https://github.com/samilry/rimworld-android-port/tree/v2026.11.06)

**Fixed**
- With Nivarian Race the game crashed: the GPU was lost while the mod's research window was open, or "Texture 'Core.WhiteFallback' does not have a sampled GPU image" ended it on a return from the background.
  - For a material's empty texture slots the engine binds white fallback textures (a plain one and an array one) that all its renderers share, yet a renderer that is let go disposes them. The game lets its own renderers go only when it quits, so the game alone never meets this.
  - RimUnity, which comes with Nivarian, lets its own renderers go: the screen effects' ones when an effect has finished, and those and its HDR map renderer whenever the picture is rebuilt (on the phone at every return from the background). The map's renderers still pointed at the freed image: reading it can lose the GPU, which is very likely what happened on a tester's Adreno, and materials prepared afterwards found no image and raised the exception.
  - A renderer that is let go now only drops its hold on the two shared fallbacks instead of disposing them; the engine still frees them when it quits. The mod is unchanged.
  - Checked on the test package by letting a renderer go the way RimUnity does: before the fix the same exception ended the game 17 ms later; after it both textures kept their image, and the game ran on at 3× speed, went to the background and came back (rebuilding the picture twice) without an error.
  - The GPU loss itself did not happen on the development phone (it met the exception first); whether it is gone too waits for the tester.

## 2026-11-04: RimWorld 1.7.4998, archives inside the chosen zip

Game 1.7.4998 (older builds from 1.7.4982 on also work) · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.11.03...v2026.11.04) · [Code at the end of the day](https://github.com/samilry/rimworld-android-port/tree/v2026.11.04)

**RimWorld 1.7.4998**
- Ludeon's runtime interface for replacing method bodies changed: the profiler's method timing now goes through a new rewriting pipeline, and the game's own Prepatcher layer (there since 4995) runs mods' "free patches", which change the game's code directly, through new members. Both still need Ludeon's runtime to replace method bodies.
  - The phone gets stand-ins for the 6 new types and 32 new members 4998 refers to, which behave as Ludeon's runtime does when it cannot replace method bodies: the profiler still switches on and off, without method timing, and when a mod has free patches, the log says so in one line and they do not apply.
  - All 92 WaylithClr references of 4998 resolve.
- The engine's own wait for the frame rate limit is now precise: it sleeps until shortly before the next frame, then waits on the clock, with a margin learned from how late its sleeps end (the 95th percentile of the last 128, kept within 25–500 µs). The engine used to sleep whole milliseconds and then spin, and the port replaced that wait with its own; on 4998 the engine's is kept, and older builds keep the port's.
  - The first time it is used, the new wait calls sched_getattr through a raw system call and, if that succeeds, sched_setattr. Android lets apps use only some system calls, and any other one ends the game at once. Both have been on Android's allowlist for apps since 8.0 (bionic's seccomp lists), so no supported Android version blocks them; on the phone the code making these calls ran and the game kept going.
- The engine now handles folders it cannot list (Android/data is one on Android), where files below used to go missing. The port had its own fix for this; it now steps in only for folders on the paths it knows, and leaves other unlistable folders to the engine.
- Checked on 4998: the main menu, a 250x250 save at 3× speed (about 360 ticks a second), and the profiler switched on and off, with no errors from the port.

**Improved**
- When the chosen zip or folder holds another archive instead of the game, the import now goes on or says what to do:
  - Someone chose a RimWorld.zip that held only RimWorld.rar, with the game inside the RAR. The import only said that no game files were found, which looked as if zips were no longer read; the phone's import has never unpacked RAR.
  - When the game is not found, the biggest archive over 100 MB inside is looked at. A zip is unpacked as well and the import goes on. A RAR, 7z or EXE (self-extracting) is named with its size, with the way on: unpack it into a folder with the phone's file manager and choose "folder", or zip the game folder on the PC.
  - RimWorld's own save and settings folder (with Saves and Config) is named as such: it is not the game, which is in Steam's steamapps/common/RimWorld; saves go in through the load page's "Import saves..." (导入存档…) once in the game.

## 2026-11-03: mouse keys on the key wheel again, a description for "record a problem", mod asset bundles found by Workshop id

Game 1.7.4995 (1.7.4990 also works) · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.11.02...v2026.11.03) · [Code at the end of the day](https://github.com/samilry/rimworld-android-port/tree/v2026.11.03)

**Added**
- The key wheel can hold left and right mouse keys again. The two separate on-screen buttons stay.
  - The keys are added in the wheel's setup, among the phone keys.
  - They work like the separate buttons and share their state: a tap on "right" applies to the next touch only, a half-second hold locks it, and "left" goes back to left clicks.
  - Once "right" is switched on from the wheel, the ring closes, so the whole map is free for the click.
  - With the separate buttons switched off in the options, the wheel's keys work on their own.
- "Record a problem" now asks for a description. After the screenshot and the game's state are saved, a text box opens at the top of the screen.
  - The box is not in the screenshot. The game pauses while the tester writes, up to 1000 characters.
  - "Save" or the back key keeps the words; "Skip" keeps only the screenshot and the data.
  - The words are stored with that moment's screenshot and data. The summary of the exported logs starts with the recent marked moments and what was written about each.
- Crash reports can name the method a crash happened in.
  - Some crashes happen in code the runtime compiled while the game ran, and the report used to show only an address there.
  - For three days after a native crash, the runtime lists the methods it compiles in every run. If the game crashes in such code again in those days, the report names the method, including methods made by mods' Harmony patches.
  - Starting takes about 3 % longer on those days; otherwise nothing is listed.

**Fixed**
- Effects, textures and sounds in some mods' asset bundles were not found. Milira Imperium's shield, for example, was drawn as an opaque white disc with stripes, which a tester took for screen corruption.
  - These mods' authors build their bundles with paths under the folder the Workshop gives the mod on the PC, named after its Workshop id, and the game looks things up under the mod's folder name (or its package id).
  - On the phone a mod keeps the folder it was imported with, which need not be its id (many of one tester's mods were in "updated-<number>" folders), so nothing was found and the shader fell back to the engine's default.
  - A name not found under the folder is now looked up under the mod's Workshop id as well, as on the PC, and so are folders of textures and sounds. Folders keep their names, and mod settings are not affected.

## 2026-11-02: RimWorld 1.7.4995, public source, reproducible build

Game 1.7.4995 (1.7.4990 also works) · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.30...v2026.11.02) · [Code at the end of the day](https://github.com/samilry/rimworld-android-port/tree/v2026.11.02)

**Added**
- Left and right mouse buttons are now two separate on-screen buttons, taken out of the key wheel.
  - Each can be dragged anywhere, and its place is remembered.
  - A tap on "right" applies to the next touch only; a half-second hold locks it.
  - They hide while a mouse is connected.
- Mod update notice on the main menu: once a day, the installed Workshop mods are checked in the background. A click opens the Workshop window with the outdated mods ticked; nothing downloads by itself.
- The game's folders (saves and settings, mods) appear in the phone's Files app through a DocumentsProvider. Mods' "open folder" buttons open them there.

**Fixed and improved**
- Text input:
  - A tap outside a text field is handled before the keyboard closes.
  - Naming fields in mods no longer open the keyboard by themselves.
  - Mods can no longer reopen the keyboard after it was closed.
  - "Done" sends in the Phinix and RimTalk dialogs.
- DragSelect selects the starting cell after a hold, as on the PC.
- Map sounds are panned left and right the way the PC does.
- The inline guard rebuilds only the methods that can actually be affected (startup step about 4 s → 1.8 s on the owner's phone).
- Reopening the Workshop window right after closing it no longer hangs at "connecting".

**RimWorld 1.7.4995**
- The new game build quit at startup on the phone. Three stand-ins fix it:
  - field injection, handled as the PC behaves with that feature switched off (VEF uses its own fallback path);
  - the audio device watchdog, which also brings sound back after Bluetooth headphones disconnect or switch;
  - the profiler's new clock.
- A game assembly that uses another assembly's non-public types skips access checks, as on the PC. This fixes Melee Animation's patches on 4995.

**Source and build**
- The source is published on GitHub under the MIT license, with READMEs in Chinese and English and a technical write-up. Three things are left out of the public history: the private development log, the tester guide (it has game screenshots), and the signing password.
- Reproducible build: `BUILDING.md`, `host/fetch-deps.sh` (pinned versions, SHA-256 checked), `host/env.sh`, `host/build-all.sh` and `.gitattributes`.
  - A fresh clone built from nothing gave a tester APK whose 193 payload files are byte-identical to the development build.
  - On a phone it reached the main menu 27 s after importing the game.
- Unity type-forwarding facades are made again after a game update.
- This changelog.

## 2026-10-30: mod compatibility checked against the PC, item by item

Game 1.7.4990 · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.29...v2026.10.30) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.30)

- Drag and tap tools with a confirm button (mine, deconstruct, cut, zones, walls) now hand each tap or drag to the game separately, in order, as the PC does on each release. Some mods fail when several are merged into one.
- A Desktop folder is created inside the game's folder for mods that reset Harmony's log there.
- Releasing a hold no longer presses DragSelect's buttons.
- Mod lists drawn with the engine's own scroll views scroll by finger, with momentum.
- Smart Speed's buttons are finger-sized.
- With cutout avoidance on, Vanilla Gravship Expanded's panel moves with the architect menu.
- The inline guard covers everything the runtime really inlines, so a mod's patch to a small method always takes effect.
- Patch shapes that work on the PC are handled the same way on the phone: a return inside a try block, leaving a try block, extra values under the return value.
- The port's own fixes survive when a mod unpatches everything.
- Stack traces show file and line, as on the PC (when the mod ships a PDB).
- `.rimunity` files are prepared once.
- x86-flagged assemblies loaded from memory are fixed like files.
- MonoMod flushes the instruction cache.
- Reflection rules now follow the PC's runtime: writing static readonly fields, finding framework private fields by their Mono names.
- Android asks whether to keep data (saves, settings, mods) on uninstall.
- Stand-in libraries are found for mods loaded in special ways.
- User folders (Documents, Pictures, `.config`) exist inside the game's folder.
- Mods' web requests use the phone's proxy.
- "Missing dependency" links and Workshop buttons open the in-game Workshop window.
- Two different mods with the same packageId are both kept on import.
- Mono interface sounds follow the PC's level and panning.
- Emoji draw as monochrome outlines (Noto Emoji) instead of boxes.

## 2026-10-29: the PC's shader compiler, third round of PC parity

Game 1.7.4990 · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.28...v2026.10.29) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.29)

- Shaders that mods bring as source are now compiled on the phone by Slang 2026.19 itself, the compiler the PC game uses, built for Android from source.
  - Of 372 shaders, the 371 the PC compiles come out as byte-identical SPIR-V.
  - The APK grows by about 15 MB. The compiler uses about 250 MB while it works and is unloaded 10 s later.
- Mods' Windows-style backslash paths are rewritten to `/` when mods are prepared. Files that were created with backslashes in their names are moved to the right places.
- Culture rules come from the phone's system ICU, as on the PC: sorting, comparison, normalization, date and number formats.
- "Export save…" in the load window: one save, or all saves as a zip, to Download/RimWorld.
- Links and folders that mods hand to the system: web addresses open in the browser, and folders show where they are.
- The full BinaryFormatter from Microsoft's compatibility package.
- The real chip name in `SystemInfo.processorType`.
- F10 screenshots are also saved to the gallery.
- A hardware keyboard stays with the game after a text field loses focus.
- Importing 100+ mods no longer climbs to 4.5 GB.
- Loading an assembly name twice returns the one already loaded, as on the PC.
- PurePatcher gets the framework assemblies it expects in the game folder.
- Cutout avoidance also applies to the main menu.

## 2026-10-28: font crash, thread stacks, stand-in assemblies

Game 1.7.4990 · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.27...v2026.10.28) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.28)

- An occasional crash in `libimgui_freetype.so`: two threads were making glyphs for the same font at once. Glyph making now takes turns.
- After a GPU device loss while compressing textures, older Adreno GPUs compress on the CPU for 7 days.
- A stand-in assembly made for a mod that loads early could block the real assembly from loading later. The real one now loads, as on the PC.
- Threads that the game and mods start get 16 MB stacks, the same as the main thread. They had 1 MB; the PC gives 1.5 MB.
- Crash reports pick up stack-overflow locations from the system log.
- The gear tab on short screens no longer jumps back to the top when tapped.

## 2026-10-27: RimWorld 1.7.4990, compatibility mode, better reports

Game 1.7.4990 (1.7.4985 also works) · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.26...v2026.10.27) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.27)

- Support for 1.7.4990: an adapter for engine types that moved, and the new font fallback. 4985 and 4990 both work.
- New compatibility mode: it turns off every layout change the port makes, to tell whether an interface problem comes from the port.
- Errors that show both the port and a mod on the stack are marked as possible conflicts.
- Crash reports now include:
  - `summary.txt`, the log's errors grouped by message;
  - `mods.txt`, each mod's packageId, supported versions and load order;
  - `watch.txt`, memory and stalls while loading;
  - for native crashes, the memory region of the faulting address.
- GWP-ASan is enabled.
- New: MP4 playback through MediaCodec, KTX and KTX2 textures, a clipboard shared with the phone, links that open in the browser.
- A warning appears when the imported game is newer than the APK supports.
- Fixed:
  - Readable Numbers made the interface disappear.
  - The Mali ASTC cache stopped growing just below its limit.
  - The options page lost the port's rows when a mod patch threw.
  - The speed buttons went back to PC size.
  - An ImGui assert crash while scrolling long mod lists.
  - Decimal formatting now matches the PC.
  - The main thread's stack went from 1 MB to 16 MB.
  - Fields that moved to a base class (mod preparation rules v13).
  - Code that refers to missing mods fails as it does on the PC.
  - Newer library references resolve as on the PC.
  - Shader variable names such as `common` now compile.
- The log counts loaded and missing textures and sounds per mod.
- A swipe-away is no longer reported as an abnormal exit.
- An automated smoke test of 34 popular interface mods found no port errors.

## 2026-10-26: the cause of missing textures, input mode detection, confirm buttons for dev tools

Game 1.7.4985 · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.25...v2026.10.26) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.26)

- The atlas cache is checked page by page at startup, and rebuilt when a tile is missing.
- The cause of the missing tiles: Adreno 600/700 GPUs read atlas pages that were not finished yet. Atlas pages are now compressed on the CPU on Adreno GPUs below the 800 series.
- Mod assemblies flagged 32-bit x86 only (EPOE) load as on the PC.
- The command grid wraps before the time buttons.
- Cutout fixes:
  - Better Architect Menu's panel;
  - research tabs;
  - table pages sized to the screen;
  - RimHUD at large UI scales.
- A double tap counts only on the same thing.
- Keyboards switch the input mode only once they are typed on. Bluetooth sleep no longer flips modes.
- The confirm bar sits beside the game's shape and rotate arrows. Drags released over a button end properly.
- Number fields are selected whole on a tap.
- Dev-mode map tools and one-tap placement tools in mods (Universal Blueprints) get confirm and cancel buttons.
- Import errors are explained for files that are still downloading or in the trash.

## 2026-10-25: list momentum, render resolution

Game 1.7.4985 · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.24...v2026.10.25) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.25)

- Render resolution option: native, 1080p or 720p. The UI scale is never changed automatically; a hint shows which scale keeps the same size.
- Coasting lists no longer leave a blank band, and fling distance no longer depends on the frame rate.
- The gear tab keeps one size.
- Importing a single `.rws` save works.
- The save dialog no longer opens the keyboard by itself (control ids repeat when a window reopens).
- Dev-mode debug windows scroll by finger.
- The research window no longer widens itself again with cutout avoidance on.
- HugsLib finds its log file.

## 2026-10-24: save import, IME, Kirin and older Mali crashes

Game 1.7.4985 · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.23...v2026.10.24) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.24)

- "Import save…" in the load window.
- Chinese input no longer gets swallowed after the IME process restarts.
- Older Mali-G57 drivers: a depth format they lack is swapped for one they have.
- Kirin phones: MonoMod's architecture detection is fixed, so the port's patches install.
- Key wheel keys can be renamed.
- Cutout fixes for the key wheel and the inspect tabs (with RimHUD too).
- The Log tab responds again.
- The containment platform's transfer and capture choices work (Anomaly).
- Area tools explain, as on the PC, when nothing in the box can be designated.
- The God Hand mod can grab and drag by finger, and its hold-to-charge strike works.
- Dev window lists scroll by finger.
- Monolyn Race's placement tools were checked one by one.

## 2026-10-23: two-step landing, camera cutout, mouse and keyboard mode, command icon size

Game 1.7.4985 · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.22...v2026.10.23) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.23)

- Shuttle and pod landing takes two steps (pick, then confirm), with rotate buttons.
- Camera cutout avoidance: the picture stays full screen, and only the interface that overlaps the hole moves.
- A connected mouse or keyboard switches to PC-style controls automatically (USB or Bluetooth). The mode can also be fixed in the options.
- Command icon size (100/85/70 %) and automatic shrinking when the commands take more than two or three rows.
- Fixed:
  - partly drawn textures on Adreno 6xx/7xx (missing atlas mip levels);
  - crashes on drivers that lack debug functions or extensions;
  - file chooser crashes on some Xiaomi phones (games can now be imported from a fixed folder);
  - "Don't keep activities" is detected;
  - rotated icons in shrunk grids;
  - lists that would not scroll with many mods;
  - a long stall after loading when memory is swapped;
  - transient GPU memory from mods that process hundreds of textures at the main menu (800 MB → 120 MB);
  - memory access violations in mods are caught as on the PC instead of crashing;
  - a crash from a freed texture after long play.
- A faster warm-up after loading was tried, measured slower on a late-game save, and reverted the same evening.

## 2026-10-22: touch fixes, RimWorld 1.7.4985, Linux copies of the game

Game 1.7.4985 (4984 and 4982 also work) · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.21...v2026.10.22) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.22)

- Two touch bugs:
  - a hold joined by a second finger swallowed every later tap;
  - quick repeated swipes counted as double taps.
- Support for 1.7.4985 (frame pacing, texture copies, text layout). The owner's phone with 147 mods runs about 360 TPS and 114 FPS at triple speed.
- A long press dismisses letters, like a right click.
- An input bar shows the text being typed when the keyboard covers the field. "Done" only ends input.
- Manual saves no longer open the keyboard. Edge scrolling is off for fingers.
- Mod folders the game cannot read are skipped, with an explanation, instead of a black screen.
- No more false crash reports. Adreno 7xx driver hints are filtered out of the log.
- A game version reminder appears at the main menu.
- Allow Tool's drag tools act when the finger lifts and have a cancel button.
- Architect grids that do not fit are scaled down.
- Linux and Mac copies of the game import correctly: the Steam stub is shipped under both library names.

## 2026-10-21: RimWorld 1.7.4984, ASTC textures on Mali, sturdier import

Game 1.7.4984 (4982 also works) · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.20...v2026.10.21) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.21)

- Support for 1.7.4984. Vanilla Gravship Expanded loads again after its update that day.
- Mali GPUs get ASTC textures:
  - atlases are compressed on the first start, other textures in the background on idle cores;
  - a self-test runs at each start;
  - a cache of up to 3 GB keeps the results for 30 days.
- Item textures no longer vanish when zoomed in.
- Profiler mods no longer crash, and more of the PC runtime's compatibility APIs for old mods are in place.
- Key bindings can be set without a keyboard, and Dubs Mint Menus' wheel works by touch.
- The game is less likely to be killed in the background.
- Import hardening:
  - one import at a time;
  - a half-finished import is not taken as done;
  - the import survives the file provider being killed;
  - no recreation on system font or language changes.
- A Mali crash from the UI descriptor pool is fixed.
- A mod that patches a method and then a small method it calls now gets both patches.
- A 1.7 test build of the Multiplayer mod (separate, not in this repository) ran a phone and a PC in the same game for 16 minutes at triple speed without desync.

## 2026-10-20: black screen after Home, UI scale, key wheel, double tap

Game 1.7.4982 · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.19...v2026.10.20) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.20)

- A black screen after coming back from the background is fixed (the surface was not rebuilt).
- UI scale from 0.5x to 4x, with keep or revert after a change.
- 1.6-era mods that failed with `DefaultInterpolatedStringHandler` load: Prepatcher, PurePatcher, Kingfisher.
- World map targets are confirmed by tapping the same place twice.
- Double taps are easier: 0.5 s and about 6 mm.
- Drafted controls are back to normal.
- Key wheel:
  - Shift moved into it;
  - keys are shown with their labels;
  - left, middle and right mouse toggles;
  - any keyboard key can be added.
- "Re-import game" in the launcher icon's menu.
- Mods that check for Linux find their resources (Nice Health Tab).
- Imports on low-memory phones no longer fail.
- No more false crash reports.
- Non-zip files are explained.
- Setup gets all cores.
- Mali icon workarounds.
- Landscape follows the phone's rotation.

## 2026-10-19: the tester APK without the game, RimWorld 1.7.4982, crash reports

Game 1.7.4982 · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.16...v2026.10.19) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.19)

- The tester APK carries the port without the game. Players import their own copy, which PortSetup prepares on the phone.
- Ludeon's EULA notice and third-party licenses are in the tester APK.
- Support for 1.7.4982.
- Mali GPUs, which cannot sample BC textures, get them decoded at load.
- Crash reports and log export for testers, with API keys masked.
- Stand-ins in the Vulkan interposer for debug functions that older drivers lack (Snapdragon 865).

## 2026-10-16: 120 fps, RimWorld 1.7.4980

Game 1.7.4980 · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.15...v2026.10.16) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.16)

- A 120 fps frame rate limit.
- A profile of a late colony at triple speed, and an A/B measuring command.
- Support for 1.7.4980.
- Tap-to-order controls for drafted pawns (reverted on 10-20).

## 2026-10-15: play-testing through MCP, RimWorld 1.7.4979

Game 1.7.4979 · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.14...v2026.10.15) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.15)

- An MCP server and an in-game agent let Claude see, tap and read errors on the phone like a player (`host/mcp`).
- Five rounds of play-testing, with fixes:
  - covered: caravans, travel, drafting in combat, prisoners, weddings, raids, transport pods, the gravship;
  - fixes: a general inline guard, taps eaten by windows that follow the pointer, tool controls with no category open, caravan routes by hold.
- Support for 1.7.4979.
- Mod preparation rules v9.
- Pawn names no longer change on every launch: Mono's string hash is emulated in CoreLib, as in Ludeon's runtime fork.
- The research tree scrolls where it does not fit.
- A "Show TPS and FPS" option.

## 2026-10-14: scheduling, memory, first phone UI round, in-game Workshop

Game 1.7.4976 · [Commits](https://github.com/samilry/rimworld-android-port/compare/v2026.10.13...v2026.10.14) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.14)

- Scheduling and frame rate options:
  - a 32 MiB young generation;
  - finer job batches;
  - a frame rate limit (30/60/90) with a choice of what gives way.
- Efficiency review: the frame limiter sleeps, and the start no longer walks every mod file.
- Against the earlier 1.6 port, on the same vanilla 100-colonist save at triple speed: 31–36 FPS / 339–353 TPS became 57 FPS / 359 TPS.
- Memory in the same scene: about 5.4 GB → 2.3 GB (process plus GPU).
- First phone UI round:
  - tap assist for small targets;
  - an on-screen Shift key;
  - a main bar clear of the rounded corners;
  - search boxes that take focus only from a finger;
  - no window jump on pinch.
- An in-game Steam Workshop downloader (QR code or password sign-in).
- Mod preparation rules v7 and v8.
- A clean quit to desktop. World map names in non-Latin scripts.

## 2026-10-13: from nothing to the main menu, then to 92 mods

Game 1.7.4976 · [Commits](https://github.com/samilry/rimworld-android-port/commits/v2026.10.13) · [Code](https://github.com/samilry/rimworld-android-port/tree/v2026.10.13)

- On the PC, the game ran fully on Microsoft's stock .NET 10 runtime.
- The Android host:
  - a NativeActivity that starts CoreCLR from the `linux-bionic-arm64` runtime pack;
  - a startup hook that maps Unity assembly names to UnityStubs.
- A headless boot on the phone, then a picture:
  - an Android GLFW shim;
  - a Vulkan interposer;
  - arm64 native libraries (VMA, stb, gli, ImGui with 1146 generated C exports, FreeType).
- Harmony runs on the phone (MonoMod on bionic).
- Touch layer v1:
  - gestures, finger scrolling and tooltips on hold;
  - two-step map tools with confirm buttons;
  - fixed UI scale 1.85 and windows fitted to the screen.
- Audio rebuilt on miniaudio and stb_vorbis (AAudio), with Freeverb reverb.
- Mods:
  - type-forwarding facades for 76 Unity assembly names;
  - mod assemblies prepared for the phone's runtime, embedded ones too;
  - in-game mod import and RimSort-style sorting.
- Chinese interface and Chinese input.
- Stand-ins for four leniencies of Mono and the runtime fork. The owner's 92 mods then started with zero errors.
