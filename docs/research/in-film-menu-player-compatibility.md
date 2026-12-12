# In-film "OK: Menu" button: player and console compatibility (web research)

Date: 2026-12-04. Scope: web research only, no device testing. Every claim below cites a source. Items marked
**[unverified]** are inferences or anecdotes; items marked **[spec]** come from Blu-ray IG descriptions in patents or
from open-source player code, not from the licensed BD-ROM specification itself.

## Summary

- **The always-on (AO) UI model itself is standard HDMV.** The interactive composition carries
  `user_interface_model` = Always-On or Pop-Up; in AO the menu appears and disappears with AV-clip playback, without a
  user key [spec, S1]. Every BD-ROM player should therefore decode it. Nothing found documents any hardware player
  that ignores AO IG during a movie title, but **no source confirms that it works on any specific player either**.
  Field reports on AO menus in movie playlists are thin (doom9 threads, mostly about authoring) [S8, S9, S10].
- **The design breaks in libbluray players (VLC, Kodi, and others) as specified.** libbluray drops all key input to an IG
  page until it has *drawn at least one button object* (`ig_drawn`). A truly invisible idle button with no object
  (object id 0xFFFF) means arrows and OK never reach the menu [S5]. **Fix:** give the idle button a real object made
  of fully transparent pixels.
- **user_time_out_duration in AO only returns to page 0.** It does not deselect a button on the same page [S1, S5].
  To make "OK: Menu" go away by itself, put it on page 1 and reach it from page 0 with an auto-action button. The
  timeout then returns to page 0. libbluray implements the user timeout but **not** `selection_time_out_pts` or
  `composition_time_out_pts`, so do not rely on those [S5].
- **Consoles route keys differently.** On PS4 the X button is documented as Pause/Play during playback, and Top Menu
  and Pop-Up Menu are entries in the OPTIONS control panel [S2]. On PS3, Triangle opens a control panel with Top Menu
  and Pop-Up Menu entries [S3]. On Xbox, the controller Menu button opens the disc's pop-up menu [S11]. Whether
  console arrow and X/A keys reach an AO IG during playback is **not documented** for any console.
- **Burned BD-R (BDMV):**
  - PS4 and PS5 officially support it, excluding BD-R/RE XL and BD-RE 1.0 [S2b, S4].
  - PS3 officially supports BD-R/RE, but users report many failures [S6, S7].
  - Xbox One gained BD-R/BD-RE support in a November 2016 app update; nothing official was found for Series X [S12, S13].
  - Standalone players vary: Panasonic lists BD-R in BDMV; LG and Samsung manuals word it as "BDAV" or "BD-RE
    format" [S14, S15, S16].
- **The Sony "no menu" reply on the ≡ key** most likely means the S3700 took the key as its POP UP/MENU request and
  found no pop-up IG on the disc [inference; see the pop-up section]. If so, **a pop-up IG would probably fix the
  Fire TV case directly** and is the better-documented route on every player and console.
- **Bottom line (always-on):** the design is plausible, and it is the only option that works with an arrows/OK/Back-only remote.
  Its reach cannot be established from public sources. A small test disc on the target Sony BDP-S3700, a PS4/PS5, an
  Xbox, and VLC is the only way to know.

## The design against the spec and libbluray

