# Return to menu during a film: design options for remotes without Top Menu / Pop-up

Date: 2026-12-04. Scope: HDMV (IG) disc on BD-R, our own C# authoring tool. This builds on
[interactive-graphics.md](interactive-graphics.md), [hdmv-navigation.md](hdmv-navigation.md) and
[compatibility.md](compatibility.md) and does not repeat them. It is background for ADR-0004
(`docs/decisions/0004-in-film-menu-button.md`). Every claim has a source number; **[A]** marks anecdotal
(forum or one user's report) and **[U]** marks unverified (inference or not found in a primary source).

## 1. Summary

- **Commercial discs and the authoring tools return to menus during the feature with the Top Menu key and the
  Pop-up key.** Players and remotes are designed around those two keys [S1][S2]. Pop-ups are either HDMV IG
  pop-ups (TMPGEnc, Encore, Scenarist templates) or BD-J [S3][S4][S5][A]. Always-on IG over the feature is
  uncommon on commercial discs [U]. Most authoring tools treat always-on IG as a menu-clip feature, not a feature-film
  feature [S5][A].
- **No disc can see the Back/Return key, in HDMV or in BD-J.** In HDMV, Back is not a user operation
  (hdmv-navigation.md §4). In BD-J, libbluray forwards only digits, arrows, Enter, Pop-up and the four colour keys
  [S6]. The published BD-J key samples list no Return/Back/Escape key [S7]. **BD-J therefore does not solve the
  problem.** It receives the same arrows and OK that an always-on IG button already receives.
- HDMI-CEC does define "Media Top Menu" (0x10) and "Media Context-Sensitive Menu" (0x11, effectively Pop-up)
  [S8]. Remotes such as the Fire TV remote simply do not send them (our hardware test, ADR-0004). Arrows, Select
  and Back (0x0D) are what reaches the player.
- **Recommendation: keep ADR-0004** (always-on IG with an invisible "Idle" button and an arrow-revealed "OK: Menu"
  button in every title), and keep Top Menu working as the primary path. Add two cheap safety nets: fast-forward
  to the end of a title returns to the menu (already true), and print the instruction on the case/menu. Do not add
  BD-J.

## 2. How viewers get back to menus on commercial discs and in authoring tools (Q1)

| Mechanism | Who uses it | Notes |
|---|---|---|
| **Top Menu key** (Menu Call UO, suspend + resume) | Every HDMV and BD-J disc unless masked | Sony manuals name TOP MENU and POP UP/MENU as the in-film keys [S2]. Samsung calls them DISC MENU and POPUP MENU [S1]. Resume after Top Menu needs `resume_intention_flag` (hdmv-navigation.md §4.1). |
| **Pop-up IG (HDMV)** | Mid-range and pro tools: TMPGEnc Authoring Works (pop-ups BDMV-only, over playing video, chapter jumps) [S3]. Adobe Encore ("basic pop-up for return-to-menu during playback") [S4][A]. Scenarist Designer templates (one always-on + one pop-up template per project) [S5][A] | Needs a Pop-up key. Encore cannot show the pop-up automatically, only on the Menu key [S9][A]. |
| **BD-J menus** | Many studio discs (pop-ups with animation, bookmarks, BD-Live) | Slow start-up: PS3 about 30-40 s, early standalone players up to minutes [S10][S11][A]. Sony: Resume Play is not available on BD-J discs [S12]. |
| **Title-end action** | All tools: the feature's end action returns to a menu | Our disc already does this (hdmv-navigation.md "Return to menu after a title ends"). |
| **Always-on IG over the feature** | Possible in Scenarist / DoStudio / BDeditor (they author arbitrary IG streams [S13]) | No tool documentation or guide found that recommends it for the feature [U]. |

Authoring-guide advice found on "return to menu" and remotes is forum-grade: set the Top Menu (Encore "Title
button") and the Menu/Pop-up remote action per timeline [S9][A]. Some players answer Top Menu when the Menu key
says "operation not available" [S9][A]. If a disc starts with a timeline instead of a menu, Encore discs have lost
Title/Menu key handling [S4][A]. Exit/Back is said to be unavailable to the disc [S14][A]. No source recommends
anything for remotes that lack both keys.

## 3. Options for remotes without Top Menu / Pop-up (Q2)

### 3.1 Always-on IG button in the feature (ADR-0004)

How it works: one IG stream per title clip, `user_interface_model = 0`, page 0 with an invisible default "Idle"
button and a "Menu" neighbour. Arrow keys reach the IG graphics controller during playback; OK runs the button
commands (interactive-graphics.md §5).

Pros:
- Works with any remote that has arrows and OK. That covers CEC pass-through (Select/Up/Down/Left/Right are core
  CEC UI commands [S8]), TV remotes and every Blu-ray remote.
- Pure HDMV. Same code paths as our menus, which are already validated in libbluray.

Cons and pitfalls (what to test):
- **Acquisition.** A display set is decoded only when the reader passes it. After chapter skip, seek, FF/REW,
  resume or a jump into the middle of a clip, the button exists only once the next display set arrives (libbluray
  decodes on read [interactive-graphics.md §5]). Repeat the DS (acquisition points) regularly, every 1-2 s or at
  least at every chapter mark and I-frame entry point [U: exact interval is our choice, not from a spec].
- **Re-initialisation on each DS.** Every complete DS triggers INIT_MENU, which goes to page 0 and resets the
  selection (interactive-graphics.md §5). With repeated DSs, a revealed "OK: Menu" hint can snap back to Idle
  while the viewer is about to press OK. Use `default_selected_button_id_ref = 0xFFFF` so PSR10 survives, or accept
  the snap-back as a time-out. If the DSs are marked as acquisition points / epoch continue rather than new epochs,
  hardware players may keep the state, but that is **[U]**: libbluray ignores the distinction [S15].
- **Decoder model.** Keep each DS tiny (two buttons, one small object, one palette) so the coded-data and object
  buffers and the decode time are trivial (limits in interactive-graphics.md §6). Timestamps (DTS/PTS) must be
  valid. libbluray ignores them, so only hardware validates them.
- **Seamless connection / multi-clip titles.** At each clip boundary the IG must restart in the new clip
  (`GC_CTRL_RESET` on playlist change; a new epoch per clip) [U for hardware behaviour at seamless joins].
- **PG + IG together.** They are separate planes (IG above PG) [U: spec not public; libbluray composes them
  separately]. Place the hint away from the subtitle area (top corner, inside title-safe).
- **Resume after Top Menu.** Resume restores PSRs (PSR10 included) and restarts reading at the resume point. The
  button reappears at the next DS.
- **Stray keys.** Arrow keys no longer do anything else during the film. On HDMV they did nothing anyway. Chapter
  skip, FF/REW and digit keys still work. Set the ICS UO mask to 0 so no player functions are blocked.
- **Rarity.** Always-on IG over a 90+ minute feature is unusual, so player firmware is less exercised on it [U].
  Found no doom9/videohelp reports of failures specific to it (Q4, §5).

### 3.2 Pop-up IG

Needs the Pop-up key (CEC 0x11 or a Blu-ray remote). It does nothing for arrow-only remotes. A clip's IG stream
is either always-on or pop-up, and only one IG stream is active at a time (PSR0), so the two cannot be combined
on one clip [U: inferred from ICS structure, interactive-graphics.md §3]. Pop-up is the commercial norm, but it
serves a subset of the remotes that always-on serves.

### 3.3 Other mechanisms

| Mechanism | Verdict |
|---|---|
| **Stop, then Play** | Sony: Stop once keeps a resume point. Pressing Stop twice clears it, and Play then starts from the beginning of the disc (FirstPlay, then our menu) [S12][S16]. The Fire TV remote has no Stop key, so this does not help the target case. Mention it in the instructions anyway. |
| **FF to the end** | The title's end action returns to the film page. FF reaches the player through CEC on our test setup (ADR-0004). It is slow but works today with no change. |
| **Split the film into segments with menus in between** | Breaks continuous viewing and seamless playback. Rejected. |
| **Short IG time-outs / auto-hide** | Player support varies (ADR-0004). Do not rely on it. |
| **Player-side workarounds** | Some players have their own on-screen action menu that can send the disc menu command [S17][A]. Player-specific, not something we control. |

## 4. BD-J (Q3)

- **Keys:** BD-J receives the HAVi/BD key set: digits, arrows, Enter, Pop-up, colour keys, transport keys
  [S6][S7]. **No Return/Back/Escape** in libbluray's mapping (unknown keys are dropped) [S6], and none in the
  published BD-J key-handling sample [S7]. Top Menu goes to the player, not to the Xlet. Players may lack keys:
  `HRcCapabilities` returns null for missing keys [S7]. **So BD-J gains nothing over always-on IG for an
  arrows/OK/Back remote.** Note [S6] is an older libbluray fork; the current upstream mapping was not reachable
  (code.videolan.org blocks automated fetches) [U].
- **Players:** BD-J is mandatory on video Blu-ray players [S18]. The BDMV recording spec allows BD-J on BD-R
  (compatibility.md). Whether individual players run BD-J from BD-R is **[U]**: no source found.
- **Cost:** a Java toolchain (HD Cookbook) [S18][S19]. Unsigned JARs need no certificate but lose privileged APIs.
  Signing uses HD Cookbook tools; the standard signer cannot sign BD-J JARs [S19][S20][A]. Software players need
  a JRE (VLC: Java + libbluray JAR, compatibility.md). Start-up is 30 s+ on PS3, minutes on old players
  [S10][S11][A]. Sony's Resume Play does not work on BD-J [S12].
- **Hybrid:** index.bdmv sets the object type per title (HDMV = 1, BD-J = 2) [S21], so HDMV menus plus BD-J titles
  is structurally possible. It is not worth it here: the BD-J part would need a JVM start for each film and still
  could not see Back.

## 5. Known risks of always-on IG in long titles (Q4)

No doom9, videohelp, Creative Cow or Adobe thread was found that reports a player failing on always-on IG during
a long feature. Related reports are about menu clips: black frames while the IG loads into the buffer [S22][A],
and loop-point pauses [S5][A]. Absence of reports is weak evidence, since few hobby discs do this. Hardware tests
are the only real check (Sony BDP-S3700 first, then a PS4/PS5 and a Panasonic/LG; compatibility.md test list).

## 6. Options table

| Option | Remotes / players served | Cost | Risks |
|---|---|---|---|
| **Top Menu (existing)** | Blu-ray remotes, universal remotes, CEC remotes that send 0x10 [S8] | None (done) | Not on Fire TV-style remotes |
| **Always-on IG "Idle + Menu" button (ADR-0004)** | Any remote with arrows + OK, all HDMV players | IG stream per title clip, re-mux, new ISO and BD-R, hardware test | Acquisition/DS cadence, selection reset per DS, rarity on long titles [U], subtitle overlap |
| **Pop-up IG** | Remotes with Pop-up key (CEC 0x11) [S8] | Similar to always-on | Cannot coexist with always-on on the same clip; does not serve the target remotes |
| **BD-J in-film menu** | Same keys as always-on (arrows/OK/Pop-up); no Back [S6][S7] | Java toolchain, JVM start-up, possibly signing | Slow load [S10][S11], no Resume Play on Sony [S12], BD-R behaviour [U], VLC needs Java |
| **FF to end returns to menu** | Any remote with FF | None (done) | Slow; viewer must know it |
| **Stop x2 then Play** | Remotes with Stop | None | Not on Fire TV remote; restarts from FirstPlay [S16] |
| **Segmenting the film** | All | Large | Breaks the film; rejected |

## 7. Recommendation

1. **Implement ADR-0004 as decided.** It is the only option that serves arrows/OK-only remotes. BD-J cannot see
   Back either, so it brings cost and no benefit.
2. Make the DS cadence a parameter (start at one DS per GOP-aligned 1-2 s and at every chapter mark). Set
   `default_selected_button_id_ref` deliberately. Test whether the hint snaps back on each repeat.
3. Keep Top Menu unmasked and `resume_intention_flag = 1` on film objects, so Blu-ray remotes keep the standard path.
4. Put the hint where subtitles never are. Test PG on + IG together.
5. Hardware test plan for the new disc: hint reveal/hide, OK to menu, after chapter skip, after FF/REW, after
   Top Menu + Resume, across a clip boundary, with subtitles on, then a full-length play-through for stability.
6. Add viewer guidance on the menu or case insert: "During a film press any arrow, then OK, to return to the menu".

## Sources

- [S1] Samsung, "How to use the Disc Menu, Popup and Title menu": https://www.samsung.com/sg/support/tv-audio-video/how-to-use-the-disc-menu-popup-and-title-menu-when-watching-a-movie
- [S2] Sony BDV-T10 manual (Top Menu, Pop-up Menu, Resume Play): https://www.manualslib.com/manual/760973/Sony-Bdv-T10.html?page=39
- [S3] TMPGEnc Authoring Works 4 tutorial, pop-up menus: https://tmpgenc.pegasys-inc.com/en/product/taw4_tutorial/taw4_tu_menu12.html
- [S4] Adobe Community, Encore title button and menu remote problem with Blu-ray [A]: https://community.adobe.com/questions-729/encore-title-button-and-menu-remote-problem-with-blu-ray-1345622
- [S5] doom9, Tutorial: Scenarist Designer for Interactive Graphics [A]: https://forum.doom9.org/archive/index.php/t-135757.html
- [S6] libbluray (koying fork) `Libbluray.java`, BD-J key mapping: https://github.com/koying/libbluray/blob/master/src/libbluray/bdj/java/org/videolan/Libbluray.java
- [S7] BD-J sample, key information (`HRcCapabilities`, key list), Japanese: https://bd-j.urojima.com/samples/gfx-ui/%E3%82%AD%E3%83%BC%E3%81%AB%E9%96%A2%E3%81%99%E3%82%8B%E5%90%84%E7%A8%AE%E6%83%85%E5%A0%B1%E3%81%AE%E5%8F%96%E5%BE%97/
- [S8] Linux `include/uapi/linux/cec.h` (CEC UI command codes): https://raw.githubusercontent.com/torvalds/linux/master/include/uapi/linux/cec.h
- [S9] Creative Cow, Encore Blu-ray Menu vs Title button [A]: https://creativecow.net/?p=1501512, https://creativecow.net/?p=1515338, https://creativecow.net/?p=1514656, https://creativecow.net/?p=1514873
- [S10] Sound & Vision, PS3 review (BD-J load times) [A]: https://www.soundandvision.com/content/sony-playstation-3-game-consoleblu-ray-player-page-3
- [S11] forum.blu-ray.com, BD-J load times on standalone players [A]: https://forum.blu-ray.com/showthread.php?p=1661230
- [S12] Sony support, resume play / stop point (not on BD-J): https://www.sony.co.uk/electronics/support/articles/00030203
- [S13] DVDLogic IG Editor features: https://dvd-logic.com/ig_editor/features
- [S14] Adobe Community, Exit button to go to previous menu [A]: https://community.adobe.com/t5/premiere-pro-discussions/problem-with-encore-how-do-i-get-the-exit-button-on-my-remote-to-go-to-previous-menu/m-p/8720876/highlight/true
- [S15] libbluray `graphics_processor.c` (epoch handling): https://code.videolan.org/videolan/libbluray/-/blob/0bee3610eaee7310413b407e8558fd692b455269/src/libbluray/decoders/graphics_processor.c
- [S16] Sony DAV-SR1 manual (Stop twice, then Play, from the beginning): https://www.manualslib.com/manual/247686/Sony-Dav-Sr1.html?page=27
- [S17] Sony community, BDP-S6700 HDMI-CEC remote buttons issue [A]: https://community.sony.bg/t5/android-tv/kd-43x8305-amp-bdp-s6700-hdmi-cec-remote-buttons-issue/td-p/2334885
- [S18] Wikipedia, BD-J: https://en.wikipedia.org/wiki/BD-J
- [S19] HD Cookbook security tools readme: https://jovial.com/hdcookbook_repo/security_readme.html
- [S20] VideoHelp forum, BD-J unsigned JARs / certificates [A]: https://forum.videohelp.com/showthread.php?p=2055810
- [S21] libbluray (koying fork) `index_parse.h` (per-title object type): https://github.com/koying/libbluray/blob/master/src/libbluray/bdnav/index_parse.h
- [S22] Creative Cow, black frame while IG loads into the player buffer [A]: https://creativecow.net/?p=1515625
