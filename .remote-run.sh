export PATH="$HOME/.dotnet:$PATH" DOTNET_NOLOGO=1
rm -f Tests/Unity/Relay.Game.CloudTests/Lobby/ReviewProbes.cs
cd Tests/Unity/Relay.Game.CloudTests; dotnet build -v q --nologo 2>&1 | grep -E " error " | head
sh_run(){ for i in $(seq 1 $2); do timeout 120 dotnet test --no-build --nologo --filter "Name~$1" > /tmp/o 2>&1 && echo "$3 $i ok" || { echo "$3 $i RED"; grep -vE "^\s+at (NUnit|System|Microsoft)" /tmp/o | grep -A25 "Failed With\|Failed There" | cut -c1-900 | head -30; }; done; }
sh_run With_a_pass_that_was_replaced 15 quiet
for k in 1 2 3 4 5 6 7 8; do (while :; do :; done) & done
sh_run With_a_pass_that_was_replaced 12 busy
kill $(jobs -p); exit 0
