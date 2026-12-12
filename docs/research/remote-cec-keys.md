# Remote keys over HDMI-CEC: what reaches a Blu-ray player, and what it means for our HDMV disc

Date: 2026-12-04. Scope: our HDMV (IG) BD-R played on a Sony BDP-S3700 (or a similar player) when the viewer uses
a TV or streaming remote whose keys reach the player only through HDMI-CEC `<User Control Pressed>` (opcode 0x44).
Companion to [return-to-menu-design-options.md](return-to-menu-design-options.md) and ADR-0004.

Confidence tags: **[H]** primary source (spec reproduction, source code, maker manual or support page).
**[M]** maker page that is generic or of unknown model/year, or several consistent secondary sources.
**[A]** anecdotal (forum, one user's report). **[U]** unverified: our inference, or nothing found.
Source numbers [Sn] refer to the list at the end.

## 1. Summary

1. **CEC does have disc-menu keys.** `0x10` Media Top Menu and `0x11` Media Context-Sensitive Menu (in
   practice Pop-up/Disc Menu) exist, next to `0x09` (Device) Root Menu, `0x0A` Setup Menu, `0x0B` Contents
   Menu, `0x0C` Favorite Menu and `0x0D` Exit/Back [S1][S2][S3] [H]. libCEC calls 0x10/0x11 `TOP_MENU` /
   `DVD_MENU`; Linux and Android call them `MEDIA_TOP_MENU` / `MEDIA_CONTEXT_SENSITIVE_MENU`. Which HDMI/CEC
   version added 0x10/0x11, and the rename of 0x0D from "Exit" to "Back", could not be confirmed from a
   primary source. The HDMI spec is paywalled. Treat any 1.4 or 2.0 attribution as [U].
2. **Almost no consumer remote sends 0x10 or 0x11 from a physical key.** The keys that reliably reach a
   player through a TV are the arrows, Select/OK, Back/Exit (0x0D) and the transport keys [S4][S8][S9] [H/M].
   The disc-menu functions are reachable only through **on-screen TV menus**, and only on some brands:
   Sony Bravia Sync Menu / Action Menu, Samsung Anynet+ device menu (older models), Panasonic VIERA Link
   menu, and old Samsung remotes with real DISC MENU / TITLE MENU keys [S6][S7][S10][S11][S15] [M].
   No source shows a Fire TV, Roku, Google TV, Vizio or TCL remote sending Top Menu (0x10) to an HDMI device
   [U]. The one exception found is a Pop-up-equivalent: Fire TV smart-TV ≡ via Root Menu, see point 3.
3. **Fire TV / Fire TV smart TVs:** on Android-based TVs the framework maps `KEYCODE_MENU` (the "≡" key) to
   CEC `0x09` Root Menu, not to Top Menu. `KEYCODE_BACK` maps to `0x0D` [S3] [H]. A later hardware test
   shows ≡ *is* forwarded: the BDP-S3700 answers with its "no menu" screen on our test disc, which has a Top Menu but
   no pop-up. Root Menu is the DVD "MENU" key, and Sony merges that key with BD POP UP. So ≡ most likely runs
   Sony's **POP UP/MENU** function, and **an HDMV pop-up IG would probably open from ≡** [M]. Test it on hardware
   first. See §5a.
4. **For an HDMV disc, the only in-film controls that every CEC path delivers are arrows + OK** (and the
   transport keys). A disc design that needs Top Menu or Pop-up is reachable only from the player's own
   remote, an IR universal remote, Sony's phone app, or a handful of TV on-screen menus. **ADR-0004's
   always-on IG button revealed by an arrow and activated with OK is the design reachable by the widest set of
   remotes.** It also matches the conclusion in return-to-menu-design-options.md. A pop-up IG in the films
   is a probable second path for Fire TV ≡ users on Sony players (test it first).

## 2. CEC `<User Control Pressed>` codes relevant to disc playback

| Code | libCEC name [S1] | Linux `CEC_OP_UI_CMD_` [S2] | Android `HdmiCecKeycode` / mapped Android key [S3] | Meaning for a BD player |
|---|---|---|---|---|
| 0x00 | SELECT | SELECT | SELECT ← `DPAD_CENTER` | OK / Enter. **HDMV IG sees it.** |
| 0x01-0x04 | UP/DOWN/LEFT/RIGHT | same | ← `DPAD_*` | Arrows. **HDMV IG sees them.** |
| 0x09 | ROOT_MENU | DEVICE_ROOT_MENU | ROOT_MENU ← `MENU` **and** `HOME` | Device's own root/home menu [U for Sony] |
| 0x0A | SETUP_MENU | DEVICE_SETUP_MENU | ← `SETTINGS` | Player setup |
| 0x0B | CONTENTS_MENU | CONTENTS_MENU | ← `TV_CONTENTS_MENU` | Content list / "Title List" [U] |
| 0x0C | FAVORITE_MENU | FAVORITE_MENU | (none) | n/a |
| 0x0D | EXIT | BACK | EXIT ← `BACK` | Return/Back. **Not a UO, so an HDMV disc never sees it** (hdmv-navigation.md §4) |
| 0x10 | TOP_MENU | MEDIA_TOP_MENU | ← `MEDIA_TOP_MENU` | **Disc Top Menu** |
| 0x11 | DVD_MENU | MEDIA_CONTEXT_SENSITIVE_MENU | ← `TV_MEDIA_CONTEXT_MENU` | **Disc Pop-up / Disc Menu** |
| 0x44-0x4C | PLAY, STOP, PAUSE, REWIND, FAST_FORWARD, EJECT, FORWARD, BACKWARD | same | ← media keys | Transport keys (NEXT → 0x4B, PREVIOUS → 0x4C) |
| 0x71-0x74 | F1_BLUE, F2_RED, F3_GREEN, F4_YELLOW | same | ← `PROG_*` | Colour keys (HDMV can bind them; few TV remotes still have them) |
| 0x91 | AN_RETURN ("return (Samsung)") | (none) | (none) | Samsung vendor-specific Return [S1] |

Notes: the codes are [H] (three independent implementations agree). Android maps **both Home and Menu to
Root Menu (0x09)**, and Home is normally not forwarded [S3] [H]. The Linux kernel's `rc-cec` keymap maps
0x10 → `KEY_MEDIA_TOP_MENU` and 0x11 → `KEY_CONTEXT_MENU` and cites "Table 27: User Control Codes" of the CEC
supplement [S12] [H].

## 3. Remotes and TVs vs. keys that reach a BD player

Columns: (a) keys that reach a connected Blu-ray player over CEC; (b) whether the TV offers Top Menu / Disc
Menu / Pop-up / Title Menu anywhere; (c) whether arrows and OK reach the player during playback.

| Remote / TV (CEC brand name) | (a) Keys delivered to the player | (b) Top Menu / Pop-up reachable? How | (c) Arrows + OK during playback | Confidence |
|---|---|---|---|---|
| **Amazon Fire TV smart TVs / Fire TV Edition** (Toshiba, Insignia, Pioneer, Panasonic Fire TV; CEC under Settings > Display & Sounds / HDMI CEC) | Android mapping: arrows, Select, Back → 0x0D, play/pause/FF/RW. ≡ Menu → 0x09 Root Menu [S3]. Amazon documents Back/Menu/Select/media keycodes but nothing about HDMI inputs [S4]. Producer's test: ≡ is forwarded and the Sony shows "no menu" | **No Top Menu key, but ≡ most likely reaches Sony POP UP/MENU (§5a)**, so a disc pop-up IG would probably open. No Amazon documentation found for a device-menu panel. Long-press Home opens Fire TV Quick Settings [S13] | Yes on our BDP-S3700 test (ADR-0004) [H for one setup] | Codes [H]; ≡ = 0x09 [M]; pop-up opening [M, needs test] |
| **Fire TV Stick / Cube remote** (stick plugged into the TV) | Keys go to the stick over Bluetooth. Over CEC the stick sends only power, volume and input switching to the TV/AVR, never to another HDMI source [S14] [M] | No | **No.** It cannot drive a Blu-ray player at all | [M] |
| **Sony Bravia (Bravia Sync; Android/Google TV models)** | Arrows, OK, play keys by default. *Device Control Keys* setting: Normal = navigation; **Menu Keys = adds HOME and OPTIONS**; Tuning Keys = CH/digits [S5][S9] [H]. Key passing is off while TalkBack is on [S8] [H] | **Partly.** Sync Menu > Device Control "displays the menu, options and title list of the connected device" [S6] [H]. Older Bravia remotes have dedicated BD/DVD TOP MENU and BD/DVD MENU keys [S7] [H]. One forum reply says Android Bravia's Action Menu has a "Menu" section with commands for the BDP, "including the content menu", while TITLE LIST did not return a BDP-S6700 to the top menu [S16] [A] | Yes [S9] [H] | Mixed |
| **Samsung (Anynet+)**, older remotes (to about 2015) | Remote keys pass through. A Samsung BD player manual lists DISC MENU, POPUP MENU, TITLE MENU among the TV-remote keys that work over Anynet+ [S10] [M] | **Yes.** Physical keys on older remotes [S10], plus the Anynet+/Tools device menu: "Menu" (device/disc menu), "Title Menu", "Tools" (playback menu), "some devices may not support" [S11] [H] | Yes [M] | [M/H] |
| **Samsung (Anynet+)**, Smart Remote / One Remote / SolarCell (2016+) | Arrows, Select, Return, Play/Pause. Smart Remote Back sends Back on click and Exit on long press [S17]. Return long press "terminates the running function" [S18] [H] | **Not found.** The 123/colour key shows a number strip and colour keys [S17][S18]. 2024 e-manual says only that you "can access the connected device's menu" with the TV remote, with no key list [S19] [M]. One user could not reach a disc's scene-selection menu with a Smart Remote, no answer posted [S20] [A] | Yes [M] | [M]; Top Menu [U] |
| **LG (SIMPLINK, Magic Remote)** | SIMPLINK lets the TV remote "control and use" HDMI devices. No per-key list found [S21] [M]. Magic Remote IR "Universal Control" handles "basic functions such as power, channel, and volume", and LG says "complex menu navigation" may need the device's own remote [S22] [H] | **Not found.** 2021+ "More Functions/More Actions" key opens number pad and colour keys [S23] [M]. Old (2008) SIMPLINK menu had disc play controls [S24] [M] | Probably [U] | [M]/[U] |
| **Vizio** | Manual lists only "Power on/off, Volume, Mute" for CEC control [S25] [H, one model] | No | Not documented [U] | [H]/[U] |
| **Roku TV** (TCL, Hisense, Sharp, etc. on Roku OS) | Roku documents CEC only for 1-Touch Play, power and volume [S14][S26] [H]. Roku expert: Roku *players* cannot control other devices' functions [S26] [A]. Roku TV key passing to an HDMI source: no documentation found | No (no such key; the `*` key opens TV options [S13]) | [U] | [U] |
| **Google TV / Android TV** (TCL, Hisense, Sony, Philips Google TV) | Android CEC mapping above [S3] [H]. TCL: "Control Other Devices (CEC)" under Channels & Inputs > Inputs. TCL says some setups "access device-specific menus" [S27] [M]. Google remote has no Menu/Top Menu key | Only if the TV maker adds a device-menu panel (Sony does, see above). Android has `KEYCODE_MEDIA_TOP_MENU` → 0x10, but no common remote has that key [S3] [U] | Yes in principle [U] | [H] for mapping, [U] for behaviour |
| **TCL (non-Roku, non-Google), Hisense VIDAA** | Only setup paths found (Hisense: Settings > System > HDMI & CEC) [S28] [A] | Not found | [U] | [U] |
| **Philips (EasyLink)** | "RC key forwarding" lets the TV remote control EasyLink devices. Forwarded keys include OPTIONS [S29] [M] | Not found in what was checked | Yes when key forwarding is on [M] | [M] |
| **Panasonic (VIERA Link)** | VIERA Link menu > VIERA Link Control > Player. OPTION shows the operation guide [S15] [M] | **Yes (player side).** Panasonic BD player manuals list Top Menu and Pop-up Menu as operable from the TV remote via VIERA Link [S15] [M] | Yes [M] | [M] |

## 4. What a Sony BDP-S3700 (and similar 2015-2020 Sony players) does with CEC keys

- The BDP-S3700 manual documents only One-Touch Play, System Power-Off and Language Follow under *Control for
  HDMI* (BRAVIA Sync). Its own remote's TOP MENU opens/closes the disc's main menu and POP UP/MENU the pop-up
  menu [S30][S31] [H]. **No Sony document found maps incoming CEC codes (0x09/0x0B/0x10/0x11) to TOP MENU, POP
  UP or OPTIONS.**
- Bravia TVs' "Menu Keys" mode passes HOME and OPTIONS "to select menus of a BD player" [S5] [H]. That
  implies the Sony player accepts a Home (probably 0x09 Root Menu) and an Options code from the TV [U on the
  exact codes].
- One forum report (BDP-S6700 + Bravia KD-43X8305): TV TITLE LIST did not return to the disc's title screen.
  The suggested path was Action Menu > Menu section ("content menu") [S16] [A].
- Our inference [U]: an incoming 0x09 most likely opens the player's Home screen (which stops or suspends the
  disc), and 0x10/0x11 most likely act as TOP MENU / POP UP. Only a cec-client/cec-ctl test on the BDP-S3700
  can settle it, e.g. sending `44:10` (then `45`) from a Pi to logical address 4.

