export PATH="$HOME/.dotnet:$PATH" DOTNET_NOLOGO=1
T=Tests/Unity/Relay.Game.CloudTests
run() { timeout -k 5 150 dotnet test $T --no-build --nologo --filter "FullyQualifiedName~With_a_pass_that_was_replaced" --logger "console;verbosity=normal" > /tmp/o.txt 2>&1; grep -hE "ORDER|^  (Passed|Failed) |or this|But was|waiting" /tmp/o.txt | cut -c1-200 | tr "\n" " "; echo; }
build() { dotnet build $T -v q --nologo 2>&1 | grep -E " error |Error" | sort -u | head -5; }
load() { for i in $(seq 10); do (while :; do :; done) & done; }
build; load
for n in $(seq 25); do echo -n "NEW $n: "; run; done
kill $(jobs -p); exit 0
