# 04 — Icon Packs & `IconPresenter` Specification

Icon packs override any subset of the launcher's 28 vector `Icon.*` resources independently of the active color theme.

---

## 1. Formats, Layout & Precedence

Icon packs are imported into `%AssetsDirectory%/IconPacks/` and extracted (for `.zip`) to `%CacheDirectory%/IconPacks/<packId>/<sha256>/`.

- **`.zip` Icon Pack:** Must contain `Icons.xaml` at archive root (+ optional `manifest.json`). Must **not** contain `Theme.xaml`.
- **Standalone `.xaml` Icon Pack:** Must be a `<ResourceDictionary>` passing `XamlSecurityValidator.ValidateIconPack` with at least one `Icon.*` key.
- **Resolution Order:** `_iconPackSlot` (standalone pack) → `_themeIconsSlot` (theme-bundled `Icons.xaml`) → built-in `Icons.xaml`.
- **Partial Overrides:** Omitted `Icon.*` keys automatically fall back down the chain.
- **Reserved ID:** `"auto"` resets `_iconPackSlot` to theme/default icons.

---

## 2. Security Whitelist (`ValidateIconPack`)

Icon packs use a **strict single-pass whitelist** (`XamlSecurityValidator.ValidateIconPack`). Custom `clr-namespace:` declarations are **prohibited** in `Icons.xaml`.

| Category | Allowed Element Local Names |
| :--- | :--- |
| **Root** | `ResourceDictionary` |
| **Geometries** | `Geometry`, `GeometryGroup`, `PathGeometry`, `PathFigure`, `LineSegment`, `BezierSegment`, `QuadraticBezierSegment`, `ArcSegment`, `PolyLineSegment`, `PolyBezierSegment`, `PolyQuadraticBezierSegment`, `RectangleGeometry`, `EllipseGeometry`, `LineGeometry`, `CombinedGeometry`, `GeometryCollection` |
| **Drawings** | `DrawingGroup`, `DrawingImage`, `GeometryDrawing`, `ImageDrawing`, `GlyphRunDrawing`, `DrawingCollection` |
| **Paints & Pens** | `SolidColorBrush`, `Color`, `Pen` |
| **Transforms** | `TranslateTransform`, `ScaleTransform`, `RotateTransform`, `SkewTransform`, `MatrixTransform`, `TransformGroup` |
| **Property-Element Syntax** | `<Owner.Property>` where `Owner` is listed above and `Property` is one of `Pen`, `Brush`, `Geometry`, `Children`, `Figures`, `Segments`, `Transform`, `ClipGeometry`, `Opacity`, `Geometry1`, `Geometry2`, `Drawing` |

---

## 3. Complete Catalog of All 28 `Icon.*` Keys

Keys marked **Yes** in *Preview* are extracted (in priority order) for `IconPackPreviewCard` (with automatic backfill from any other `Icon.*` keys if fewer than 6 are present):

| Key | Base Grid | Default Mode | Preview | Used In | Special Contract |
| :--- | :---: | :---: | :---: | :--- | :--- |
| `Icon.Play` | `16×16` | Stroke | **Yes** | Nav Play, PlayButton, PlayButtonCompact | — |
| `Icon.Settings` | `16×16` | Stroke | **Yes** | Nav Installations, Footer Settings, VersionElement | — |
| `Icon.Skin` | `16×16` | Stroke | **Yes** | Nav Skins | — |
| `Icon.Folder` | `16×16` | Stroke | **Yes** | Footer OpenFolder | — |
| `Icon.Search` | `16×16` | Stroke | **Yes** | Installations SearchBox | — |
| `Icon.Add` | `16×16` | Stroke | **Yes** | Add Installation, Add Skin, Add Account, Create | Alias sibling: `Icon.AddIcon` |
| `Icon.AddIcon` | `16×16` | Stroke | No | Icon picker / secondary add slots | Duplicate of `Icon.Add` |
| `Icon.Accept` | `16×16` | Stroke | No | Save, Confirm, Selected Account Badge, Success Toast | — |
| `Icon.Account` | `16×16` | Stroke | No | LoginButton, AccountCard avatar, Login CTAs | — |
| `Icon.Alert` | `16×16` | Stroke | No | Warning banners, Confirm alert badge, Warning Toast | — |
| `Icon.ArrowDown` | `16×16` | Stroke | No | Down directional indicator | Alias sibling: `Icon.DropDownArrow` |
| `Icon.DropDownArrow` | `16×16` | Stroke | No | ComboBox dropdown chevron | Duplicate of `Icon.ArrowDown` |
| `Icon.ArrowLeft` | `16×16` | Stroke | No | Wizard Back & Next (mirrored via `RightToLeft`) | — |
| `Icon.ArrowRight` | `16×16` | Stroke | No | Right directional indicator | — |
| `Icon.ArrowUp` | `16×16` | Stroke | No | Up directional indicator | — |
| `Icon.Block` | `16×16` | Stroke | No | Generic block/disabled glyph | — |
| `Icon.Close` | `16×16` | Stroke | No | OverlayCard close, Toast close, Cancel, Stop Game | — |
| `Icon.Copy` | `16×16` | Stroke | No | CrashView Copy StackTrace button | — |
| `Icon.Dots` | `16×16` | Stroke | No | AccountCard & SkinCard context menu buttons | — |
| `Icon.EditBanner` | `24×24` | Fill | No | PlayView EditBanner button | Compound closed path |
| `Icon.ExpanderArrow` | `16×16` | Stroke | No | `MoreContentExpanderStyle` chevron | **Rotates `0°→180°` around `(8, 8)`** (draw pointing down) |
| `Icon.GitHub` | `24×24` | Fill | No | Settings About GitHub button | Explicit `RenderMode="Fill"` |
| `Icon.Info` | `20×20` | Fill | No | Info NotificationCard | Compound closed path |
| `Icon.Lock` | `16×16` | Stroke | No | SkinsView offline lock stub | — |
| `Icon.Spinner` | `24×24` | Stroke | No | `ButtonHelper.IsLoading` loading spinner | **Rotates `0°→360°` around `(12, 12)`** |
| `Icon.Trash` | `16×16` | Stroke | No | Delete Instance, Confirm Delete button | — |
| `Icon.Upload` | `16×16` | Stroke | No | Drag-drop overlay, Import Theme/IconPack/Lang/Skin | — |
| `Icon.XCircle` | `16×16` | Stroke | No | Error NotificationCard, CrashView alert badge | — |