## 5. Practical workarounds viewers use

| Workaround | Reaches Top Menu / Pop-up? | Notes |
|---|---|---|
| The player's own IR remote (Sony RMT-VB201U etc.) | Yes | Always works. Replacement Sony remotes are cheap [U on price] |
| IR universal remote / learning remote with Sony BD codes | Yes | Sony BD IR codes include Top Menu (cmd 44) and Pop Up/Menu (cmd 41) on device 26.226 [S32] [H] |
| LG Magic Remote / Samsung universal-remote IR setup | Partial | Basic functions only per LG [S22]. Samsung: a device set up for universal remote is controlled only by the universal remote, not Anynet+ [S19] [M] |
| Sony "Video & TV SideView" phone app (network remote) | Yes for supported Sony players [U for BDP-S3700] | Remote function kept after the 2017 cuts [S33]. Service ends 30 Mar 2027 [S34] [M] |
| TV on-screen device menus (Sony Sync/Action Menu, old Samsung Anynet+ Tools/Title Menu, Panasonic VIERA Link) | Yes on those brands | See table §3 |
| Fire TV / Alexa voice | Not found | No Alexa or Fire TV voice command found that sends a disc Top Menu [U] |
| Stop, then Play | Depends on the disc | On the BDP-S3700, Stop + Play resumes. Double Stop then Play restarts the disc from First Play / the menu [U]. Our disc's title-end action returns to the menu |

