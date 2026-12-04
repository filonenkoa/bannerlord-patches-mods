# Item Culture Tooltip

Shows the **culture** of weapons, armor, horses and horse harnesses directly in
item tooltips for Mount & Blade II: Bannerlord **1.5.7**.

This is a small, independent Harmony mod. It does not modify `Retinues.dll` or
any other mod's files.

## What it does

- Inventory and trade tooltips show a localized `Culture:` line in the general
  item section, before the weapon/armor/horse stat rows.
- When comparing two items, both the hovered item and the equipped/comparison
  item show their culture side by side.
- The Retinues equipment editor shows the same line in slot hints and equipment
  list row hints.
- Tournament reward tooltips and the smelting screen show the culture too.
- `neutral_culture` is shown as **Neutral**. Items with no culture show
  **No culture** / **Без культуры**.
- Culture names are localized by the game (`Vlandia`, `Aserai`, `Sturgia`, ...).
- Goods, food, animals, books and banners are left alone; the line is only added
  for equipment.

In development mode the mod stays out of the way because vanilla already prints
`Culture: <internal_id>` in item tooltips.

## Requirements

- Mount & Blade II: Bannerlord **1.5.7**
- [Bannerlord.Harmony](https://www.nexusmods.com/mountandblade2bannerlord/mods/2006)
  enabled **before** this module
- Singleplayer only

## Install

1. Copy the `ItemCultureTooltip157` folder from the archive into
   `<game>\Modules\`.
2. In the launcher, enable `Bannerlord.Harmony` first, then
   `Item Culture Tooltip (v1.5.7 Compatible)`.
3. Deploy and start the campaign.

Vortex: install the zip with **Install from file**.

## Use

Hover any equipment item in the inventory, trade screen, Retinues equipment
editor, tournament reward list or smelting screen. The tooltip now contains a
`Culture:` line.

## Notes and limitations

- The mod reads `ItemObject.Culture`; custom items from other mods work as long
  as they define a culture.
- Crafted items with no culture are reported as **No culture**. This is useful
  for Retinues' 100-kill cultural feat, where no culture means no foreign-culture
  penalty. The tournament feat treats no culture as foreign; the tooltip only
  reports the item's data and does not change either feat.
- The mod is read-only: it adds tooltip lines and does not change item stats,
  prices, cultures or Retinues behaviour.
- If something does not appear, read
  `Modules\ItemCultureTooltip157\bin\Win64_Shipping_Client\ItemCultureTooltip157.log`.
  It must contain `patched ItemMenuVM.SetGeneralComponentTooltip` and
  `patched TooltipRefresherCollection.RefreshItemTooltip`.

## Build

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\ItemCultureTooltip157\build.ps1
```

The build produces:

- `dist\Modules\ItemCultureTooltip157` - ready-to-copy module folder
- `dist\Item Culture Tooltip (v1.5.7 Compatible)-1.0.0.zip` - Vortex-ready archive
- the DLL SHA-256 in the build output
