dotnet run -c Release --project Tools/Relay.Tools -- matrix accept 2>&1 | tail -60 | cut -c1-330
echo PAGE; tar czf - docs/design/MATRIX.md Tools/Relay.Tools/Matrix/known.txt | base64 -w 200; echo ENDPAGE
