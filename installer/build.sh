#!/bin/bash
# build.sh <the app's zip of a release> <out.exe>: how the setup of a release is made (Linux with Mono's mcs and Python 3). On Windows: build.bat
# -sdk:4.7.2-api = Microsoft's own surface of .NET Framework 4.7.2: without it mcs takes Mono's library, which has methods Windows lacks
set -e; ZIP=$(realpath "$1"); OUT=$(realpath -m "$2"); cd "$(dirname "$0")"; T=$(mktemp -d); V=$(unzip -p "$ZIP" version.json | sed -n 's/.*"version": *"\([^"]*\)".*/\1/p'); [ -n "$V" ]
printf 'using System.Reflection; [assembly: AssemblyTitle("Mirrorsea Studio Setup")] [assembly: AssemblyProduct("Mirrorsea Studio")] [assembly: AssemblyCompany("Abzu")] [assembly: AssemblyVersion("%s.0")]\n' "$V" > $T/Version.cs
M="mcs -nologo -optimize+ -langversion:5 -sdk:4.7.2-api -target:winexe -platform:x64 -r:System.Windows.Forms.dll -r:System.Drawing.dll -r:System.Core.dll -r:System.IO.Compression.dll -resource:side.jpg,side.jpg -resource:logo.png,logo.png"
python3 res.py $T/r.res "$V" "Remove Mirrorsea Studio" "Remove Mirrorsea Studio.exe"; $M -win32res:$T/r.res -out:$T/remove.exe Setup.cs Texts.cs $T/Version.cs
python3 res.py $T/s.res "$V" "Mirrorsea Studio Setup" "$(basename "$OUT")"; $M -win32res:$T/s.res -resource:"$ZIP",app.zip -resource:$T/remove.exe,remove.exe -out:"$OUT" Setup.cs Texts.cs $T/Version.cs
cp $T/remove.exe "${OUT%.exe}.remove.exe.tmp"; rm -rf $T; echo "$OUT: $V, $(stat -c %s "$OUT") bytes"
