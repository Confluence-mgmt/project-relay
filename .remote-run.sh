#!/usr/bin/env bash
export PATH="$HOME/.dotnet:/opt/dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
S=Game/Packages/com.relay.core/Runtime/Sim; M=Tools/Relay.Tools/Matrix
git config user.email a@b.c; git config user.name x; git add -A; git commit -qm base
echo "==== tool"
dotnet build Relay.slnx -v quiet 2>&1 | grep -E "error" | head
t(){ sed -i -E "$3" $2; if git diff --quiet; then echo "NOT APPLIED | $1"; return; fi
 o=$(dotnet test Tests/Relay.Tools.Tests --filter FullyQualifiedName~Matrix --nologo 2>&1); echo "$(echo "$o"|grep -qE 'error (CS|CA|IDE)' && echo NOBUILD) $(echo "$o"|grep -oE 'Failed: +[0-9]+' |tail -1) | $1 | $(echo "$o"|grep -E '^ +Failed '|sed -E 's/.*Matrix\.//;s/ \[.*//'|sort -u|tr '\n' ' '|cut -c1-260)"; git checkout -q $2; }
time dotnet test Tests/Relay.Tools.Tests --no-build --filter FullyQualifiedName~Matrix --nologo -v q | tail -2
t "reaction 9->8" $M/Flags.cs 's/ReactionTicks = 9/ReactionTicks = 8/'
t "felt 6->5" $M/Flags.cs 's/FeltTicks = 6/FeltTicks = 5/'
t "warning 3->4" $M/Flags.cs 's/WarningTicks = 3/WarningTicks = 4/'
t "swing 100->101" $M/Flags.cs 's/SwingHp = 100/SwingHp = 101/'
t "swing 100->300" $M/Flags.cs 's/SwingHp = 100/SwingHp = 300/'
t "shove 500->1000" $M/Flags.cs 's/ShoveMm = 500/ShoveMm = 1000/'
t "inside 250->600" $M/Flags.cs 's/InsideMm = 250/InsideMm = 600/'
t "stuck 20->600" $M/Flags.cs 's/StuckMm = 20/StuckMm = 600/'
t "after a death 90->30 ticks" $M/Exchange.cs 's/MostTicks = 90/MostTicks = 30/'
t "swap compares nothing but HP" $M/Exchange.cs 's/hasher.Add\(f.Place.[XY]\);//'
t "offsets one short at the end" $M/Pairs.cs 's/, pair.PressA.LengthTicks\(pair.A.Def\)\);/, pair.PressA.LengthTicks(pair.A.Def) - 1);/'
t "whole scenes: nobody walks" $M/Scene.cs 's/all.Add\(new Scene\(d, Walk: walk, OtherWalk: other\)\);/{ }/'
t "whole scenes: no aim beside" $M/Scene.cs 's/BesideDegrees = 45/BesideDegrees = 1/'
t "seat never compared" $M/Pairs.cs 's/if \(!e.IsSameAs\(Meet\(offset, swapped: true\)\)\)/if (offset > 99999)/'
t "eaten only 3 ticks" $M/Flags.cs 's/<= CastingStage.BufferTicks\)/< CastingStage.BufferTicks)/'
t "cell sign turned" $M/MatrixPage.cs 's/\(isTurned \? -1 : 1\)/1/'
t "ahead % turned" $M/MatrixPage.cs 's/Share\(t.Ahead\)/Share(t.Wasted)/'
t "stale never" $M/Verdicts.cs 's/v.Covers\(f.Kind, p\)\)\)\)/true)))/'
t "guard answers one late" $M/FrameData.cs 's/ofFirst\[\^1\]/ofFirst[^1] + 1/'
t "brace ignored after a block" $M/Flags.cs 's/return isBraced \?/return !isBraced ?/'
t "hits need no tick" $M/Causes.cs 's/ \|\| !mayLand//'
t "hits may come twice" $M/Causes.cs 's/!isOnce \|\| //'
t "vanished never" $M/Causes.cs 's/foreach \(int tick in Vanished\(e, side\)\) yield/foreach (int tick in new int[0]) yield/'
t "no count limit" $M/Causes.cs 's/ \|\| \+\+landed > most//'
t "hits after a stop allowed" $M/Causes.cs 's/ \|\| wasStopped//'
