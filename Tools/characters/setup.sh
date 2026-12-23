#!/usr/bin/env bash
# Fetches the free body into a folder outside the repo: ~/.cache/relay-characters, or $RELAY_CHAR_HOME. About 150 MB, no account.
# MakeHuman's base mesh, shape targets and weights are CC0 (LICENSE.ASSETS.md in the download). Its program is AGPL: we do not run or copy it.
# Blender comes from Tools/animation/setup.sh (bpy 5.3.1, numpy, pillow).
set -euo pipefail
H="${RELAY_CHAR_HOME:-$HOME/.cache/relay-characters}"; mkdir -p "$H"; PIN=a8bc2d54ff0ac92e78ff71431b1023eda42bf482
[ -d "$H/makehuman" ] || git clone -q --filter=blob:none --sparse https://github.com/makehumancommunity/makehuman.git "$H/makehuman"
cd "$H/makehuman"; git sparse-checkout set makehuman/data/3dobjs makehuman/data/targets makehuman/data/rigs; git checkout -q "$PIN" 2>/dev/null || { git fetch -q --depth 1 origin "$PIN"; git checkout -q "$PIN"; }
test -s makehuman/data/3dobjs/base.obj; grep -q "CC0" LICENSE.ASSETS.md; echo "setup: ready in $H"