| Topic | Finding | Source |
|---|---|---|
| AO vs Pop-Up | AO menu is shown and hidden by clip playback; Pop-Up by user operation. | S1 |
| Only one IG at a time | A pop-up cannot sit over an AO menu. Putting a top-menu AO IG file into a movie playlist left it stuck on screen and disabled the pop-up, audio and subtitle remote keys (one user, player not named). | S8, S9 |
| user_time_out_duration | In AO, the timeout returns to the "1st Page Only" state, not to "no menu". libbluray arms the timer in AO only when `PSR_MENU_PAGE_ID != 0`. | S1, S5 |
| selection_time_out_pts | At this time the selected (or `default_activated`) button is auto-activated, which limits the selection window. libbluray logs it as "not implemented". **Leave it at 0.** | S1, S5 |
| composition_time_out_pts | Marks the end of the epoch. Not implemented in libbluray. | S1, S5 |
| default_selected_button_id_ref | A valid id selects that button statically. The "dynamic" sentinel means the player uses PSR10 (the last selected button). libbluray order: page default, then PSR10, then the first valid button. | S1, S5 |
| Key input gate (libbluray) | `_user_input` returns early if the menu is not open or `!ig_drawn`. `ig_drawn` is set only when a button object is actually drawn. **A page with no objects receives no keys.** | S5 |
| auto_action_flag (libbluray) | Handled at render time: selecting an auto-action button activates it. A page-0 to page-1 jump via an auto-action button is feasible there. | S5 |
| Seek, chapter skip, resume | Graphics are rebuilt from Epoch Start or Acquisition Point display sets. Graphics display reliably only once one is reached. Put an Acquisition Point at every chapter point and at short intervals. Scenarist exposes an "Acquisition Point Interval". | S1, S10 |
| Seamless PlayItems | One doom9 report: players are "required not to reload/renew the IG plane if already preloaded", and seamless loops across many PlayItems work. | S10 |
| HDMV event limits | HDMV IG does not listen for events. Highlight state changes only on page open or close and on new ICS data. | S9 |

## Per-player tables

Legend: Y = documented, N = documented not supported, ? = no source found.

### Standalone players

| Player | BD-R (BDMV) playback | Top Menu during playback | Pop-up during playback | Arrows/OK to IG during playback | AO IG known issues |
|---|---|---|---|---|---|
| Sony BDP-S3700 (and BX370/S1700 family) | Y: BD-R Ver.1.1-1.3 including LTH, BD-RE Ver.2.1. "BD-Rs recorded on a PC cannot be played if postscripts are recordable", so the disc must be closed [S17] | TOP MENU key, or OPTIONS, then [Top Menu] [S17] | POP UP/MENU key, or OPTIONS, then [Popup Menu] [S17] | ? Sony TVs say CEC passes Up/Down/Left/Right for player menu operation [S19]. Fire TV CEC: arrows/select reported to work, **anecdotal** [S20] | ? none found |
| LG (BP350 etc.) | Manual: BD-R/RE "recorded in BDAV format" or data files; BDMV not named **[unverified for BDMV]** [S14] | Remote key | Remote key | ? | ? |
| Samsung (BD-J5700 etc.) | Manual: BD-RE/-R "recorded in BD-RE format" **[BDMV unverified]** [S16] | Remote key (Disc Menu/Title) [S21] | Remote POPUP key [S21] | ? | ? |
| Panasonic (DMP-BD84 etc.) | Y: BD-R/BD-R DL "BDAV, BDMV" [S15] | Remote key | Remote key | ? | ? |
| Pioneer, Oppo/Magnetar clones | ? No manual checked. Oppo/clone CEC menus are documented [S22] | Remote key | Remote key | ? | ? |

### Consoles

| Console | BD-R (BDMV) playback | Top Menu during playback | Pop-up during playback | Arrows/OK to IG during playback | AO IG known issues |
|---|---|---|---|---|---|
| PS3 | Officially BD-R/BD-RE (not BD-RE 1.0) [S6]. Many user reports of burned BD-R not playing; LTH media, burner and software suspected **(anecdotal)** [S7] | Triangle opens the control panel, then "Top Menu" [S3] | Triangle, then "Pop-Up Menu" [S3] | ? The control panel has Up/Down/Left/Right/Enter entries [S3]. Direct-key routing to the disc is not documented | ? |
| PS4 | Y: BD-R/RE (BDAV, BDMV). Not supported: BD-RE 1.0, BD-R/RE XL. One-time online activation [S2b, S4] | OPTIONS, then "Top Menu" ("Display the top menu") [S2] | OPTIONS, then "Pop-Up Menu" [S2] | X is documented as **Pause/Play**; direction keys are documented only inside the control panel [S2]. **Risk:** OK/X may pause instead of activating | ? |
| PS5 | Y: same list as PS4 [S4] | OPTIONS opens the playback bar; no official BD-menu doc found **[unverified]** [S23] | Same **[unverified]** | ? | ? |
| Xbox One / One S / X | BD-R/BD-RE added by the Blu-ray app update (Nov 2016). Earlier: "only supports mastered Blu-ray discs" [S12, S13] | Via the on-screen playback bar ("...") **[secondary source]** [S11] | Controller Menu button opens the disc pop-up menu. Media Remote Menu does nothing [S11] | ? | ? |
| Xbox Series X | ? Nothing official found on BD-R; Microsoft lists only DVD/BD/UHD movie discs [S24] **[unverified]** | Same app as Xbox One **[unverified]** | Same **[unverified]** | ? | ? |

