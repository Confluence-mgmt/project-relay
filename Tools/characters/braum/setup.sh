#!/usr/bin/env bash
# Fetches the one borrowed shape for Braum besides the free body: the bull's head on his stone shoulder. 0.4 MB, no account.
# Bull Head by Tina, Poly Haven, https://polyhaven.com/a/bull_head. CC0 from the maker's own site, https://polyhaven.com/license:
# "Our assets are all licensed as CC0". Run Tools/animation/setup.sh and Tools/characters/setup.sh first.
set -euo pipefail
D="${RELAY_CHAR_HOME:-$HOME/.cache/relay-characters}/polyhaven/bull_head"; mkdir -p "$D"; cd "$D"; FROM=https://dl.polyhaven.org/file/ph-assets/Models/gltf
fetch() {   # file, sha256, address. The real name appears only after the hash is right
  [ -f "$1" ] && echo "$2  $1" | sha256sum -c --status && return
  local part; part=$(mktemp ".$1.XXXXXX"); trap 'rm -f "$part"' EXIT; curl -sfL -A "asset-fetch/1.0" -o "$part" "$3"
  echo "$2  $part" | sha256sum -c --status || { echo "setup: $1 is not the file we checked. Nothing was kept"; exit 1; }
  chmod 644 "$part"; mv "$part" "$1"; trap - EXIT
}
fetch bull_head_1k.gltf 02385d6be1cee95c1ee614cb01b619d3aeb9ea5e90504562ce4eb57f06e75947 "$FROM/1k/bull_head/bull_head_1k.gltf"
fetch bull_head.bin 935f767641f7f0ac80aba121746db7d1f51fce475817e208ce6a51f5768e5ec3 "$FROM/8k/bull_head/bull_head.bin"
echo "setup: ready in $D"
