#!/usr/bin/env bash
# Makes a fresh machine able to run scripts/check.sh. Safe to run again.
# Installs the .NET SDK pinned in global.json into ~/.dotnet when it is missing.
set -euo pipefail
cd "$(dirname "$0")/.."
want=$(sed -n 's/.*"version": *"\([^"]*\)".*/\1/p' global.json)
export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
if dotnet --list-sdks 2>/dev/null | grep -q "^$want "; then echo "setup: .NET SDK $want is ready"; exit 0; fi
tmp=$(mktemp -d); trap 'rm -rf "$tmp"' EXIT
curl -fsSL https://dot.net/v1/dotnet-install.sh -o "$tmp/dotnet-install.sh"
bash "$tmp/dotnet-install.sh" --version "$want" --install-dir "$HOME/.dotnet"
"$HOME/.dotnet/dotnet" --version
