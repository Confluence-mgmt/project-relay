export DOTNET_NOLOGO=1; T=Tests/Unity/Relay.Game.CloudTests; nproc
for v in new old; do [ $v = old ] && sed -i '/<ConcurrentGarbageCollection>/d' $T/*.csproj; dotnet build $T 2>&1 | grep -E " error |Elapsed" | head -4
for b in 1 2 3 4; do for i in 1 2 3 4 5; do (dotnet test $T --no-build > /tmp/$v-$b-$i.txt 2>&1) & done; wait; done
echo "== $v"; grep -hE "^(Passed|Failed)!" /tmp/$v-*.txt | sed 's/, Duration.*//' | sort | uniq -c; grep -hE "^  Failed |bytes, and|Expected: less" /tmp/$v-*.txt | sort | uniq -c; done