## 5a. The Fire TV "≡" key and the Sony "no menu" screen: would an HDMV pop-up open from it?

**New hardware evidence (hardware test, 2026-12-04):** on the Fire TV remote → TV → CEC → BDP-S3700 chain, ≡
during film playback makes the Sony show its "no menu" screen. The test disc has a working Top Menu (no title
masks Menu Call) and **no pop-up**. So the Sony runs a menu function that the disc cannot satisfy, and that
function is not Top Menu.

**Which CEC code does ≡ send?**
- AOSP (Fire OS is an AOSP fork) maps `KEYCODE_MENU` → **0x09 Root Menu**. `KEYCODE_HOME` also maps to 0x09, but
  Home is "usually not forwarded". `KEYCODE_TV_MEDIA_CONTEXT_MENU` → 0x11 and `KEYCODE_TV_CONTENTS_MENU` →
  0x0B exist, but the Fire TV remote has no keys for them [S3] [H]. The AOSP CEC sender forwards any key with a
  mapping (`isSupportedKeycode`) to the active source through `SendKeyAction` [S35] [H]. Amazon documents ≡ as
  `KEYCODE_MENU` [S4] [H].
- **Best estimate: ≡ → 0x09 Root Menu [M].** It rests on the AOSP mapping plus Amazon's keycode doc. Amazon
  could in principle remap it in Fire OS, and no Amazon document covers CEC key mapping, so treat it as
  unverified until a CEC monitor (`cec-ctl --monitor` or `cec-client`) on the bus confirms it.

