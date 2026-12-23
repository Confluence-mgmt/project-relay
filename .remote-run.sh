sed -i '/pressed.Lane = null;/d' Game/Assets/Relay/Runtime/Specs/SpecWindow.cs
dotnet test Tests/Unity/Relay.Game.CloudTests --nologo 2>&1 | grep -E "^ +Failed|error CS|Passed!|Failed!" | sort -u | head
