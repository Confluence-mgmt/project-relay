cat > /tmp/mm.py <<'X'
import subprocess,re
D='Game/Assets/Relay/Runtime/Settings/'
K,G,S,F,R,P,W,Q,C=[D+x+'.cs' for x in('KeySet','GameSettings','SettingsText','SettingsFile','KeyReader','SettingsPlaces','SettingsWindow','SettingsPainter','TeamColours')]
L=[(None,K,'',''),
('clash silently taken',K,'if (other != action && answer == ClashAnswer.Ask) return KeyResult.Clash;',''),
('swap loses key',K,'keys[there] = keys[here];','keys[there] = GameKey.None;'),
('forbidden keys',K,' || KeyNames.WhyNot(key) != null',''),
('second place ignored',R,'place < KeySet.Places; place++','place < 1; place++'),
('focus ignored',R,'pressed[i] |= down && hasFocus','pressed[i] |= down'),
('not asked before',R,'bool down = button.wasPressedThisFrame,','bool down = button.isPressed && button.wasPressedThisFrame,'),
('name longer',R,' || name.Length > 3',''),
('no zeros check',S," && text.IndexOf('\\0') < 0",''),
('whole without end',S,'lines[lines.Length - 1].Trim() == Last','lines.Length > 5'),
('unknown lost',S,'settings.Unknown.Add(','_ = ('),
('unread lost',S,'else settings.Unread[info.Key] = value;',''),
('unread key lost',S,'if (!isKnown) unread.Add((action.Action, value));',''),
('unread key for ever',S,' && read.First == first && read.Second == second',''),
('version down',S,'Math.Max(Version, settings.FileVersion)','Version'),
('missing not usual',S,'KeySet.PresetKey(KeyPreset.League, action','KeySet.PresetKey(KeyPreset.Dota, action'),
('first line counts',S,'entries[name] = line.Substring(sign + 1).Trim();','if (!entries.ContainsKey(name)) entries[name] = line.Substring(sign + 1).Trim();'),
('old first',F,'new[] { New, Name, Old }','new[] { Old, Name, New }'),
('new ignored',F,'new[] { New, Name, Old }','new[] { Name, Old }'),
('broken over good',F,'SettingsText.IsWhole(before) ? Old : Broken','Old'),
('written in place',F,'disk.Write(New, SettingsText.Write(settings));','disk.Write(Name, SettingsText.Write(settings)); disk.Write(New, SettingsText.Write(settings));'),
('faults escape',F,'problem is IOException || problem is UnauthorizedAccessException','problem is IOException'),
('huge file',F,'file.Length > Longest ? "" : ',''),
('drag all time',W,'if (pressed.IsMouseHeld) Settings.Set(slider, SettingsPlaces.ValueAt(slider, at.x));','Settings.Set(slider, SettingsPlaces.ValueAt(slider, at.x)); if (pressed.IsMouseHeld) { }'),
('size at once',W,'if (dragged != SettingId.InterfaceSize) Size','Size'),
('save while dragging',W,'if (dragged == null && now','if (now'),
('no save on close',W,'            dragged = null;\n            SaveNow();','            dragged = null;'),
('never saved late',W,'now >= changedAt + SaveAfterSeconds','now < 0f'),
('reset at once',W,'if (isResetArmed) Settings.Reset(Page);','Settings.Reset(Page);'),
('armed for ever',W,'                if (!(pressed.Click && Hover.Kind == SettingsSpotKind.Reset) && !(pressed.Enter && Focus.Kind == SettingsSpotKind.Reset)) isResetArmed = false;\n',''),
('behind question',W,'if (Question != null) Answer(pressed);\n            else if','if (Question != null) Answer(pressed);\n            if'),
('hover behind question',P,'if (isAsking) return','if (isAsking && Swap.Contains(at)) return'),
('yes is no',W,'if (isYes) Settings.Keys.Set','if (isNo) Settings.Keys.Set'),
('clear not',W,'Settings.Keys.Clear((GameAction)Focus.Row, Focus.Part);','Settings.Keys.Clear((GameAction)0, Focus.Part);'),
('notes for ever',W,'            Settings.Notes.Clear();\n',''),
('letters not learned',Q,'keyNames[i] = KeyReader.NameOn((GameKey)i)','keyNames[i] = KeyNames.Of((GameKey)i)'),
('too large',P,'Mathf.Min(HudPen.ScaleOf(view) * percent / 100f, Mathf.Min(area.width / (Width + 2f * Margin), area.height / (Height + 2f * Margin)))','HudPen.ScaleOf(view) * percent / 100f'),
('percent ignored',P,'* percent / 100f',''),
('deutan as usual',C,'case ColourSight.Deutan: return new TeamColours(new Color(0.10f, 0.32f, 1f), new Color(1f, 0.65f, 0.60f)','case ColourSight.Deutan: return new TeamColours(new Color(0.10f, 0.32f, 1f), new Color(0.95f, 0.18f, 0.12f)'),
('tritan old blue',C,'new Color(0f, 0.75f, 0.80f)','new Color(0.15f, 0.42f, 1f)'),
('master ignored',G,'(sound == SettingId.Master ? 1f : this[SettingId.Master] / 100f)','1f'),
('reset all pages',G,'if (info.Page == page) Set','Set'),
('set keeps unread',G,'            Unread.Remove(SettingInfo.Of(id).Key);\n',''),
]
KEEP=(None,'name longer','no zeros check','missing not usual','huge file','armed for ever','clear not')
for n,f,a,b in L:
    if n not in KEEP: continue
    o=open(f).read()
    if n:
        if o.count(a)!=1: print('MUT',n,'NOT APPLIED',o.count(a),flush=True); continue
        open(f,'w').write(o.replace(a,b))
    out=subprocess.run(['timeout','150','dotnet','test','Tests/Unity/Relay.Game.CloudTests','--filter','FullyQualifiedName~SettingsFile|FullyQualifiedName~KeySettings|FullyQualifiedName~SettingsWindow|FullyQualifiedName~SettingsColour'],capture_output=True,text=True).stdout
    red=sorted(set(re.findall(r'^  Failed (\S+)',out,re.M))); err=re.findall(r'error \w+: .{0,90}',out)[:1]
    print('MUT',n,'COMPILE '+err[0] if err else ('CAUGHT' if red else 'SURVIVED'),red[:3],flush=True)
    open(f,'w').write(o)
X
python3 /tmp/mm.py