**What does a Sony BD player do with 0x09?**
- No Sony document maps CEC codes to player functions [U]. But the DVD convention is that the remote's
  **MENU key is the "Root Menu"** (menu of the current title set). TITLE / "Top Menu" is the separate Title
  Menu, and remotes are required to have a Root Menu key but not a Title key [S36][S37] [H]. Sony merges DVD
  MENU and BD POP UP on one key, **POP UP/MENU** ("opens or closes the pop-up menu of a BD-ROM or DVD disc"),
  separate from TOP MENU [S31] [H]. Toshiba's CEC Player Control menu lists Root Menu, Top Menu and Menu as
  separate commands [S38] [H].
- So a Sony player that receives 0x09 most plausibly runs **POP UP/MENU**. On a BD without a pop-up IG, that
  produces the "no menu" (operation not available) screen, which matches the observation. The alternative
  (Fire OS sending 0x11 directly) leads to the same player function. Either way, **≡ reaches Sony's POP UP/MENU
  function [M: inference consistent with the hardware evidence; not confirmed by Sony documentation].**
- Sony's Home key (passed by Bravia's "Menu Keys" mode [S5]) opens the player's Home screen. On a Sony TV
  that key may be sent as something other than 0x09 [U].

**Would an HDMV pop-up IG menu open from ≡? Probably yes [M].** A pop-up IG (`user_interface_model` = Pop-Up)
opens on the player's PopUp_On user operation, which is exactly what Sony's POP UP/MENU key issues. If ≡ maps to
POP UP/MENU on the BDP-S3700, a pop-up IG in the feature's playlist would toggle open and closed with ≡. Caveats:
(1) the pop-up IG must be muxed into each film's clip and the PopUp_On UO not masked. (2) Other players
may map 0x09 to their Home/Setup screen instead [U]. (3) Confirm on hardware with a small test disc before
relying on it. This is cheap, because the same chain produced the "no menu" screen.

