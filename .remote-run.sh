export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
T="dotnet test Tests/Relay.Sim.Tests -c Release --logger console;verbosity=detailed"
go(){ $T --filter "$1" 2>&1 | grep -E "RES|error CS|Failed |Passed .*(Nobody|Two_face|State_is)|is still|match [0-9]+:|Total tests|    (Passed|Failed):" | sort -u | cut -c1-700; }
nproc
go "FullyQualifiedName~StuckReview.Sieges|FullyQualifiedName~StuckReview.Outcomes|FullyQualifiedName~StuckReview.One_sided"
go "FullyQualifiedName~Tests.Lanes&FullyQualifiedName!~StuckReview"
echo "==== RULE OFF"
sed -i 's/StallTicks = 15;/StallTicks = 1_000_000;/' Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Lanes/LaneMarch.cs
go "FullyQualifiedName~StuckReview.Sieges|FullyQualifiedName~StuckReview.Outcomes|FullyQualifiedName~StuckReview.One_sided"
go "FullyQualifiedName~Tests.Lanes&FullyQualifiedName!~StuckReview"
