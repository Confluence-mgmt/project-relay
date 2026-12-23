cd R/s3; dotnet build Tools/Relay.Tools -c Release 2>&1 | grep -E " error |Elapsed" | sort -u | head -5
for x in regular strong; do echo "TODAY $x"; dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll match --count 240 --seed 5001 --skill $x --heroes braum,jinwoo,kite | grep -E "^length|ended|at .*wins"; done