**Menu keys of other remotes (what reaches the player):**

| Remote | Its "menu" key | What it does on an HDMI input | Reaches player as | Confidence |
|---|---|---|---|---|
| Fire TV smart TV remote | ≡ | Forwarded (hardware test) | 0x09 Root Menu (AOSP mapping) → Sony POP UP/MENU | [M] |
| Sony Bravia remote | HOME / OPTIONS (with "Menu Keys" set); dedicated BD/DVD TOP MENU and BD/DVD MENU on older remotes; Sync/Action Menu > Device Control | Forwarded when Device Control Keys = Menu Keys [S5]. BD/DVD MENU "displays the disc menu" [S7] | BD/DVD MENU very likely 0x11 or 0x09 [U]; TOP MENU likely 0x10 [U] | [H] for behaviour, [U] for codes |
| Samsung (old remotes) | DISC MENU, TITLE MENU, POPUP, TOOLS; Anynet+ "Menu"/"Title Menu" items | Forwarded [S10][S11] | Disc menu / title menu functions; codes [U] | [M] |
| Samsung Smart Remote (2016+) | No menu key; 123/colour key gives number strip and colour keys | TV handles it [S17][S18] | Nothing menu-like found | [M] |
| LG Magic Remote | Settings (gear) / "More actions" | Opens TV settings / number pad [S23] | Nothing menu-like found | [M]/[U] |
| Roku TV remote | `*` (options) | Opens the TV's options [S13] | Not forwarded [U] | [M] |
| Google TV remote (TCL, Hisense, Sony Google TV) | No Menu key | n/a | Only via the TV maker's on-screen device panel (Sony) | [M] |
| Android TV remotes with a Menu key (some NVIDIA/Xiaomi/older Sony) | Menu | Forwarded by AOSP if the TV app passes it [S3][S35] | 0x09 Root Menu | [M] |
| Toshiba (non-Fire) CEC Player Control menu | On-screen items Root Menu, Contents Menu, Setup Menu, Top Menu, Menu | Sent to the selected device [S38] | 0x09 / 0x0B / 0x0A / 0x10 / Menu (probably 0x11) [U for the last] | [H] |

