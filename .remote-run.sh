dotnet run -c Release --project Tools/Relay.Tools -- matrix accept
dotnet run -c Release --project Tools/Relay.Tools -- matrix rehearse
echo ==KNOWN; cat Tools/Relay.Tools/Matrix/known.txt; echo ==PAGE; cat docs/design/MATRIX.md; echo ==STOP
exit 0
