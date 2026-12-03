#!/bin/bash
# Compiles PortWindowing.dll (the Waylith.Windowing IPlatform/IWindow adapter over libglfw.so for 1.7.5028+).
# Kept separate from PortHooks.dll so PortHooks.dll has no reference to Waylith.Windowing and passes compat-check on
# older 1.7 builds (4982-5005) that still used Brutal.Glfw. usage: windowing/build.sh   (output: build/PortWindowing.dll)
set -e
cd "$(dirname "$0")/.."
. host/env.sh
need "$CSC" "the C# compiler, Microsoft.Net.Compilers.Toolset 4.11.0" "host/fetch-deps.sh fetches it, or set ROSLYN_DIR"
need "$RT/System.Runtime.dll" "the .NET runtime pack for android-arm64, 10.0.12" "host/fetch-deps.sh fetches it, or set DOTNET_RUNTIME_PACK"
need "$HARMONY_DLL" "Harmony's 1.7 0Harmony.dll" "subscribe to the Harmony mod in the Workshop, or set HARMONY_DLL"
GAME_REFS=build/game
[ -f build/game/Waylith.Windowing.dll ] || GAME_REFS=$RIMWORLD_DIR
need "$GAME_REFS/Waylith.Windowing.dll" "Waylith.Windowing.dll (RimWorld 1.7.5028+)" "set RIMWORLD_DIR to the game's folder"
mkdir -p build
{
  echo "-nologo -target:library -optimize+ -nullable:disable -langversion:latest -nostdlib+ -noconfig -deterministic+"
  echo "-out:build/PortWindowing.dll"
  for f in System.Runtime System.Console System.Collections System.Collections.Concurrent System.Runtime.InteropServices System.Threading System.Threading.Thread System.Memory System.Drawing.Primitives System.Private.Uri System.Reflection.Emit.ILGeneration System.Reflection.Emit.Lightweight System.Private.CoreLib netstandard; do echo "-r:\"$(cygpath -w "$RT/$f.dll")\""; done
  echo "-r:\"$(cygpath -w "$HARMONY_DLL")\""
  echo "-r:\"$(cygpath -w "$GAME_REFS/Waylith.Windowing.dll")\""
  echo "windowing/PortWindowing.cs"
} > build/windowing.rsp
dotnet "$CSC" @build/windowing.rsp
if [ -d build/game ]; then cp build/PortWindowing.dll build/game/; fi
ls -la build/PortWindowing.dll | awk '{print "PortWindowing.dll", $5, "bytes"}'