---

## 4. `IconPresenter` Rendering & Calibration Rules

1. **Monochrome `Geometry` (`RenderMode="Auto"`):**
   - Automatically inherits parent `Foreground` and updates in place on hover.
   - Multi-child `GeometryGroup`s and open figures render as **Stroke**.
   - Single-path compound closed geometries (`Figures.Count >= 2`) or detailed closed silhouettes (`Segments.Count > 22`) render as **Fill**.
   - **Important — Compound Small Elements (`Icon.Dots`, etc.):** Do **not** build multi-shape solid icons (such as the 3 dots in `Icon.Dots`) as a `GeometryGroup` of `RectangleGeometry` / `EllipseGeometry` children without an explicit `RenderMode="Fill"` (either on `IconPresenter` or attached via `controls:IconPresenter.RenderMode="Fill"` in `Theme.xaml`); under `Auto` heuristics, multi-child `GeometryGroup`s render as **Stroke** (hollow outlines/rings). In standalone `Icons.xaml` packs (where `clr-namespace:` is disallowed), either combine all closed sub-shapes into a single `<Geometry>` / `PathGeometry` (`M...Z M...Z`) so `Figures.Count >= 2` triggers solid Fill automatically, or use a `DrawingGroup` with explicit `SolidColorBrush` fills.
2. **Calibrated Grids vs. Arbitrary Viewboxes:**
   - Geometries within `-0.5..16.5`, `-0.5..20.5`, or `-0.5..24.5` render with `Stretch="None"` inside a `16×16`, `20×20`, or `24×24` virtual canvas so thin icons (arrows, crosses, dots) preserve optical balance.
   - Geometries outside `24.5` (e.g. external `0..512` SVG icons) automatically scale with `Stretch="Uniform"` into `24×24` without clipping.
3. **Multi-Color `DrawingGroup` / `DrawingImage`:**
   - Preserve their author-defined brushes and **ignore** parent `Foreground`.
   - **Calibration Canvas & Safe Inset:** Add a transparent `<RectangleGeometry Rect="0,0,24,24" />` as the first child of `DrawingGroup` so narrow glyphs lock cleanly to the `24×24` canvas, and keep visible shape coordinates inside a **1px inner safe inset (`1..23`)** to prevent edge clipping and subpixel blur when `SnapsToDevicePixels` / `UseLayoutRounding` is active.

---

## 5. Minimal Valid `Icons.xaml`

```xml
<ResourceDictionary
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <!-- Monochrome Stroke icon on 16x16 grid (inherits Foreground) -->
    <Geometry x:Key="Icon.Accept">M13 4.5L6.5 11.5L3 8</Geometry>

    <!-- Monochrome Compound Fill icon on 20x20 grid (auto-detected as Fill) -->
    <Geometry x:Key="Icon.Info">M10 1.67C5.4 1.67 1.67 5.4 1.67 10C1.67 14.6 5.4 18.33 10 18.33C14.6 18.33 18.33 14.6 18.33 10C18.33 5.4 14.6 1.67 10 1.67ZM10.83 14.17H9.17V9.17H10.83V14.17ZM10.83 7.5H9.17V5.83H10.83V7.5Z</Geometry>

    <!-- Multi-color DrawingGroup calibrated to 24x24 -->
    <DrawingGroup x:Key="Icon.Play">
        <DrawingGroup.Children>
            <GeometryDrawing Brush="Transparent">
                <GeometryDrawing.Geometry>
                    <RectangleGeometry Rect="0,0,24,24" />
                </GeometryDrawing.Geometry>
            </GeometryDrawing>
            <GeometryDrawing Geometry="M6 4.5L20 12L6 19.5Z">
                <GeometryDrawing.Brush>
                    <SolidColorBrush Color="#22C55E" />
                </GeometryDrawing.Brush>
                <GeometryDrawing.Pen>
                    <Pen Thickness="1.5">
                        <Pen.Brush>
                            <SolidColorBrush Color="#16A34A" />
                        </Pen.Brush>
                    </Pen>
                </GeometryDrawing.Pen>
            </GeometryDrawing>
        </DrawingGroup.Children>
    </DrawingGroup>

</ResourceDictionary>
```
