#!/usr/bin/env bash
# Makes a fresh machine able to run scripts/check.sh. Safe to run again. Linux, and Windows in Git Bash.
# Installs the .NET SDK pinned in global.json into ~/.dotnet when it is missing. That needs no administrator. Everything else that is
# missing it only names, all of it at once, with the command that brings it. Exit code 0: the check can run. 1: something is missing.
set -euo pipefail
cd "$(dirname "$0")/.."
want=$(sed -n 's/.*"version": *"\([^"]*\)".*/\1/p' global.json)
node_wanted=20 node_offered=24.24.0
export PATH="$HOME/.dotnet:/opt/dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
case "$(uname -s)" in MINGW*|MSYS*|CYGWIN*) windows=1 ;; *) windows= ;; esac
sudo=$([ -n "$windows" ] || [ "$(id -u)" = 0 ] || echo "sudo ")

missing=()
# need <what it is and why> <winget id> <apt packages> <dnf packages>
need() {
  if [ -n "$windows" ]; then missing+=("$1" "winget install -e --id $2 --accept-source-agreements --accept-package-agreements")
  elif command -v apt-get >/dev/null; then missing+=("$1" "${sudo}apt-get update && ${sudo}apt-get install -y $3")
  elif command -v dnf >/dev/null; then missing+=("$1" "${sudo}dnf install -y $4")
  else missing+=("$1" "# with the package manager of this system: $3"); fi
}

has_sdk() { dotnet --list-sdks 2>/dev/null | grep -q "^$want "; }

command -v curl >/dev/null || need "curl, to download .NET" cURL.cURL "curl ca-certificates" "curl ca-certificates"

# Run, not only looked for: Windows has a python and a python3 that only open the store. What python.org installs there is called python.
is_python() { "$@" -c 'import sys; sys.exit(sys.version_info < (3, 9))' >/dev/null 2>&1; }
if ! is_python python3; then
  real=
  if [ -n "$windows" ]; then
    while IFS= read -r each; do if is_python "$each"; then real=$each; break; fi; done < <(type -aP python python3)
  fi
  if [ -n "$real" ]; then
    # The scripts look into this folder first.
    mkdir -p "$HOME/.dotnet"
    printf '#!/bin/sh\nexec "%s" "$@"\n' "$real" > "$HOME/.dotnet/python3"
    chmod +x "$HOME/.dotnet/python3"; hash -r
  else
    need "Python 3.9 or newer, for the project rules" Python.Python.3.13 python3 python3
  fi
fi

node_major=$(node -p 'process.versions.node.split(".")[0]' 2>/dev/null || echo 0)
if [ "$node_major" -lt $node_wanted ]; then
  what="Node $node_wanted or newer, for the tests of the replay page"
  if [ -n "$windows" ]; then need "$what" OpenJS.NodeJS.LTS - -
  else
    # Many systems only offer an older one.
    case "$(uname -m)" in x86_64) cpu=x64 ;; *) cpu=arm64 ;; esac
    missing+=("$what" "curl -fsSL https://nodejs.org/dist/v$node_offered/node-v$node_offered-linux-$cpu.tar.gz | ${sudo}tar -xz -C /usr/local --strip-components=1")
  fi
fi

if ! has_sdk && command -v curl >/dev/null; then
  echo "setup: .NET SDK $want goes to $HOME/.dotnet"
  tmp=$(mktemp -d); trap 'rm -rf "$tmp"' EXIT
  if [ -n "$windows" ]; then
    curl -fsSL https://dot.net/v1/dotnet-install.ps1 -o "$tmp/dotnet-install.ps1"
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$tmp/dotnet-install.ps1")" -Version "$want" -InstallDir "$(cygpath -w "$HOME/.dotnet")"
  else
    curl -fsSL https://dot.net/v1/dotnet-install.sh -o "$tmp/dotnet-install.sh"
    bash "$tmp/dotnet-install.sh" --version "$want" --install-dir "$HOME/.dotnet"
  fi
fi

# On Linux .NET stops at once without this library, unless it is told to do without. Its install script says so only in passing.
if has_sdk; then
  said=$( { dotnet --version; } 2>&1 || true)
  if [[ $said == *"valid ICU package"* ]]; then need "libicu, which .NET cannot start without" - libicu-dev libicu; fi
elif [ -z "$windows" ] && ! ls /usr/lib*/libicuuc.so* /usr/lib/*/libicuuc.so* >/dev/null 2>&1; then
  need "libicu, which .NET cannot start without" - libicu-dev libicu
fi

if [ ${#missing[@]} -gt 0 ]; then
  echo; echo "setup: this machine still needs:"
  for ((i = 0; i < ${#missing[@]}; i += 2)); do printf '  - %s\n      %s\n' "${missing[i]}" "${missing[i + 1]}"; done
  if [ -n "$windows" ]; then echo "Then open a new Git Bash, so that it finds them, and run this again."; else echo "Then run this again."; fi
  exit 1
fi
dotnet --version | grep -qx "$want" || { echo "setup: .NET SDK $want does not start, although its installer ran. See above."; exit 1; }
echo "setup: ready. .NET SDK $want, $(python3 --version), Node $(node --version)"
