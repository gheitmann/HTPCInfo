# Skinning HTPCInfo

The plugin loads GUIGraphicsContext.Skin + "\\HTPCInfo.xml".

## Installation strategy

The MPE1 installs polished files for DefaultWideHD, Backdrop, Titan, Apollo and
PureVisionHD 1080 (+ XMAS), and a generic fallback via GenericSkinFile into
every other installed skin. Generic files use NeverOverwrite.

The generic fallback uses ont12 and HTPCInfo_panel.png / HTPCInfo_focus.png.

## Window ID

3365

## Controls

- 3 	extboxscrollup – system information
- 4 label – header
- 5 label – status

## Customising

Copy Skins\\Generic\\HTPCInfo.xml into the skin folder, adjust positions/fonts/
textures, and keep the control IDs and types unchanged.
