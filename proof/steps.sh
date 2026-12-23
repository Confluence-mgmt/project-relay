# From a brand new clone, on one of GitHub's machines. usage: steps.sh <linux|windows>
set -uo pipefail
rid=$([ "$1" = windows ] && echo win-x64 || echo linux-x64); exe=$([ "$1" = windows ] && echo .exe || true)
here=$(cd "$(dirname "$0")" && pwd); export OUT="$here/../out-$1"; mkdir -p "$OUT"; OUT=$(cd "$OUT" && pwd)
bad=0
step() { local n=$1 t=$(date +%s.%N); shift; echo; echo "#### $n"; "$@"; local c=$?; [ $c = 0 ] || bad=1; printf 'TIME %-46s exit %s  %6.1f s\n' "$n" $c "$(awk "BEGIN{print $(date +%s.%N)-$t}")" | tee -a "$OUT/times.txt"; }
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
uname -a; date -u; nproc; python3 --version; dotnet --list-sdks; nvidia-smi 2>&1 | head -3
work=$(mktemp -d); cd "$work"
step "clone" git clone -q https://github.com/Confluence-mgmt/project-relay clone
cd clone; git checkout -q c231c6a310886ac63c53c85e9f43840e04293755; git log -1 --format='%H %s'; git status --short | head
step "scripts/setup.sh" bash scripts/setup.sh
export PATH="$HOME/.dotnet:$PATH"; export DOTNET_ROOT=$HOME/.dotnet; [ -d "$DOTNET_ROOT" ] || unset DOTNET_ROOT
echo "SDK used: $(dotnet --version)"
step "scripts/check.sh" bash scripts/check.sh
step "server package, release, $rid" dotnet publish Server/Relay.Server -c Release -r $rid --self-contained true -o "$work/release" --nologo -v quiet
du -sh "$work/release"; ls "$work/release" | grep -i relay; "$work/release/Relay.Server$exe"; echo "release server says so and ends with $?"
step "server package, debug, $rid" dotnet publish Server/Relay.Server -c Debug -r $rid --self-contained true -o "$work/debug" --nologo -v quiet
step "the evidence program" dotnet publish "$here/Proof.csproj" -c Debug -r $rid --self-contained true -p:Clone="$(pwd -W 2>/dev/null || pwd)" -o "$work/proof" --nologo -v quiet
export PROOF="$work/proof/Proof$exe"
W=$(cd "$OUT" && (pwd -W 2>/dev/null || pwd)); OUT=$W
step "a duel, three processes" bash "$here/match.sh" "$work/debug/Relay.Server$exe" -- duel --kit practice --seed 16 --ticks 3600
step "a whole match, three processes and four bots" bash "$here/match.sh" "$work/debug/Relay.Server$exe" -- match --map full --bots regular --seed 16
cd "$OUT"; sha256sum *.replay *.states-made.txt | tee sums.txt; echo; cat times.txt; exit $bad
