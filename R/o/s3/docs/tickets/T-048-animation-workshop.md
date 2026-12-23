## T-048 The animation workshop, proven on Jinwoo's Q

**User:** Michael watches a short clip of Jinwoo's flurry from the game camera and says "that feels like a League champion", or what is off.

**Lane:** parallel

**Machine:** cloud

**Spec:** 12, 13, 18, 36, RULINGS R33

**Owns:** `Tools/animation/**`, `docs/animation/**`

**Stays out of:** Simulation, Unity project, buying anything

**Blocked by:** none

**Good to know:** Michael, 22 December: we build all animations ourselves, starting from free clips and poses. No paid animation packs. The work happens in Blender without a window, from Python, and every try is rendered and looked at before it counts. Existing open tools for this: blender-cli, blender-animation-mcp, the EL4CTEO and remi-kailli Blender animation skills. Free starting points: Quaternius Universal Animation Library and base characters. T-047 is collecting more. Riot's animators have published how they work: big held poses before the hit, a very fast hit, a clear follow through, poses exaggerated and tilted for the camera above.

**Done when:**
1. `docs/animation/HOW.md`: how the best studios and small teams make fluid, snappy animation for a top-down game, with links, and the rules we take from it (timing, poses, blending, moving the legs while the arms punch).
2. One command makes a clip from its source, renders it from our game camera at normal zoom and close up, and writes a contact sheet and a short video. The same source gives the same clip.
3. Checks that catch what an eye may miss: feet sliding, a jump between frames, a broken loop, hits not on their ticks (5, 14, 23, 32, 48), limbs bending the wrong way.
4. Jinwoo's Q, his run, and both together, on a free stand-in body: at least five rounds of render, judge, improve. Each round keeps its pictures and what was changed and why.
5. The clips come out as FBX with a clean humanoid skeleton that Unity can read, and the licence of everything used is written down.

**Must-hold:** none
