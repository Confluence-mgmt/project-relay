#!/usr/bin/env bash
# Makes a fresh machine able to run scripts/check.sh. Safe to run again. Linux, and Windows in Git Bash, both on x64.
# It changes nothing outside of ~/.dotnet and needs no administrator:
#   - the .NET SDK pinned in global.json goes there when neither it nor a newer patch of it is on this machine
#   - on Windows also a small file "python3" that calls the python that is installed, when there is no working python3
# Everything else that is missing it only names, all of it at once, with the command that brings it.
# Exit code 0: the check can run. 1: something is missing.
set -euo pipefail
cd "$(dirname "$0")/.."
want=$(sed -n 's/.*"version": *"\([^"]*\)".*/\1/p' global.json)
node_wanted=20 node_offered=24.24.0
node_sum=dde10a3a9dc4b3a942ecd0aef322dd9ed3ad869eebe7988cfba8101efd6ea937 # of the file for linux-x64, from https://nodejs.org/dist/v24.24.0/SHASUMS256.txt
export PATH="$HOME/.dotnet:/opt/dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
windows=
case "$(uname -s) $(uname -m)" in
  "Linux x86_64") ;;
  MINGW*" x86_64"|MSYS*" x86_64"|CYGWIN*" x86_64") windows=1 ;;
  *) echo "setup: $(uname -s) on $(uname -m) is not supported. Only Linux and Windows on x64 are."; exit 1 ;;
esac
sudo=$([ -n "$windows" ] || [ "$(id -u)" = 0 ] || echo "sudo ")

missing=()
# need <what it is and why> <winget id> <apt packages> <dnf packages>
need() {
  if [ -n "$windows" ]; then missing+=("$1" "winget install -e --id $2 --accept-source-agreements --accept-package-agreements")
  elif command -v apt-get >/dev/null; then missing+=("$1" "${sudo}apt-get update && ${sudo}apt-get install -y $3")
  elif command -v dnf >/dev/null; then missing+=("$1" "${sudo}dnf install -y $4")
  else missing+=("$1" "# with the package manager of this system: $3"); fi
}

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
    echo "setup: wrote $HOME/.dotnet/python3. It calls $real, because our scripts ask for python3"
  else
    need "Python 3.9 or newer, for the project rules" Python.Python.3.13 python3 python3
  fi
fi

node_major=$(node -p 'process.versions.node.split(".")[0]' 2>/dev/null || echo 0)
if [ "$node_major" -lt $node_wanted ]; then
  what="Node $node_wanted or newer, for the tests of the replay page"
  if [ -n "$windows" ]; then need "$what" OpenJS.NodeJS.LTS - -
  else
    # From its makers, because many systems only offer an older one. Unpacked only if it is the file we know, and /usr/local keeps its owner.
    missing+=("$what" "curl -fsSLo ~/node.tar.gz https://nodejs.org/dist/v$node_offered/node-v$node_offered-linux-x64.tar.gz && echo \"$node_sum  \$HOME/node.tar.gz\" | sha256sum -c - && ${sudo}tar -xzf ~/node.tar.gz -C /usr/local --strip-components=1 --no-same-owner --no-overwrite-dir && rm ~/node.tar.gz")
  fi
fi

# .NET itself knows whether what is here fits global.json: the pinned version or a newer patch of it. It also stops at once on a Linux without
# libicu, unless it is told to do without.
no_icu="valid ICU package"
ask_dotnet() { said=$( { dotnet --version; } 2>&1 ) && [ -n "$said" ] && has_sdk=1 || has_sdk=; [[ $said != *"$no_icu"* ]] || has_sdk=no-icu; }
install_dotnet() {
  if [ -n "$windows" ]; then
    curl -fsSL https://dot.net/v1/dotnet-install.ps1 -o "$tmp/dotnet-install.ps1" &&
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$tmp/dotnet-install.ps1")" -Version "$want" -InstallDir "$(cygpath -w "$HOME/.dotnet")"
  else
    curl -fsSL https://dot.net/v1/dotnet-install.sh -o "$tmp/dotnet-install.sh" &&
    bash "$tmp/dotnet-install.sh" --version "$want" --install-dir "$HOME/.dotnet"
  fi
}
ask_dotnet
if [ -z "$has_sdk" ] && command -v curl >/dev/null; then
  echo "setup: .NET SDK $want goes to $HOME/.dotnet"
  tmp=$(mktemp -d); trap 'rm -rf "$tmp"' EXIT
  if install_dotnet; then hash -r; ask_dotnet; fi
  [ -n "$has_sdk" ] || missing+=(".NET SDK $want: it could not be installed or does not start, see above" "bash scripts/setup.sh   # once more, or by hand from https://dotnet.microsoft.com/download")
fi
if [ "$has_sdk" = no-icu ] || { [ -z "$has_sdk" ] && [ -z "$windows" ] && ! compgen -G "/usr/lib*/libicuuc.so*" >/dev/null && ! compgen -G "/usr/lib/*/libicuuc.so*" >/dev/null; }; then
  need "libicu, which .NET cannot start without" - libicu-dev libicu
fi

if [ ${#missing[@]} -gt 0 ]; then
  echo; echo "setup: this machine still needs:"
  for ((i = 0; i < ${#missing[@]}; i += 2)); do printf '  - %s\n      %s\n' "${missing[i]}" "${missing[i + 1]}"; done
  if [ -n "$windows" ]; then
    echo "The winget commands accept the licences of these programs for you. Leave out the two --accept parts to read them first."
    echo "Then open a new Git Bash, so that it finds them, and run this again."
  else echo "Then run this again."; fi
  exit 1
fi
echo "setup: ready. .NET SDK $said, $(python3 --version), Node $(node --version)"
