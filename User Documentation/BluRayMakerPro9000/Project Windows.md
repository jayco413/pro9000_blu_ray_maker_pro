# Project explorer and menu designer

These windows edit a project stored in the studio database. They do the same things as the `bdmaker project`,
`title`, `chapter`, `asset` and menu commands, and the same rules apply.

## Project explorer

Open it from the Projects window (double-click a project), with the **Titles**, **Chapters**, **Assets** or
**Validate** toolbar buttons, or by typing a project's short name in the keyword bar. Each project has one explorer.
If you ask for it again while it is open, it comes to the front and switches to the section you asked for.

The panel on the left lists the sections. **Menus...** at the bottom opens the menu designer. Each section has its own
buttons along the bottom. A section reloads from the database every time you show it.

- **Overview**: display name, disc title, video system (NTSC/PAL), region-free, disc capacity, safety margin and the
  first-play and top menus. Sizes can be typed in bytes (`25,025,314,816`) or with a unit (`50 GB`, `500 MB`,
  `1 GiB`). Click **Save**.
- **Titles**: every title, with its duration, segments and chapters. To add a title, click **New**, fill in the name,
  kind, number and year, pick the source asset, and type In and Out times (`hh:mm:ss.fff`). Leave Out empty and the
  duration stays unknown until the source is probed. Then click **Add**. **Save changes** stores the name, kind,
  number, year, play-all and notes of the selected title. A title's segments are set when you add it; to change them,
  use `bdmaker`. **Delete** asks first and removes the title with its segments and chapters, but never the source
  files.
- **Chapters**: pick a title, then add, edit or delete its chapters. Leave the number empty to put the new chapter
  after the last one. The numbering, order and duration rules are checked before anything is stored, and their
  warnings are listed. Deleting a chapter renumbers the later ones down by one.
- **Assets**: every media file the project uses, with its kind, size, probe summary and path. **Add file...** records
  the file's path, size and date only. The file is never copied, moved or changed. Its kind is guessed from the file
  extension unless you choose one in *Kind of new files*. You can change the label, rights and notes. **Delete**
  removes the record, never the file. If a title, track or menu still uses the asset, you are told which ones and
  nothing is removed.
- **Validation**: checks the whole project and lists every error (red) and warning (amber).

When a change breaks a rule, nothing is stored and the problems are listed above the section. If someone else saved
the same item after you loaded it, your save is refused and the latest version is loaded. Make your change again.

## Menu designer

Open it with the **Menus** toolbar button or the **Menus...** link in the explorer.

- **Left**: the project's menus and the selected menu's pages, with their name, kind, page number and background.
  **Add menu** creates a menu with one page. **Add page** adds the next page number. **Delete** asks first.
- **Middle**: the page at 1920x1080, scaled to fit the window. If the page's background (or else the menu's) is a
  PNG or JPEG that can be read, it is shown. Otherwise you see a dark grey frame. The dashed lines mark the title-safe
  (90%, blue) and action-safe (93%, amber) areas. Buttons are blue, text is green and images are purple. The page's
  default button is marked *(default)*.
  - Click an element to select it. Drag it to move it. Drag the orange corner to resize it. Both snap to an 8-pixel
    grid; hold **Shift** to place freely.
  - Arrow keys move the selected element 8 pixels at a time, or 1 pixel with **Shift**.
  - **Show navigation** draws each button's Up/Down/Left/Right links as arrows.
- **Right**: the selected element's name, kind, label, position and size, its Up/Down/Left/Right neighbours (buttons
  on the same page), its action as JSON (checked as you type, for example `{"kind":"return_to_menu"}`), and
  *Selected when the page opens*.
- **Bottom**: **Add button**, **Add text**, **Delete element**, **Save** and **Revert** (drops unsaved changes).

Your edits stay on screen until you click **Save**. *Unsaved changes* shows when there are any. Adding or deleting
anything, and switching to another menu or page, saves first. A change that would add a menu error is refused and
its issues are listed under the page. The refused changes stay on screen so you can fix them. If you close the
designer with unsaved changes, it asks before dropping them.
