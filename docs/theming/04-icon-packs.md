# 04 — Icon Packs & `IconPresenter` Specification

Icon packs override any subset of the launcher's 28 `Icon.*` resources (vector, multi-color drawing, raster PNG/ICO, sprite atlas, or icon-font glyph) independently of the active color theme.

---

## 1. Formats, Layout & Precedence

Icon packs are imported into `%AssetsDirectory%/IconPacks/` and extracted to `%CacheDirectory%/IconPacks/<id>/<sha256>/` (keyed by `manifest.json` `id`; naming the `.zip` archive `<id>.zip` is recommended but not required).

```text
my-pixel-icons.zip
├── manifest.json          # Required at the archive root (schemaVersion: 1, type: "icon-pack")
├── Icons.xaml             # Required at the archive root
├── Images/                # Optional raster PNG/ICO/BMP assets (nested folders supported)
├── Icons/                 # Optional icon assets
├── Textures/              # Optional texture/atlas assets
├── Assets/                # Optional structured asset tree (e.g. Assets/UI/Icons/...)
└── Fonts/                 # Optional icon font files (.ttf, .otf)
```

- **`.zip` Icon Pack (Standard Format):** Must be a `.zip` archive containing both `manifest.json` (`schemaVersion: 1`, `type: "icon-pack"`) and `Icons.xaml` at archive root (plus optional asset folders). Must **not** contain `Theme.xaml`. Standalone `.xaml` files are not supported.
- **Manifest Schema:** Same as themes (see [01 Quick Start](01-quick-start.md#2-manifestjson-schema)), except `"type": "icon-pack"` and `themeApi` is omitted:
  ```json
  {
    "schemaVersion": 1,
    "id": "yourname.pixel-icons",
    "type": "icon-pack",
    "name": "Pixel Icons",
    "version": "1.0.0",
    "author": "YourName",
    "description": "Crisp pixel icon pack.",
    "minLauncherVersion": "0.1.0",
    "license": "MIT"
  }
  ```
- **Automatic Relative Path Patching:** During `.zip` extraction (for both standalone icon packs and theme-bundled `Icons.xaml`), all relative references starting with `Fonts/`, `Images/`, `Icons/`, `Textures/`, or `Assets/` (including nested subfolders like `Assets/UI/Icons/play.png` and paths with spaces or `\`) are rewritten in an XML-safe, URL-escaped pass into absolute `file:///` URIs pointing to the extracted cache directory.
- **Resolution Order:** `_iconPackSlot` (standalone pack) → `_themeIconsSlot` (theme-bundled `Icons.xaml`) → built-in `Icons.xaml`.
- **Partial Overrides:** Omitted `Icon.*` keys automatically fall back down the chain.
- **Reserved ID:** `"auto"` resets `_iconPackSlot` to theme/default icons.

---

## 2. Security Whitelist (`ValidateIconPack`)

Icon packs use a **strict single-pass whitelist** (`XamlSecurityValidator.ValidateIconPack`). Custom `clr-namespace:` declarations, path traversal (`..`), and external network URIs (`http://`, `https://`, `ftp://`) are **strictly prohibited** in `Icons.xaml`.

| Category | Allowed Element Local Names |
| :--- | :--- |
| **Root** | `ResourceDictionary` |
| **Geometries** | `Geometry`, `GeometryGroup`, `PathGeometry`, `PathFigure`, `LineSegment`, `BezierSegment`, `QuadraticBezierSegment`, `ArcSegment`, `PolyLineSegment`, `PolyBezierSegment`, `PolyQuadraticBezierSegment`, `RectangleGeometry`, `EllipseGeometry`, `LineGeometry`, `CombinedGeometry`, `GeometryCollection` |
| **Drawings & Raster** | `DrawingGroup`, `DrawingImage`, `GeometryDrawing`, `ImageDrawing`, `BitmapImage`, `CroppedBitmap`, `GlyphRunDrawing`, `GlyphRun`, `GlyphTypeface`, `DrawingCollection` |
| **Paints & Pens** | `SolidColorBrush`, `Color`, `Pen` |
| **Transforms** | `TranslateTransform`, `ScaleTransform`, `RotateTransform`, `SkewTransform`, `MatrixTransform`, `TransformGroup` |
| **Property-Element Syntax** | `<Owner.Property>` where `Owner` is listed above and `Property` is one of `Pen`, `Brush`, `Geometry`, `Children`, `Figures`, `Segments`, `Transform`, `ClipGeometry`, `Opacity`, `Geometry1`, `Geometry2`, `Drawing`, `ImageSource`, `UriSource`, `Source`, `SourceRect`, `Rect`, `CacheOption`, `DecodePixelWidth`, `DecodePixelHeight`, `ForegroundBrush`, `GlyphRun`, `GlyphTypeface`, `FontUri` |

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
4. **Raster PNG / Pixel-Art Icons (`BitmapImage`, `ImageDrawing`, `CroppedBitmap`):**
   - `IconPresenter` renders `ImageSource` (`BitmapImage`, `CroppedBitmap`, `DrawingImage`) and `Drawing` (`ImageDrawing`, `DrawingGroup`) inside a `Stretch="Uniform"` `Image` that inherits `RenderOptions.BitmapScalingMode` from the active theme's `GlobalBitmapScalingMode` (`NearestNeighbor` keeps 16×16 / 24×24 pixel-art crisp with zero blur).
   - **Always set `CacheOption="OnLoad"` on `<BitmapImage>`:** This loads pixel data into memory immediately and releases the file handle on disk so cache cleanup works cleanly when you re-import a newer `.zip`.
   - **Self-Contained Previews:** For `CroppedBitmap` icons to appear in the Settings preview card, nest `<BitmapImage>` inline inside `<CroppedBitmap.Source>` rather than referencing a shared `{StaticResource}` key.

---

## 5. Minimal Valid `Icons.xaml` (Vector + Raster Examples)

```xml
<ResourceDictionary
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <!-- Monochrome Stroke icon on 16x16 grid (inherits Foreground) -->
    <Geometry x:Key="Icon.Accept">M13 4.5L6.5 11.5L3 8</Geometry>

    <!-- Monochrome Compound Fill icon on 20x20 grid (auto-detected as Fill) -->
    <Geometry x:Key="Icon.Info">M10 1.67C5.4 1.67 1.67 5.4 1.67 10C1.67 14.6 5.4 18.33 10 18.33C14.6 18.33 18.33 14.6 18.33 10C18.33 5.4 14.6 1.67 10 1.67ZM10.83 14.17H9.17V9.17H10.83V14.17ZM10.83 7.5H9.17V5.83H10.83V7.5Z</Geometry>

    <!-- Direct raster PNG icon (recommended: CacheOption="OnLoad") -->
    <BitmapImage x:Key="Icon.Settings" UriSource="Images/settings.png" CacheOption="OnLoad" />

    <!-- Raster PNG via ImageDrawing with explicit virtual rect -->
    <ImageDrawing x:Key="Icon.Folder" Rect="0,0,16,16">
        <ImageDrawing.ImageSource>
            <BitmapImage UriSource="Assets/UI/Icons/folder.png" CacheOption="OnLoad" />
        </ImageDrawing.ImageSource>
    </ImageDrawing>

    <!-- Sprite-sheet slice via CroppedBitmap -->
    <CroppedBitmap x:Key="Icon.Skin" SourceRect="0,0,16,16">
        <CroppedBitmap.Source>
            <BitmapImage UriSource="Textures/icons-atlas.png" CacheOption="OnLoad" />
        </CroppedBitmap.Source>
    </CroppedBitmap>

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
