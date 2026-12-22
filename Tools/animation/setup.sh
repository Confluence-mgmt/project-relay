#!/usr/bin/env bash
# Fetches what the workshop needs into a folder outside the repo: Blender as a Python module and the free body.
#   Tools/animation/setup.sh          about 1.5 GB in ~/.cache/relay-animation (or $RELAY_ANIM_HOME)
# Nothing here needs an account. The body is CC0. Its own licence text is fetched with it.
set -euo pipefail
HOME_DIR="${RELAY_ANIM_HOME:-$HOME/.cache/relay-animation}"; mkdir -p "$HOME_DIR/assets"
command -v uv >/dev/null || { echo "setup: install uv first (https://docs.astral.sh/uv/)"; exit 1; }
command -v ffmpeg >/dev/null || { echo "setup: ffmpeg is missing"; exit 1; }
[ -x "$HOME_DIR/venv/bin/python" ] || uv venv -q --python 3.13 "$HOME_DIR/venv"
uv pip install -q --python "$HOME_DIR/venv/bin/python" "bpy==5.3.1" "numpy" "pillow"
# itch.io, the author's own page, only answers a browser. This public copy is pinned to one commit and checked below.
FROM="https://raw.githubusercontent.com/BoQsc/gpu-marching-cubes/54368c0875c5f72be00160fafb040c6ce5c4e760/models/entities/player/Universal%20Base%20Characters%5BStandard%5D"
cd "$HOME_DIR/assets"
fetch() {   # file, sha256, address. The real name appears only after the hash is right
  [ -f "$1" ] && echo "$2  $1" | sha256sum -c --status && return
  local part; part=$(mktemp ".$1.XXXXXX"); trap 'rm -f "$part"' EXIT
  curl -sfL -o "$part" "$3"
  echo "$2  $part" | sha256sum -c --status || { echo "setup: $1 is not the file we checked. Nothing was kept"; exit 1; }
  chmod 644 "$part"; mv "$part" "$1"; trap - EXIT
}
fetch Superhero_Male_FullBody.gltf e7fcea214ecf8855afbf910b50de6f9c7d1decfb71ca28bad8a4481452dafeb4 "$FROM/Base%20Characters/Godot%20-%20UE/Superhero_Male_FullBody.gltf"
fetch Superhero_Male_FullBody.bin 459003f9745853ae562a85506a2b94dd56515c1f37728f9fa3d2ce1a3e4cd92f "$FROM/Base%20Characters/Godot%20-%20UE/Superhero_Male_FullBody.bin"
fetch License_Standard.txt e08f717c3cfd999f4b44f2be4522b11a3ac3c0e5b6364b3a8788d25d4c90ff94 "$FROM/License_Standard.txt"
echo "setup: ready in $HOME_DIR"
