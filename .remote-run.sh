export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet run -c Release --project Tools/Relay.Tools -- matrix accept
echo FILES; tar cz docs/design/MATRIX.md Tools/Relay.Tools/Matrix/known.txt | base64 -w 3000
