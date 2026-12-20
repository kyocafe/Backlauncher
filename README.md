# Backlauncher

A lightweight, portable media backlog and launcher for Windows 10/11 with .NET Framework 4.8. Dark theme, soft blue accents, no installation, accounts or API keys required.

## Getting started

Download **Backlauncher-Windows.zip** from [GitHub Releases](https://github.com/kyocafe/Backlauncher/releases/latest), extract it into a writable folder and run **Backlauncher.exe**. The library starts empty. Click **New entry** to open the title search. Use the **Title** field and **Media** selector (initially blank), then choose a result. The entry editor opens with the title, media and cover filled in. Review its status and optional fields before saving. **Add manually…** is available after choosing a media type if a title is missing or search is unavailable. Save, then hover over a cover to **Open** or **Edit** it.

All application data stays beside the executable. Move the whole folder, including `data` and `covers`, to carry your library with you. Backlauncher does not import data from AppData or from development versions.

## Adding an entry

The new-entry search selector displays media types in singular form, without provider names. **Game** combines Steam, Libretro and Wikipedia; **Visual novel** combines Steam and VNDB. Steam results appear first and show a check mark with **Steam integrated**. Choosing one automatically fills its Steam App ID and launch type, while keeping the selected media category. For AniList results, available totals are imported as anime episodes, manga chapters or book volumes; unknown totals remain zero. You can edit these values before saving. Selected covers open the framing dialog in the new entry editor. Search results without a cover can still be used. If a cover download fails, retry or choose **Continue without cover**. Changing the media clears previous results. Canceling the search or editor does not add an entry and cleans up unused downloaded covers. Editing an existing entry opens its editor directly.

## Your library

- Media: Anime, TV series, Manga, Movie, Game, Visual novel, Book and Other. Use Book for light novels.
- Status: In progress, Completed, On hold, Dropped, Planned and Up to date.
- Optional dates, a decimal **Score** from 0 to 10, and notes. Scores display a star before the number. Notes have a small icon beside the title; hover to read the full text.
- Anime, TV series and manga track chapters; books track volumes. Use **+** in either view to increase and save progress immediately; use **Edit** to decrease or correct it. This button is hidden for Planned, Completed and Dropped entries. A total of zero means unknown.
- Movies, games, visual novels and Other hide progress. Movies also hide Start date.
- Selecting Completed fills End date with today. Existing completion dates and manually edited dates are preserved.

The View icons switch between covers and a table. **Entry size** changes cover size in Covers view and scales the whole row in List view. Both sizes are remembered independently. The table fills the available window width; columns can be resized and reordered.

The cover gallery loads images near the visible area and releases them when they move away. Loading runs in the background with at most two decoders. List covers also decode off the UI thread with the same two-worker limit and release offscreen images. These optimizations preserve the original covers and framing and create no disk thumbnail cache. Library title search waits for a short typing pause before rebuilding results; clearing the field updates immediately. Large grouped views can still take time to rebuild.

Search by title. Media and Status filters allow multiple selections; **All** and **None** change them quickly. Entries must match one selection in each filter. Sort by title, media, status, progress, score, dates or recent additions. Click a table heading to sort and click again to reverse. Missing dates and scores stay last. **Group by** adds Media or Status headings in either view.

**Options → Settings** includes remembered checkboxes for **Show media labels**, **Show last opened** and **Close after launch**. Closing after launch is off by default. Hiding last-opened information preserves the timestamps and sorting. Search, filters, grouping, sorting direction, view, columns and window bounds are also remembered.

## Layout settings

**Options → Settings** contains shared preferences, Custom background and Library. **Cover view** and **List view** hold the settings for each view. **Covers group name size** and **List group name size** independently adjust group headings from 50% to 200%, including headings shown as labels. Entry font sizes do not affect group name sizes. **Use media/status colors for group names** colors group headings to match their Media or Status in both Covers and List. It follows your palette in Colors. Enabling it reveals **Label style**, which uses the background and label-text colors configured separately for each Media or Status in Colors. Turning group colors off hides this extra option and removes the label styling. **Two-line titles** allows titles to wrap to two lines and adds vertical room to each card. Single-line titles are vertically centered within that space; the notes icon stays at the top right. **Hide separators** hides lines between rows, in column headers and beneath group headings. **Hide group separators** in Settings hides the lines under group headings in both views, independently of list row separators. **Use media/status colors for group separators** colors each group line with its Media label or Status color, independently of group-name styling. These colors follow the palette in Colors. **Use media colors for media names** in List view colors the Media column with each medium's palette color; it starts off and updates existing rows immediately. **List cover size** adjusts thumbnails from 50% to 150%, independently of text size; row height adapts to fit. **Entry border width** in Cover view adjusts the border from 0 to 6 px (0 removes it). It grows outward and keeps the full cover and card content at their original size. **Horizontal entry spacing** sets the gap between cards from 0 to 64 px, including groups that share rows. Card sizes include the border when laying out groups. List row lines appear only between entries in the same group. The Open label in List is smaller and vertically centered. Covers use high-quality reduction and reload more pixels when enlarged; the previous image stays visible during loading. The existing Entry size and font-size controls remain available. These settings are remembered; the two checkboxes start off and List cover size starts at 100%.

**Use label style** in List view adds a background to selected fields. The text switches between black and white for contrast. Use **Label background opacity** and **Label background size** to adjust the background separately from the text. **Vertical entry spacing** sets the gap between adjacent rows up to 64 px and centers the divider within it.

## Fonts

**Options → Settings → Custom background**, above Library, lets you load a local image, adjust zoom and horizontal/vertical position, and tune opacity, dimming and blur with a live preview. The preview uses the main window's proportions. **Remove background** restores the regular theme. Settings apply immediately and are remembered. An optimized copy, limited to 2560 pixels on its longest edge, is stored under `data/backgrounds/`, so moving the original image does not break the background. Loading and decoding run in the background. The original file is never modified or deleted. Backgrounds stay with portable application data and are not included in library exports.

Open **Options → Font** to choose **Titles** and **Interface text** independently. Both selectors include Georgia, Constantia, Cambria, Candara, Corbel, Calibri and Segoe UI. Preview each choice, then select **Apply fonts** to save and update the interface immediately. **Restore defaults** selects Georgia for titles and Segoe UI for other text; Apply fonts saves those defaults. Closing without applying discards the draft. Font choices are stored in portable preferences and are not part of library exports. The font-size sliders are in Cover view and List view.

## Colors

Open the gear button and select **Colors**. **Main**, **Status** and **Media** start collapsed. Main groups controls into Buttons, Fields, Library, Surfaces, and Text and accents. Background and text controls have explicit names and sit together. **Main window background** controls the library window. **Dialog background** controls New entry, Options, cover search and other dialogs; **Editor background** continues to control entry forms. Existing window colors migrate to the new dialog role before later edits become independent. Input fields, menus, cover cards and the list also keep their own backgrounds. Entry titles, group names, column headers, primary buttons and filter-button text can be edited independently of general text and accents. Each Media has separate label background, label text and group-name colors. Each Status has separate text/group-name, label-background and label-text colors; label colors are used with **Label style** enabled.

Click a swatch, use the eyedropper, or enter a valid `#RRGGBB` value. Every valid change is saved and applied immediately; incomplete values leave the applied color unchanged. The arrow beside a color restores just that color. **Restore defaults** resets the whole palette. Existing palettes retain their appearance on migration; newly separated colors become independent when saved. Group names use their general color when media/status group colors are disabled. Custom background images and the List header opacity setting still affect the resulting appearance. Colors stay in portable preferences, outside library exports.

## Covers

Choose **Choose image…** in the entry editor. Select a local image, download a direct image URL, or search by title. The catalog selector can override Automatic:

| Media | Catalog |
|---|---|
| Anime and manga | AniList |
| Games | Steam + Libretro + Wikipedia |
| Books, including light novels | AniList novels + Open Library |
| TV series | TVmaze |
| Visual novels | Steam + VNDB |
| Movies and general searches | Wikipedia |

Game and book searches combine both sources and label each result. A failed source does not discard results from the other. General searches can return related images rather than covers. Try the original or English title if needed. Search requires internet access; only the search title is sent, never your entire library.

After choosing an image, framing opens automatically. Drag to reposition and use the slider or wheel to zoom. The thumbnail preview shows the list crop. **Center** preserves zoom; **Reset** restores the original fit. Save the entry to keep the framing. The original image is preserved; framing stores only position and zoom and creates no extra images. To adjust again, choose the image again.

PNG, JPG, BMP and GIF are supported; WEBP depends on Windows codecs. Downloads are validated, limited to 20 MB and saved as PNG with a maximum width of 1400 pixels. Canceling the editor removes its unused downloaded covers.

The first game search prepares Libretro's box-art filename index. The compressed catalog is saved permanently beside the executable at `data/libretro-index.json.gz`. It does not expire or download again simply because days have passed or Backlauncher has restarted. Completed platforms are saved during preparation and on cancellation; an incomplete catalog resumes only the remaining platforms. A warning appears if the catalog cannot be saved: keep the application in a writable folder and retain its `data` folder when moving or updating it. Existing saved catalogs are reused. The index contains filenames and cover links, not the whole cover collection; individual thumbnails and selected covers still need their own downloads. A missing or damaged index must be prepared again. There is no automatic catalog refresh; to deliberately rebuild it for new Libretro titles, close Backlauncher and remove only `data/libretro-index.json.gz`, keeping the rest of your data. Search thumbnails stay in memory; only selected covers are saved.

## Launch options

- **Web link:** an http:// or https:// address.
- **Program or file:** browse for an application or any document, such as a PDF, EPUB or text file. Documents open in their default Windows application, which must be installed and associated with the file type. Arguments and working directory are optional; the directory defaults to the selected file's folder.
- **Playlist:** click **Add files…** and select multiple video or audio files. New files are added in natural filename order (1, 2, 10); **Sort by name** sorts the whole list. Select an item and use **Move up**, **Move down** or **Remove** to adjust playback order. Duplicate paths are ignored. Removing an item does not delete its file. Optionally select your media player's `.exe`; otherwise Windows opens the generated `.m3u8` playlist with its associated application. The player must support M3U8 playlists and the media formats you selected. Disable shuffle and repeat-one in the player for sequential playback. Each launch starts the list at the first file; Backlauncher does not track playback or update watched progress automatically. Files must remain at their saved locations; missing files are reported before launching. The library stores paths, not copies of videos. Library ZIPs retain those paths but do not include media files, players or generated playlists.
- **Steam:** click **Search Steam…** to find a game and fill only its App ID. Your title, media, cover and framing stay unchanged. No external ID lookup is needed. The game does not need to be installed to appear. This selection does not reopen cover framing. Steam must be installed to launch games.
- **RetroArch:** select `retroarch.exe`, a game file and an installed core. The core selector reads `*_libretro.dll` files in the adjacent `cores` folder; another core can be selected manually. Backlauncher generates quoted `-L "core" "game"` arguments. Configure required BIOS files in RetroArch itself.

Example:

```text
Program or file: C:\Games\My game\game.exe
Arguments: --fullscreen --profile "My profile"
```

Environment variables are supported in the program path and working directory. Arguments are passed directly, without interpreting terminal commands. Launch targets may be left empty for later; Open will explain when a target is missing.

A successful Windows launch records the date and time. **Close after launch** applies to every target. If Windows rejects a launch or its timestamp cannot be saved, Backlauncher stays open. A program that starts and later fails internally still counts as opened. Last opened records launches from Backlauncher only, stores UTC and displays local time. Playtime is not tracked.

## Recovery, export and portable data

**Options → Settings → Library → Restore last deleted** recovers the most recently deleted entry or batch with its covers and launch settings. The recovery slot survives restarts; another deletion replaces it. Restoring clears filters so the entry is visible.

**Options → Settings → Library** contains **Export library…** and **Import library…**. Export writes entries and covers to a ZIP. Import can replace or merge the library; merging preserves existing entries with matching IDs. Exports exclude preferences, search indexes, programs, game files and cores. External launch paths may need updating on another PC.

```text
Backlauncher/
  Backlauncher.exe
  README.md
  covers/
  data/
    biblioteca.xml
    biblioteca.xml.bak
    preferencias.xml
    preferencias.xml.bak
    libretro-index.json.gz
```

Data folders are created as needed. Each `.bak` contains the previous saved version. To restore a library, close Backlauncher, keep a copy of the damaged file, then copy `biblioteca.xml.bak` to `biblioteca.xml`. Back up the entire application folder to preserve everything.

**Ctrl+N:** new entry. **Ctrl+F:** search. **Esc:** close the editor without saving.

## Source and development

The Windows ZIP contains the executable and this README. The repository contains the C# source, build tools and functional regression checks.

Run `Build.ps1` with the Windows .NET Framework compiler. No dependency downloads are required. Close Backlauncher before rebuilding or use `-OutputName Backlauncher-test.exe` for a separate build.

Run `Test.ps1` to build and run the checks, or `Test.ps1 -ExecutablePath .\Backlauncher.exe` to test an existing build. Tests use isolated temporary data and loopback HTTP without contacting live catalogs. Reports remain in the printed temporary directory. Tests cover the interface, persistence, portable relocation, launch options, progress, dates, sorting, grouping, scrolling, cover parsing, downloads, framing and library transfers.

`Backlauncher.cs` contains the models, launcher and windows. Cover search is in `CoverPicker.cs`, `GameCovers.cs` and `SteamSearch.cs`; framing and bounded image reuse are in `CoverFraming.cs`. `OptionsFeatures.cs` handles options, bulk selection and unused-cover cleanup. `LibraryTools.cs` handles import/export, `PortableData.cs` initializes portable storage, and `WindowBounds.cs` handles monitor-aware window bounds.

Run `Package.ps1` to create `dist/Backlauncher-Windows.zip`. Use `-ExecutablePath .\Backlauncher.exe` to package an already tested build. Upload the ZIP as a GitHub Release asset. GitHub provides source archives alongside the release.

The executable version is **1.0.0.0**. See [AGENTS.md](AGENTS.md) and [project notes](docs/ESTADO_PROYECTO.md) for maintenance guidance.

**More options → Bulk delete** enables selection checkboxes in both views. Select entries and click **Delete selected**, or **Cancel** to leave without deleting. **Delete unused covers** permanently removes unreferenced images from the covers folder after confirmation; images needed for the current undo slot are preserved.

Date fields open their calendars after releasing the mouse button. Media badges use muted red for Anime, yellow for Book and orange for Visual novel.

## Editing and appearance

In List, click an entry title to edit it. **Options → Settings → Edit entries in a right-side panel** controls both Cover view and List view. Turn it off to edit existing entries in separate windows. Save or Cancel closes the panel; opening another entry warns before discarding unsaved changes. New entry still opens its own form after searching. The side panel keeps Start date, End date and Score together where space permits; narrower panels keep the two dates together with Score below. Date fields remain optional. The panel has a complete border. Narrow editor windows stack fields and scroll vertically.

List can **Click cover to launch (also hides Open button)**. The list no longer highlights a clicked row or shows an exterior frame. **Group background opacity** adjusts the background of the List column headers (Title, Progress, etc.), from fully transparent to opaque. Header text stays opaque and group labels keep their own styling.

Under **Colors**, the eyedropper beside each color lets you click a color on screen. Press Escape or right-click to cancel. A chosen screen color is saved and applied immediately. Screen sampling requires an available interactive Windows desktop; the swatch picker and hexadecimal input remain available if sampling fails.

The first Game search can take longer while preparing the local catalog. Later searches reuse the cached catalog. Playlist launch options include the VLC / Windows Media Player compatibility note; the chosen player controls playback order and shuffle.
Options has dedicated **Cover view** and **List view** tabs. Shared settings, custom background and library tools remain in **Settings**. **Hide search box** hides the title-search field and label and clears its current query; other filters remain active. Press **Ctrl+F** to show search again.

**Editor background** colors both the side editor and the separate entry window. **Filter button background** and **Filter button text** color Media, Status, Sort by and Group by together. **Group separators** colors the line below group names independently of borders. Buttons and dropdowns no longer switch their border to light blue on hover or click.

During initial Game catalog preparation, the normal loading status explains that the first load takes longer and later searches reuse the saved index. Steam search checks each result's app type and hides identified DLCs. Metadata queries use bounded concurrency, a short time budget and a bounded memory cache. If Steam cannot classify a result, it stays available and a notice explains that some results could not be checked.