### Software

| Player | BD-R / folder | Top Menu | Pop-up | Arrows/OK to IG | AO IG known issues |
|---|---|---|---|---|---|
| VLC (libbluray) | Y (folder/disc) | Menu commands | Menu commands | Yes, if the IG page has a drawn object [S5] | **Invisible idle page with no object gets no keys** [S5]. HDMV menu reliability varies by disc **(anecdotal)** [S25] |
| Kodi (libbluray) | Y | Y | Y | Same as VLC [S5] | Same. Menu mode is optional, with a "simplified menu" fallback that bypasses disc menus [S26] |
| PowerDVD | Y | Menu button, then "Select Menu" [S27] | Same | ? | ? |

## Pop-up IG reachability compared with the always-on design (added after the BDP-S3700 observation)

### What the Sony "no menu" screen most likely means

Observed by the project: on the BDP-S3700, the Fire TV remote's ≡ key over CEC produces a Sony "no menu" screen
during the film. The disc has an unmasked Top Menu and no pop-up IG.

- **The S3700 has two separate menu keys.** Its manual lists TOP MENU ("Opens or closes the BD's or DVD's Top
  Menu") and POP UP/MENU ("Opens or closes the BD-ROM's Pop-up Menu, or the DVD's menu"). Its OPTIONS menu also has
  separate [Top Menu] and [Menu]/[Popup Menu] entries [S17].
- **The ≡ key probably arrives as CEC Root Menu.** In Android's HDMI-CEC framework, KEYCODE_MENU maps to CEC
  User Control "Root Menu" (0x09). The dedicated top-menu key maps to "Media Top Menu" (0x10) and the context-menu key
  to "Media Context-sensitive Menu" (0x11) [S29]. Fire OS is Android-based, so ≡ probably goes out as Root Menu
  **[inference: Amazon does not document its CEC key map]**. Generic CEC docs describe Root Menu as the device's
  "menu" key [S22].
- **Most likely explanation [inference, not documented by Sony]:** the S3700 treats Root Menu as its POP UP/MENU key
  (the "DVD menu" key). On a BD with no pop-up IG, it answers with its "no menu" notice. If ≡ were mapped to Top
  Menu, it would have opened our unmasked Top Menu.
- **No Sony source documents the exact message.** Sony's error-message pages, which list "Operation Prohibited by
  Disc" for functions a disc does not support, could not be fetched (HTTP 403) and are known only from search
  excerpts [S30].
- **The S3700 manual lists only three Control for HDMI features:** One-Touch Play, System Power-Off and Language
  Follow. Remote pass-through is not documented, so which CEC keys it accepts can only be found by testing [S17].
- **Test to confirm:** author a test disc with a pop-up IG. If ≡ then opens it, the mapping is confirmed.

### Pop-up IG reachability per player

| Player or console | How a pop-up IG is opened during playback | Reachable with arrows/OK/Back + ≡ only? | Source |
|---|---|---|---|
| Sony BDP-S3700 (own remote) | POP UP/MENU key, or OPTIONS, then [Popup Menu] | Yes if ≡ arrives as the pop-up key (likely, per the observation above) | S17 |
| Sony BDP-S3700 via Fire TV CEC | ≡ produced the "no menu" reply, consistent with a pop-up request | **Likely yes** **[to confirm on hardware]** | observation, S29 |
| Samsung | Remote POPUP (or TOOLS) key | ? via CEC | S21 |
| LG, Panasonic, Pioneer, Oppo/clones | Remote POP-UP/MENU key | ? via CEC | S22 (Oppo CEC section), manuals not checked in detail |
| PS3 | Triangle, then control panel "Pop-Up Menu" (BD-ROM) | Yes, with a DualShock or BD remote | S3 |
| PS4 | OPTIONS, then "Pop-Up Menu" | Yes, with the controller | S2 |
| PS5 | OPTIONS, then playback bar **[menu entry unverified]** | Probably | S23 |
| Xbox One / Series X Blu-ray app | Controller **Menu** button opens the disc pop-up ("not all discs support it"). Media Remote Menu does nothing. | Yes, with the controller | S11 |
| VLC | Pop-up menu toggle; the Menu key was proposed as its binding in 2015 **[current binding unverified]**. libbluray only toggles pop-up when the page's ui_model is Pop-Up. | Keyboard or mouse | S5, S31 |
| Kodi | Uses libbluray; menu key mapping **[unverified]** | Varies | S5, S26 |
| PowerDVD | Menu button, then "Select Menu" | Mouse or keyboard | S27 |

### Comparison

| | Pop-up IG (Menu/≡ key opens it) | Always-on IG ("OK: Menu" button) |
|---|---|---|
| Standard user model | Yes. Nearly every commercial BD uses pop-up menus; every player and console has a documented pop-up control. | Standard in the spec, but rarely used during a feature. No compatibility evidence found. |
| Fire TV ≡ on the S3700 | Likely works: the key already reaches the player as a pop-up request **[confirm]** | Does not need ≡; needs arrows and OK passed over CEC **[untested]** |
| Arrows/OK-only remotes | Not reachable unless the remote has a key that maps to pop-up | Reachable, if arrows and OK reach the IG during playback |
| Consoles | Documented: PS3/PS4 control panel, Xbox controller Menu button | Undocumented. PS4 X is Pause/Play. |
| libbluray (VLC/Kodi) | Toggled by the pop-up action | Works only if the idle page draws an object |
| Visual intrusion | None until opened | Hidden idle button. "OK: Menu" appears on any arrow press. |
| Combine both? | Not at once. Only one IG stream can be active, so a PlayItem's IG is either pop-up or always-on [S9]. | |
| Implementation | A pop-up IG with one "Main menu" button (plus Back to close) in every film title. Same remux and acquisition-point costs. | As described above, plus the two-page/timeout logic |

**Recommendation from the evidence:** a pop-up IG is the more standard and better documented route. Given the S3700
behaviour, it would probably fix the reported Fire TV case directly. It also gives console and Xbox users their usual
Menu/OPTIONS path. The always-on design is only worth it for remotes that have no key mapped to pop-up. A small test
disc with a pop-up IG on the S3700 + Fire TV should come first.

## Risks for the proposed design

1. **Invisible idle button.** In libbluray players (and possibly some hardware players), no drawn object means no key
   input [S5]. Mitigation: give the idle button a 1-object, fully transparent bitmap. Test on hardware.
2. **The hiding mechanism.** `user_time_out_duration` only returns AO menus to page 0 [S1, S5]. Put "OK: Menu" on
   page 1 and enter it from page 0 via an auto-action button with SetButtonPage. Never use `selection_time_out_pts`:
   it would auto-activate the jump to the menu [S1].
3. **Key routing on consoles.** PS4 documents X as Pause/Play during playback [S2]. Whether arrows reach the AO IG is
   undocumented on all consoles. Viewers with consoles already have OPTIONS > Top Menu (PS3/PS4) [S2, S3].
4. **Acquisition after seek, chapter skip or resume.** The button is unusable until the next Epoch Start or
   Acquisition Point display set [S1]. Place them at every chapter mark and every few seconds, which costs bitrate.
5. **Remote-key side effects.** Some users report AO IG in a movie playlist disabling the pop-up, audio and subtitle
   remote keys [S8]. Check page UO masks so audio and subtitle switching stay allowed.
6. **Arrow keys taken over.** With the IG active, arrow keys go to the disc. Some players use Left/Right for
   skip/scan during playback **[unverified]**.
7. **No confirmation anywhere** that this exact pattern has shipped on commercial discs. Commercial in-movie features
   (Warner IME, PiP) were mostly BD-J and pop-up based [S28] **[unverified for HDMV AO]**.
8. **Remuxing every title** with an IG stream changes the verified production image. Full nav, timing and libbluray
   regression testing is required.
9. **Fire TV to BDP-S3700 path.** It is unknown whether the Fire TV remote's OK reaches the player as CEC "Select"
   during playback. CEC behaviour differs by brand [S19, S20, S22]. This is the first thing to test.

## Sources

- S1: US 8,490,017 B2 (Panasonic, BD IG stream: user_interface_model, timeouts, default buttons, Epoch Start/Acquisition Point DS) https://patents.google.com/patent/US8490017B2/en ; see also US 7,634,739 https://image-ppubs.uspto.gov/dirsearch-public/print/downloadPdf/7634739
- S2: PS4 user's guide, Basic functions for disc playback https://manuals.playstation.net/document/en/ps4/videos/operation.html
- S2b: PS4 user's guide, Supported disc formats https://manuals.playstation.net/document/en/ps4/videos/videodisc.html
- S3: PS3 user's guide (community mirror), Using the control panel https://ps3-pro.github.io/Guides/manuals/en/ps3/current/video/panel.html
- S4: PlayStation support, Play video and music from discs (PS5/PS4) https://playstation.com/support/hardware/play-video-music-discs-usb-drives
- S5: libbluray graphics_controller.c (xbmc mirror of VideoLAN libbluray) https://raw.githubusercontent.com/xbmc/libbluray/master/src/libbluray/decoders/graphics_controller.c ; upstream https://code.videolan.org/videolan/libbluray
- S6: PlayStation JP, PS3 playable discs https://www.playstation.com/ja-jp/support/hardware/ps3-discs-support/
- S7: Burned BD-R on PS3 reports (anecdotal): https://forum.imgburn.com/topic/14493-first-bd-r-burn-not-working-on-ps3/ ; https://forum.imgburn.com/topic/7787-imgburned-bd-not-working-on-ps3 ; https://dvinfo.net/forum/wedding-event-videography-techniques/519190-bd-r-playback-ps3.html ; https://community.sony.com.mk/t5/pcs-accessories/blu-ray-bd-r-bdmv-formatted-discs-don-t-seem-to-play-in-my-ps3/m-p/6017
- S8: doom9, "convert always-on menu into pop-up menu after authoring?" https://forum.doom9.org/showthread.php?t=181438
- S9: doom9, Scenarist BD highlighting chapter on always-on menu https://forum.doom9.org/archive/index.php/t-164553.html
- S10: doom9, Scenarist BD menu delayed on (acquisition point interval, IG across PlayItems) https://forum.doom9.org/archive/index.php/t-153852.html
- S11: Windows Central, How to watch Blu-rays on Xbox One (Menu button = pop-up) https://www.windowscentral.com/how-get-started-blu-ray-xbox-one ; Media Remote review https://www.windowscentral.com/xbox-one-media-remote-review (article bodies not retrievable; content via search excerpts)
- S12: Windows Central, Xbox One consoles getting BD-R/BD-RE support https://www.windowscentral.com/xbox-one-s-getting-support-re-writable-blu-ray-discs ; GameSpot https://www.gamespot.com/articles/xbox-one-s-update-adds-new-blu-ray-functionality/1100-6445048/
- S13: Neowin, Xbox One can play DVD-Rs but not recordable Blu-ray (pre-2016) https://www.neowin.net/news/xbox-one-can-play-dvd-rs-but-not-recordable-blu-ray-discs/
- S14: LG BP350 owner's manual https://www.fullcompass.com/common/files/37012-BP350OwnersManual.pdf
- S15: Panasonic DMP-BD84 specs https://help.na.panasonic.com/answers/features-and-specifications-blu-ray-model-dmp-bd84 ; https://www.panasonic.com/uk/consumer/home-entertainment/blu-ray-and-dvd/dmp-bd84eb.specs.html
- S16: Samsung BD-J5700 manual https://www.manualowl.com/m/Samsung/BD-J5700/Manual/448663?page=20
- S17: Sony BDP-S3700/BX370/S1700 operating instructions https://forestriverinc.com/files/Component-Manuals/Audio%20Visual%20-%20Multimedia/Sony%20-%20DVD%20Player%20Model%20BDPS3700,%20BDP-BX370,%20BDP-S1700%20Operating%20Instructions.pdf ; https://www.manualowl.com/m/Sony/BDP-BX370/Manual/473842?page=2
- S18: Sony BD remote key descriptions (TOP MENU / POP UP/MENU) https://helpguide.sony.net/gbmig/ADL31001/egb/3a-BD/rcupper_aep_3abd.html ; https://manualslib.com/manual/557481/Sony-Cech-Zrc1e.html?page=3
- S19: Sony TV help, CEC overview https://helpguide.sony.net/tv/ggar1/v1/en-142/04-07_01.html ; Sony community, CEC remote buttons issue https://community.sony.bg/t5/android-tv/kd-43x8305-amp-bdp-s6700-hdmi-cec-remote-buttons-issue/td-p/2334885
- S20: Kodi wiki, FireTV hardware (CEC keys reported, anecdotal) https://kodi.wiki/view/FireTV_Hardware
- S21: Samsung, How to use the Disc Menu, Popup and Title menu https://www.samsung.com/sg/support/tv-audio-video/how-to-use-the-disc-menu-popup-and-title-menu-when-watching-a-movie
- S22: Oppo BDP-103EU manual (CEC) https://www.manualslib.com/manual/758277/Oppo-Bdp-103eu.html?page=77 ; Toshiba TV CEC Root/Contents/Top Menu https://www.manualslib.com/manual/421188/Toshiba-39l22u.html?page=105
- S23: SlashGear, PS5 disc features (OPTIONS during playback) https://www.slashgear.com/1139655/the-ps5-features-you-need-to-know-about-if-you-use-discs-or-dvds
- S24: GamesRadar, Xbox Series X discs https://www.gamesradar.com/does-xbox-series-x-play-blu-ray/
- S25: VideoLAN forum, Blu-ray menus failed https://forum.videolan.org/viewtopic.php?p=547860
- S26: BetaNews, Kodi Blu-ray playback https://betanews.com/2025/04/14/kodi-is-finally-fixing-its-blu-ray-playback-nightmare
- S27: CyberLink PowerDVD 22 help, BD playback menu https://www.cyberlink.com/stat/help/powerdvd/22/pc-mode/enu/06_05_02_bd_playback_menu.html
- S29: AOSP HdmiCecKeycode.java (Android key to CEC user-control mapping) https://android.googlesource.com/platform/frameworks/base/+/refs/heads/main/services/core/java/com/android/server/hdmi/HdmiCecKeycode.java
- S30: Sony support, error codes or messages when playing DVD/Blu-ray (HTTP 403 to fetch; search excerpts only) https://www.sony.ca/en/electronics/support/articles/00132795 ; https://www.sony.ca/en/electronics/support/articles/00017948
- S31: vlc-devel, "Add hotkey and input event for BluRay pop-up menu" (2015) https://mailman.videolan.org/pipermail/vlc-devel/2015-August/104136.html
- S28: Sound & Vision, Blu-ray Disc interactivity https://www.soundandvision.com/content/blu-ray-disc-interactivity-and-you ; Microsoft (ptorr) on IME/PiP https://learn.microsoft.com/en-us/archive/blogs/ptorr/adding-picture-in-picture-to-an-hd-dvd-title
