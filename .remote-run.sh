cd R/whole; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5; W="dotnet bin/Release/net10.0/whole.dll"
for x in regular strong; do echo "== $x"; K="seed=33000" $W 480 B,J,K $x | grep "^length\|^ended\|00 wins\|^takedowns\|^full\|^level\|wins against\|^hunts\|^shop\|^ *[0-9]* | \|^B  \|^J  \|^K  \|^ *\(3\|6\|10\|14\)  "; done
