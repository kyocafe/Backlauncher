# Changelog

## 1.2.0.0

- Replace About with More options, including persistent display/launch preferences, unused-cover cleanup and bulk deletion with batch restore.
- Steam launch search fills only the App ID and preserves entry metadata and cover framing.
- Use distinct muted status colors, differentiate Anime/Manga/Visual novel badges, and hide quick progress buttons for Planned/Completed/Dropped.
- Open date calendars from the field without a calendar icon.

Initial GitHub release baseline, with a portable media library, cover and list views, progress tracking, notes, scores, filtering, sorting, grouping, cover search and framing, launch options for links, programs, documents, Steam and RetroArch, and library import/export.

- Load gallery cover pixels only near the viewport and release them after scrolling away or switching views.
- Let list rows release unused decoded images while retaining covers displayed by visible controls.
- Reuse frozen color brushes to reduce allocations while building and refreshing the interface.
- Preserve the distinction between unspecified filters and an explicit empty selection when loading partial preferences.
- Keep functional regression checks with isolated test data.
- Add per-field List labels with automatic contrast, background opacity and sizing, and vertical row spacing with centered dividers.
- Allow the idle Libretro index to be collected, avoid a redundant decompression buffer copy, and release the cover picker's preview controls on close.
- Keep the entry editor and cover search inside the owner's monitor work area after automatic sizing and centering, accounting for display scaling and taskbar space.

Distribution packages start with an empty library. An existing portable library stays with its data and covers folders.
