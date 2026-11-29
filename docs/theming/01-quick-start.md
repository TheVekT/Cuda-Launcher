# 01 — Quick Start: Build a Theme in 10 Minutes

This guide walks you through creating, packaging, importing, and debugging a **Tier 1 (Token-Only)** theme `.zip`.

---

## 1. Archive Layout

A theme is a standard `.zip` archive imported into `%AssetsDirectory%/Themes/` and extracted to `%CacheDirectory%/Themes/<id>/<sha256>/` (keyed by `manifest.json` `id`, not the archive filename).

```text
my-slate-theme.zip
├── manifest.json          # Required at the archive root (schemaVersion: 1, type: "theme")
├── Theme.xaml             # Required at the archive root
├── Icons.xaml             # Optional theme-bundled icon overrides at the archive root
├── banner.png             # Optional background banner (.png, .jpg, or .jpeg in root or Banner/)
├── Fonts/                 # Optional bundled font files (.ttf, .otf)
├── Images/                # Optional custom image assets
├── Icons/                 # Optional custom icon assets (supports nested folders)
├── Textures/              # Optional custom textures / UI tiles
└── Assets/                # Optional general asset root (e.g. Assets/UI/Icons/...)
```

> [!WARNING]
> **Zip the contents, NOT the parent folder.** `manifest.json` and `Theme.xaml` must sit at the **root** of the `.zip` archive (e.g. `Theme.xaml`, **not** `my-theme/Theme.xaml`). Archives missing `manifest.json` or nesting files inside a top-level folder are rejected on import.

### Packaging & Naming Rules
- **Encoding:** Save `.xaml` and `.json` files as **UTF-8 without BOM** with forward slashes (`/`) in ZIP paths.
- **Package ID & Archive Naming:** `id` is defined in `manifest.json` using a lowercase slug format (`[a-z0-9][a-z0-9._-]*`, no `..`, no trailing `.`, e.g. `"author.minimal-slate"`). Naming the `.zip` archive `<id>.zip` is **recommended** (and used by marketplace builds) to avoid filename collisions, though any `.zip` filename is accepted. Drag & drop package classification (`FileTypeDetector`) relies strictly on `manifest.json` (`type`).
- **Relative Assets (Automatic Patching):** References to `Fonts/...`, `Images/...`, `Icons/...`, `Textures/...`, and `Assets/...` (including any nested subdirectories such as `Assets/UI/Icons/play.png`) in XML attributes or element text inside **both** `Theme.xaml` and bundled `Icons.xaml` are rewritten automatically to URL-escaped `file:///` URIs pointing into the extracted cache directory.
- **Offline Security Policy:** External network URIs (`http://`, `https://`, `ftp://`) are strictly forbidden in `Theme.xaml` and `Icons.xaml`. Bundle all images and fonts inside the `.zip` archive.

---

## 2. `manifest.json` Schema

`manifest.json` is **required** at the root of every theme `.zip` archive.

```json
{
  "schemaVersion": 1,
  "id": "yourname.minimal-slate",
  "type": "theme",
  "name": "Minimal Slate",
  "version": "1.0.0",
  "author": "YourName",
  "description": "Clean dark slate palette with high WCAG AA contrast.",
  "minLauncherVersion": "0.1.0",
  "themeApi": 1,
  "license": "MIT"
}
```

| Field | Type | Required | Description |
| :--- | :--- | :---: | :--- |
| `schemaVersion` | `int` | **Yes** | Manifest schema version. Must be `1`. |
| `id` | `string` | **Yes** | Unique package slug (e.g. `"author.packname"`). |
| `type` | `string` | **Yes** | Must be `"theme"` for themes (archive must contain `Theme.xaml`). |
| `name` | `string` | **Yes** | Display name shown in the launcher UI. |
| `version` | `string` | **Yes** | Package version in SemVer format (e.g. `"1.0.0"`). |
| `themeApi` | `int` | **Yes** (themes) | Design-system token contract version. Must be `1`. |
| `author` | `string` | No | Author name (defaults to `"Unknown"`). |
| `description` | `string` | No | Short theme description (defaults to `""`). |
| `minLauncherVersion` | `string` | No | Minimum compatible Cuda Launcher version (e.g. `"0.1.0"`). |
| `license` | `string` | No | SPDX license identifier (e.g. `"MIT"`, `"GPL-3.0-only"`, `"CC-BY-4.0"`). |

---

## 3. Minimal Tier-1 Starter (`Theme.xaml`)

Copy this verified, contrast-safe starter. It defines all 9 preview-card colors plus key surface, popup, input, and CTA tokens without touching any `ControlTemplate`:

