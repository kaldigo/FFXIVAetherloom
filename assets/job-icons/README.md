# Flat class/job glyphs

Source: https://github.com/xivapi/classjob-icons/tree/master/svg (`class_job_001.svg` through `class_job_042.svg`). The source repository identifies its SVGs as extracted from the FFXIV Companion App icon font. The source SVG paths are preserved unmodified; the repository's MIT license is included in `LICENSE`.

`job-*.png` are transparent white 128px rasterizations of those SVG shapes. Aetherglass applies its teal accent at draw time and displays each job in its own compact read-only pill. The plugin embeds these assets; no network requests are made in game.

Regenerate from Aetherloom's root with:

```
dotnet run --project tools/JobIconRasterizer -- assets/job-icons
```

The game texture families 62100 (framed) and 62000 (gold) are not used for this header. This set covers all classes/jobs through Viper and Pictomancer. A missing future glyph retains its text abbreviation rather than substituting a different icon style.
