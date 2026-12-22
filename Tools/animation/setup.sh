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
curl -sfL -o Superhero_Male_FullBody.gltf "$FROM/Base%20Characters/Godot%20-%20UE/Superhero_Male_FullBody.gltf"
curl -sfL -o Superhero_Male_FullBody.bin "$FROM/Base%20Characters/Godot%20-%20UE/Superhero_Male_FullBody.bin"
curl -sfL -o License_Standard.txt "$FROM/License_Standard.txt"
sha256sum -c - <<'SUMS'
e7fcea214ecf8855afbf910b50de6f9c7d1decfb71ca28bad8a4481452dafeb4  Superhero_Male_FullBody.gltf
459003f9745853ae562a85506a2b94dd56515c1f37728f9fa3d2ce1a3e4cd92f  Superhero_Male_FullBody.bin
SUMS
echo "setup: ready in $HOME_DIR"
