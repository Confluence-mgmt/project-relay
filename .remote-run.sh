dotnet run -c Release --project Tools/Relay.Tools -- matrix accept
echo ==PAGE; cat docs/design/MATRIX.md | sed -n '/Played/,$p'; echo ==KNOWN; cat Tools/Relay.Tools/Matrix/known.txt; echo ==END