```xml
<ResourceDictionary
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <!-- Typography -->
    <FontFamily x:Key="GlobalFont">Segoe UI</FontFamily>

    <!-- Base Surfaces -->
    <Color x:Key="AppBackground">#0F141B</Color>
    <Color x:Key="BackgroundSurface">#D919212C</Color>
    <Color x:Key="BackgroundCard">#E6171E28</Color>
    <Color x:Key="BackgroundTransparent">#990A0E14</Color>
    <Color x:Key="BackgroundAccent">#38BDF8</Color>

    <!-- Overlays & Popups (Keep Popups >= 95% opaque!) -->
    <Color x:Key="OverlayBackgroundPrimary">#F5141A24</Color>
    <Color x:Key="OverlayBackgroundSurface">#242D3B</Color>
    <Color x:Key="OverlayBorderPrimary">#364357</Color>
    <Color x:Key="OverlaySelection">#94A3B8</Color>
    <Color x:Key="OverlayButtonBackground">#1E2633</Color>
    <Color x:Key="OverlayHoverButtonBackground">#2A3547</Color>
    <Color x:Key="SurfacePopup">#FA18202B</Color>
    <Color x:Key="ModalBackdropScrim">#8005080D</Color>

    <!-- Text & Icons -->
    <Color x:Key="ForegroundPrimary">#F1F5F9</Color>
    <Color x:Key="ForegroundSecondary">#B8C4D4</Color>
    <Color x:Key="ForegroundPlaceholder">#8A99AE</Color>
    <Color x:Key="ForegroundOnAccent">#041E30</Color>
    <Color x:Key="BadgeIconForeground">#041E30</Color>

    <!-- Borders -->
    <Color x:Key="BorderPrimary">#2E3A4D</Color>
    <Color x:Key="BorderSecondary">#3D4C63</Color>
    <Color x:Key="BorderAccent">#38BDF8</Color>

    <!-- Inputs & Hover -->
    <Color x:Key="InputBackground">#19212C</Color>
    <Color x:Key="HoverBackgroundNav">#B3222C3B</Color>
    <Color x:Key="HoverBackgroundDefaultBtn">#E6263244</Color>

    <!-- Play CTA -->
    <Color x:Key="PlayButtonBackground">#38BDF8</Color>
    <Color x:Key="PlayButtonBorder">#00000000</Color>
    <Color x:Key="PlayButtonForeground">#041E30</Color>
    <CornerRadius x:Key="PlayButtonCorner">8</CornerRadius>
    <Thickness x:Key="PlayButtonBorderThickness">0</Thickness>

    <!-- Feedback & Status -->
    <Color x:Key="AlertBackground">#33461901</Color>
    <Color x:Key="AlertBorder">#807B3306</Color>
    <Color x:Key="AlertForeground">#FEE685</Color>
    <Color x:Key="DangerBackground">#33EF4444</Color>
    <Color x:Key="DangerBorder">#80EF4444</Color>
    <Color x:Key="DangerForeground">#FCA5A5</Color>
    <Color x:Key="DangerButtonBackground">#DC2626</Color>
    <Color x:Key="ForegroundOnDanger">#FFFFFF</Color>
    <Color x:Key="SuccessBackground">#3322C55E</Color>
    <Color x:Key="SuccessBorder">#8022C55E</Color>
    <Color x:Key="SuccessForeground">#4ADE80</Color>
    <Color x:Key="FeaturedForeground">#FACC15</Color>

    <!-- Geometry -->
    <CornerRadius x:Key="DefaultCorner">8</CornerRadius>
    <CornerRadius x:Key="SecondaryCorner">12</CornerRadius>
    <Thickness x:Key="DefaultBorderThickness">1</Thickness>
    <Thickness x:Key="SecondaryBorderThickness">0</Thickness>

</ResourceDictionary>
```

---

## 4. Bundling Custom Fonts & Banners

- **Fonts:** Place `.ttf`/`.otf` files inside `Fonts/` in your `.zip` and reference the internal font family name (not the filename):
  ```xml
  <FontFamily x:Key="GlobalFont">Fonts/#Inter</FontFamily>
  ```
- **Banner:** Drop a single `.png`, `.jpg`, or `.jpeg` in the archive root (e.g. `banner.png`) or in `Banner/`. The launcher discovers the first matching image automatically.

---

## 5. Importing, Iterating & Debugging

1. **Import:** Drag and drop your `.zip` directly onto the launcher window, or open **Settings → Theme → Upload Theme File**.
2. **Hot-Reload:** Re-importing an updated `.zip` with the same filename updates the SHA-256 cache folder and immediately re-applies the active theme.
3. **Troubleshooting Checklist:**

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| Import rejected: *"Theme.xaml was not found at the root"* | Zipped a parent folder instead of its contents | Re-zip so `Theme.xaml` is at archive root |
| Card appears dimmed with `"(Invalid)"` | Failed `XamlSecurityValidator` | Hover the card — the exact `ValidationError` is shown in the tooltip |
| Blank swatches or invisible text on the Settings preview card | Missing one of the 9 preview `<Color>` keys (especially `InputBackground`) | Define all 9 preview colors ([03 Tokens Reference](03-tokens-reference.md#4-mandatory-themepreviewcard-colors)) |
| `XamlParseException` when loading custom templates | Missing `;assembly=Launcher.UI.WPF` on internal `xmlns` | Use `clr-namespace:Launcher.UI.WPF.Controls;assembly=Launcher.UI.WPF` ([05 Advanced Styling](05-advanced-styling.md)) |
| Custom font falls back to Arial | Used filename instead of internal font Family Name | Inspect font family name in Windows Font Viewer and use `Fonts/#FamilyName` |