## 6. What this means for our HDMV disc

| Disc-side design | Keys it needs | Remotes that can use it |
|---|---|---|
| Top Menu key (Menu Call UO, resume) | 0x10 or the player's TOP MENU | Player remote, IR universal remotes, SideView app, Sony/Samsung-old/Panasonic on-screen device menus. **Not Fire TV, Roku, Vizio, Google TV remotes** [M/U] |
| Pop-up IG (needs Pop-up key) | 0x11, or 0x09 Root Menu on players that map it to POP UP/MENU (Sony, probably) | Same as Top Menu, **plus the Fire TV smart-TV ≡ key on the BDP-S3700 (probable, §5a)** and other Android TV remotes that have a Menu key [M/U] |
| Colour-key bound IG buttons | 0x71-0x74 | Only remotes with colour keys that forward them (some Samsung, Philips, Sony) [U] |
| Back/Return | 0x0D | **None.** HDMV never receives it (hdmv-navigation.md §4) |
| **Always-on IG, revealed by an arrow, activated with OK (ADR-0004)** | Arrows + 0x00 | **Every TV that forwards navigation keys** (Fire TV smart TVs per our test, Sony, Samsung, Philips, Panasonic, probably LG/Google TV) plus every IR remote [M] |
| Title-end action → menu; chapter-skip to end | FF / Next (0x4B) | Nearly every remote [M] |

Recommendation (consistent with ADR-0004): keep Top Menu working, consider **adding a pop-up IG to the film
titles** (after a hardware test confirms ≡ opens it on the BDP-S3700), and make arrows + OK the guaranteed path. Do not rely on Root Menu, Contents Menu, colour keys or Back. Print a
short line in the case insert: "No Top Menu key? Press any arrow, then OK, during the film."

## Sources

