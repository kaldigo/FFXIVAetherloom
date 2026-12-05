# Next-feature mockups

Generated 5 December 2026 with the built-in image_gen tool, using the existing Aetherloom implementation capture and earlier approved visual direction. These are UI concepts, not implemented screens. Sample character appearance, item metadata, ownership and Aetherform choices are illustrative. Use actual game and Aetherform testing data during implementation.

The agreed behaviour and assignment priorities are recorded in [the UI plan](../../wardrobe-ui-plan.md). Exact generation and correction prompts are saved in [prompts.md](prompts.md).

## Appearance mode

Same window structure as Wardrobe mode, with a preset library and Body detail selected. The separate mode toggle and global Manual / Assignments switch have different purposes. Body shape and full character controls have their own tabs. The open nail colour picker illustrates reuse of the dye picker.

![Appearance mode](appearance-mode-v1.png)

## Gear design Appearance tab

An outfit with No base appearance follows the selected/resolved appearance. Shared Aetherform detail overrides sit alongside the outfit's game appearance controls. All race groups remain accessible when no base is fixed. This does not add body shape controls to gear designs.

![Gear design appearance](outfit-appearance-v1.png)

## Expanded gear selection

The main UI priority: source/job filters, a large scrollable results area, a character preview and Aetherform gear configuration. The pending status illustrates saving configuration before a finished refit exists; it does not promise the displayed fallback model is already fitted. The final concept corrects the initial render's availability badges and uses generic source labels for sample rows.

![Expanded gear browser](expanded-gear-browser-v1.png)
