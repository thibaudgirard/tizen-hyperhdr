#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
sdk=${DOTNET:-dotnet}
"$sdk" build tv/ui/Ui.csproj -c Release -t:Rebuild -m:1 -p:UseSharedCompilation=false
version=$(python3 -c 'from xml.etree import ElementTree as E; print(E.parse("tv/ui/tizen-manifest.xml").getroot().get("version"))')
name="Overscan-HyperHDR-$version.tpk"
src="tv/ui/bin/Release/tizen50/org.overscan.hyperhdr-$version.tpk"
python3 scripts/verify_package.py "$src"
mkdir -p dist
cp "$src" "dist/$name"
(cd dist && shasum -a 256 "$name" > SHA256SUMS)
