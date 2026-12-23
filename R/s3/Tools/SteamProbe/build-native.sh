#!/usr/bin/env bash
# Builds Valve's open-source GameNetworkingSockets (BSD-3-Clause) at one pinned commit into .native/ (git-ignored).
# This is NOT the Steamworks SDK. Nothing here needs a Steam account.
# Ubuntu needs: apt-get install cmake ninja-build g++ libssl-dev libprotobuf-dev protobuf-compiler
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
tag=v1.6.1
commit=d534c19aa760df3fb75fd20db13ba1932b8a5463
work=$(mktemp -d); trap 'rm -rf "$work"' EXIT
cd "$work"
git clone -q --depth 1 --branch "$tag" https://github.com/ValveSoftware/GameNetworkingSockets "$work/src"
got=$(git -C "$work/src" rev-parse HEAD)
[ "$got" = "$commit" ] || { echo "build-native: $tag is $got, expected $commit"; exit 1; }
cmake -G Ninja -S "$work/src" -B "$work/build" -DCMAKE_BUILD_TYPE=Release \
  -DBUILD_STATIC_LIB=OFF -DBUILD_SHARED_LIB=ON -DENABLE_ICE=OFF > "$work/cmake.log" || { cat "$work/cmake.log"; exit 1; }
ninja -C "$work/build" > "$work/ninja.log" || { tail -50 "$work/ninja.log"; exit 1; }
mkdir -p "$here/.native"
cp "$work/build/bin/libGameNetworkingSockets.so" "$here/.native/"
cp "$work/src/LICENSE" "$here/.native/GameNetworkingSockets-LICENSE.txt"
echo "build-native: GameNetworkingSockets $tag ($commit) is in Tools/SteamProbe/.native"
