# Part Search

A search box above the parts in the vehicle editor of Kitten Space Agency.

- Type a word, such as `tank` or `LR91`, and you see every part that fits, from all categories.
- Type more words to narrow it down.
- It looks in the names, the ids and the categories of the parts, also those from other mods.
- The size filter keeps working.
- **Ctrl+F** jumps to the search box, and the X next to it clears it.

## The QoLity menu

This is one of the seven QoLity mods (QoL is for quality of life). They share one menu, **Mods > QoLity**, with a page for each one you have. Every mod works on its own too: the menu then shows only that one.

## Install

1. You need the StarMap mod loader.
2. Put the `PartSearch` folder in `Documents\My Games\Kitten Space Agency\mods`.
3. Start the game through StarMap. When it says it found a new mod called PartSearch, click Enable.

Made for KSA 2026.12.16.6121 and StarMap 0.5.4.

## Building

Set `KSA_DIR` to your Kitten Space Agency folder (the one with KSA.dll), then in `Code`:

```
dotnet build -c Release
```
