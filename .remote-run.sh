dotnet build -c Release Tools/Relay.Tools -v q 2>&1 | grep -E " error " | head
dotnet run -c Release --no-build --project Tools/Relay.Tools -- matrix accept 2>&1 | cut -c1-260 | tail -12
echo FILE1; gzip -9c Tools/Relay.Tools/Matrix/known.txt | base64 -w 3000; echo FILE2; gzip -9c docs/design/MATRIX.md | base64 -w 3000; echo FILE3
