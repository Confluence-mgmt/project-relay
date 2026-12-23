dotnet build Tools/Relay.Tools -c Release --nologo -v q 2>&1 | grep -E "error|Elapsed" | sort -u
for h in jinwoo,braum,kite jinwoo,jinwoo,jinwoo; do dotnet run --no-build -c Release --project Tools/Relay.Tools -- match --skill beginner --heroes $h --count 800 --seed 160000 | sed -n '2,6p;/smith/p'; done
