# Disc plan windows: Preview, Check, Budget and Build

A disc plan (`disc-plan.json`) describes the finished disc: its titles, chapters and menus. Open one with
**Open Plan** (Ctrl+O) or by typing its path in the keyword bar; it becomes the current plan, and the four buttons of
the **Disc** toolbar group open the windows below for it. None of these windows changes the plan file.

## Preview (F5)

A remote-control simulator: it runs the same navigation the disc builder compiles, so what you see is what a player
does.

- **Left:** the TV screen. The menu is drawn at 16:9 from the plan's background picture (`bg/<menu id>.png`) and every
  visible button in its normal, selected or activated look, at its position on the 1920x1080 menu. While a title plays,
  a dark card says *Playing title N: label, chapter C, audio A, subtitles S*; when the in-film menu button is selected,
  its "OK: Menu" hint is drawn where the disc shows it. The line above the screen says where you are.
- **Right:** the remote: Up, Down, Left, Right, OK, Top Menu, Pop-up and Back, plus **End title** (the playing title
  reaches its end) and **Loop menu clip** (a moving menu reaches the end of its clip and starts again). Below it,
  **Registers** shows the navigation registers (audio and subtitle choice, return menu and button, play all, resume
  page) and the player's stream, title, button and page registers.
- **What happened:** every key and what it did, newest at the bottom. When a key does nothing, the log says why
  (for example "Button 2 (Extra) has no Up neighbor", or that HDMV discs never receive the Back key).
- **Keyboard** (click the window first): arrow keys, **Enter** = OK, **Escape** = Back, **Home** = Top Menu.
- **Mouse:** clicking a menu button selects and activates it, like a player's pointer. Labels and indicators are not
  clickable.
- **Restart** inserts the disc again; **Reload plan** reads the plan file again after you change it.

A button whose image is missing is drawn as a red outline with its name, and the log reports the missing file once.
A plan that cannot be read or does not compile shows the reason instead of the preview.

## Check

Runs every plan rule (menus, pages, buttons, neighbors, actions, images, media files, the in-film menu) and lists the
issues: **ERROR** in red (the disc does not build or does not work as designed) and **WARNING** in amber (probably a
design mistake), each with its menu, page and button and a sentence saying what is wrong. The line at the top counts
them. **Check again** reads the plan again.

## Budget

How much of the disc the plan uses, in decimal gigabytes (as discs count them).

- **Clips folder:** the tsMuxeR outputs (`<clip>_bd/BDMV/STREAM`). The window looks for a folder called `clips`, or a
  folder holding the first title's clip, next to the plan and up to two folders above it; if it finds none it asks.
  **Choose...** picks another one. The folder is remembered for the plan.
- **Built disc (optional):** a built disc folder to measure; its size then replaces the estimate. **Clear** goes back to
  the estimate.
- The window lists every title and menu with its size (measured, estimated from the menu's video and audio, or
  unknown), the totals and the reserve, and a **capacity bar**: the used bytes are green within the usable budget,
  amber in the 3 % safety margin and red past the capacity; the black line marks the end of the usable budget. An
  over-budget disc gets a red warning. Missing clips and unsized menus are listed under **Problems**.

## Build

Writes the disc folder from the plan and adds the in-film menu to the title clips. Both run in the background with a
live log; the rest of the editor stays usable.

- **Clips folder:** the original tsMuxeR outputs (read only).
- **In-film menu clips:** where **Inject in-film menu** writes copies of the title clips with the always-on in-film
  menu. **Cancel** stops the injection after the title being processed.
- **Disc folder:** where **Build disc** writes BDMV and CERTIFICATE. A plan with an in-film menu is built from the
  in-film menu clips, otherwise from the clips folder. A disc build cannot be stopped part way.

Your source media are protected: an output folder under one of the configured read-only media roots
(`MediaRoots:ReadOnly`) is refused, and so is an output folder that is, is inside, or contains the clips folder or the
plan's folder. When an output folder is not empty you are asked before it is replaced; the disc builder also refuses a
disc folder that holds anything but a previous disc. When the studio settings are not loaded, the window says that the
read-only roots are unknown.