- [S1] libCEC `cectypes.h`, `cec_user_control_code`: https://github.com/Pulse-Eight/libcec/blob/master/include/cectypes.h
- [S2] Linux `include/uapi/linux/cec.h` (UI command operands): https://github.com/torvalds/linux/blob/master/include/uapi/linux/cec.h ; header doc: https://kernel.org/doc/html/v5.0/media/uapi/cec/cec-header.html
- [S3] Android AOSP `HdmiCecKeycode.java`: https://android.googlesource.com/platform/frameworks/base/+/refs/heads/main/services/core/java/com/android/server/hdmi/HdmiCecKeycode.java
- [S4] Amazon, Fire TV Remote Input: https://developer.amazon.com/docs/fire-tv/remote-input.html
- [S5] Sony support article 00129772/00130470, BRAVIA Sync "Device Control Keys": https://www.sony.co.in/electronics/support/articles/00129772 ; i-Manual example: https://helpguide.sony.net/gbmig/14HE4241/v1/uen/brsyncrm_uc.html
- [S6] Sony BRAVIA i-Manual, Sync Menu: https://helpguide.sony.net/gbmig/C6921001/v1/eng/syncmenu.html
- [S7] Sony BRAVIA i-Manual, remote buttons (BD/DVD TOP MENU, BD/DVD MENU): https://helpguide.sony.net/gbmig/ADL31001/egb/1a/rcupper_aep_1atd.html
- [S8] Sony support 00269974, key passing and TalkBack: https://www.sony.ca/en/electronics/support/televisions-projectors-lcd-tvs-android-/articles/00269974
- [S9] Sony TV Help Guide, BRAVIA Sync (Blu-ray/DVD control): https://helpguide.sony.net/tv/faep1/v1/en/04-07_02.html
- [S10] Samsung SG, Disc Menu / Popup / Title menu: https://www.samsung.com/sg/support/tv-audio-video/how-to-use-the-disc-menu-popup-and-title-menu-when-watching-a-movie ; Samsung BD-P1500 Anynet+ functions: https://manualslib.fr/manual/498464/Samsung-Bd-P1500.html?page=41
- [S11] Samsung TV manual, Anynet+ device menu (Menu, Tools, Title Menu): https://www.manualslib.com/manual/816924/Samsung-Tv.html?page=166 ; https://www.manualslib.com:443/manual/752124/Samsung-Tv.html?page=172
- [S12] Linux `rc-cec.c` keymap: https://iris.cs.tu-dortmund.de/linux-lockdoc/lockdoc-v5.4.0-2/source/drivers/media/rc/keymaps/rc-cec.c
- [S13] Amazon, Change Picture Settings on Fire TV Smart TV (long-press Home → Quick Settings): https://digprjsurvey.amazon.com/csad/help/node/GMFKJ2NJCQVUL62Z ; Amazon, Navigate the New Fire TV Experience: https://digprjsurvey.amazon.com/csad/help/node/TIqaEli7NUK9mDKvyr
- [S14] AFTVnews remote tips: https://www.aftvnews.com/fire-tv-firestick-cube-remote-button-tips-tricks-secret-hidden-menu-options-to-reboot-restart-diagnose-remap-factory-reset/ ; Roku, TV Off shortcut / CEC: https://support.roku.com/article/360037934914
- [S15] Panasonic DMP-BD605 manual (VIERA Link): https://www.manualsdir.com/manuals/173444/panasonic-dmp-bd605.html?page=29 ; Panasonic TV VIERA Link Functions: https://babycare.manualsonline.com/manuals/mfg/panasonic/thl42e30x.html?p=59
- [S16] Sony Community, "KD-43X8305 & BDP-S6700 HDMI CEC remote buttons issue" (search snippet; page returns 403 to fetch): https://community.sony.bg/t5/android-tv/kd-43x8305-amp-bdp-s6700-hdmi-cec-remote-buttons-issue/td-p/2334885
- [S17] Samsung Developers, Remote Control guide (123 virtual keys; Back/Exit long press): https://developer.samsung.com/smarttv/develop/guides/user-interaction/remote-control.html?device=htv
- [S18] Samsung UA40KU6000 manual, Smart Remote buttons: https://manualslib.com/manual/3102784/Samsung-Ua40ku6000.html?page=4 ; Samsung HK shortcut buttons: https://www.samsung.com/hk_en/support/tv-audio-video/how-to-use-shortcut-buttons-on-the-samsung-smart-remote/
- [S19] Samsung S90D e-manual, Using Anynet+: https://www.manualslib.com/manual/3438176/Samsung-S90d.html?page=36 ; Samsung CA Anynet+: https://www.samsung.com/ca/support/tv-audio-video/anynet-hdmi-cec-on-your-samsung-tv/
- [S20] Samsung Community, "Smart Remote and Blu Ray": https://community.samsung.com/uk/conversations/Audio-Video/Smart-Remote-and-Blu-Ray/eu_287570
- [S21] LG, SIMPLINK help: https://www.lg.com/lk/support/product-help/CT30012353-1435054208255
- [S22] LG UK, Universal Control limits: https://www.lg.com/uk/support/product-support/troubleshoot/help-library/cs-CT00008386-20152048631494/
- [S23] LG Universal Control / screen remote (search snippet): https://lg.com/bd/support/product-help/CT40008206-1429181250728
- [S24] LG 26LG40 manual, SIMPLINK menu: https://www.manualslib.com/manual/1461461/Lg-26lg40.html?page=49
- [S25] Vizio D43-C1 manual, Controlling Other Devices with CEC: https://www.manualslib.com/manual/865636/Vizio-D43-C1.html?page=50
- [S26] Roku Community, limited CEC control: https://community.roku.com/t5/Discussions/Roku-TV-Plus-remote-not-controlling-Ps5/m-p/940677 ; https://community.roku.com/discussions/tv-and-players/controlling-tv-with-roku-remote---probably-obvious-question/868425/replies/868696
- [S27] TCL, Control Other Devices (CEC) for Google TV: https://support.tcl.com/us-googletv-setup-configuration/activating-control-other-devices-cec-for-google-tv ; TCL, What is CEC: https://support.tcl.com/en_US/what-is-cec-and-what-does-it-do
- [S28] Harmony, CEC-enabled devices (Hisense/Insignia menu paths): https://support.myharmony.com/understanding-hdmi-and-cec
- [S29] Philips 65PFL8900 manual, EasyLink RC key forwarding: https://www.manualowl.com/m/Phillips/65PFL8900/Manual/594480?page=36 ; Philips 32PFL7694H: https://www.manualsdir.com/manuals/540285/philips-32pfl7694h-12.html?page=50
- [S30] Sony BDP-S3700 Operating Instructions, HDMI Settings: https://www.manualslib.com/manual/1059217/Sony-Bdp-S3700.html?page=28
- [S31] Sony BDP-S3700/S1700 Operating Instructions (remote: TOP MENU, POP UP/MENU): https://manuals.plus/m/74113ac062657afdc38277fbe0ac9120c65d7a4eca30e5b354e9e46fde29ac3a
- [S32] hifi-remote, Sony Blu-ray IR codes: https://hifi-remote.com/sony/Sony_bluray.htm
- [S33] Sony TV SideView FAQ (remote function retained): https://info.tvsideview.sony.net/en_ww/faq/faq58.html
- [S34] PC Watch, Video & TV SideView end of service 2027-03-30: https://pc.watch.impress.co.jp/docs/news/2043928.html
- [S35] AOSP `HdmiCecLocalDevice.java` (`sendKeyEvent`, `isSupportedKeycode` filter, `SendKeyAction`): https://android.googlesource.com/platform/frameworks/base/+/refs/heads/main/services/core/java/com/android/server/hdmi/HdmiCecLocalDevice.java
- [S36] Microsoft, DVD Basics (Title menu vs. Root menu): https://learn.microsoft.com/en-ie/Windows/Win32/directshow/dvd-basics ; DVD-Video Menus: https://learn.microsoft.com/en-us/previous-versions/windows/embedded/ee494973(v=winembedded.60)
- [S37] dvdauthor(1) man page (root menu / title menu; MENU key goes to the VTS root menu): https://manpages.debian.org/bookworm/dvdauthor/dvdauthor.1.en.html ; VideoHelp thread on remote Root/Title keys: https://forum.videohelp.com/showthread.php?p=965150
- [S38] Toshiba 39L22U manual, CEC Player Control (Root Menu, Contents Menu, Setup Menu, Top Menu, Menu): https://www.manualslib.com/manual/421188/Toshiba-39l22u.html?page=105

Fetch limits: sony.ca, community.sony.*, and manuals.plus returned HTTP 403. Claims from [S8], [S16] and [S31]
rest on search-result snippets, not on full pages.
