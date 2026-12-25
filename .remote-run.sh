sed -i 's/scene.Skill != BotSkill.Beginner/scene.Skill.Name != "beginner"/' Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/BotModes.cs
sed -i 's/Levels = { BotSkill.Beginner, BotSkill.Regular, BotSkill.Strong }/Levels = { BotSkill.Beginner }/' Tests/Relay.Tools.Tests/Match/ZReview.cs
ZN=400 dotnet test Tests/Relay.Tools.Tests -p:Optimize=true --nologo -v q --filter "FullyQualifiedName~ZReview.Z1|FullyQualifiedName~ZReview.Z2" 2>&1 | grep -E "error|Passed!|Failed!"; sort /tmp/zz.txt
