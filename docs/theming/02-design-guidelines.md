# 02 — UI/UX Design Guidelines & Guardrails

This document defines the visual, ergonomic, and WPF-rendering rules required to build **readable, cohesive themes**—especially translucent or glassmorphic themes.

---

## 1. WCAG 2.1 Contrast Floors (Mandatory)

Verify every foreground/background pair against **both** a dark banner (`#0A0A0A`) and a bright banner (e.g., daytime Minecraft sky/snow `#D8E2EE`):

| Pairing | Minimum Ratio | Target | Notes |
| :--- | :---: | :---: | :--- |
| `ForegroundPrimary` on `AppBackground`, `BackgroundCard`, `BackgroundSurface`, `OverlayBackgroundPrimary`, `SurfacePopup`, `InputBackground` | **4.5:1** | `>= 7:1` | Primary body text & primary icons |
| `ForegroundSecondary` on `BackgroundCard`, `OverlayBackgroundPrimary`, `SurfacePopup` | **4.5:1** | `>= 5:1` | Metadata, subtitles (avoid low-alpha muddy gray over translucent cards) |
| `ForegroundPlaceholder`, `BorderPrimary`, `BorderSecondary`, `BorderAccent` | **3.0:1** | `>= 3.5:1` | WCAG SC 1.4.11 non-text UI components, inputs, close icons, focus rings |
| `ForegroundOnAccent` on `BackgroundAccent` & `PlayButtonForeground` on `PlayButtonBackground` | **4.5:1** | `>= 7:1` | Light accents (cyan, amber, lime) **must** use dark text (`#041E30`), not white |
| `ForegroundOnDanger` on `DangerButtonBackground` | **4.5:1** | `>= 5:1` | Destructive confirmation CTA (`ConfirmDialog.DeleteButton`) |
| `BadgeIconForeground` on `BackgroundAccent` / `SuccessForeground` / `AlertForeground` | **4.5:1** | `>= 7:1` | Checkmarks and alert glyphs inside circular badges |
| `AlertForeground` / `DangerForeground` / `SuccessForeground` on their `*Background` over `OverlayBackgroundPrimary` | **4.5:1** | `>= 5:1` | Status banners and inline warnings |

---

## 2. WPF Rendering Reality: Why CSS Glassmorphism Fails

> [!CAUTION]
> **WPF has NO `backdrop-filter: blur()`.**
> Setting a low alpha like `#24FFFFFF` (14% white) or `#73151E32` (45% dark) on a card, input, or popup does **not** frost what lies behind it—it exposes **razor-sharp text and noisy banner screenshots** directly behind your labels. Applying `BlurEffect` to a card blurs the card's *own* text, not its background.

### Actual Z-Layer Stack of `MainWindow`

```text
Layer 5 (Top):    NotificationCard (Notification.ShadowLayer + Notification.Container)
Layer 4 (Popups): Win32 Top-Level Popups (ComboBox dropdowns & ContextMenu -> SurfacePopupBrush)
Layer 3 (Modals): OverlayBackdrop (ModalBackdropScrimBrush) -> OverlaySurface (shadow) -> OverlayCard (OverlayBackgroundPrimaryBrush)
Layer 2 (Content): Tabs (PlayView, InstallationsView/VersionElement, SkinsView/SkinCard) + Footer
Layer 1 (Chrome): CustomTitleBar + HeaderBackdrop + Header (sits OUTSIDE Banner row!)
Layer 0 (Back):   MainWindow.BannerContainer (BlurEffect Radius="0" by default!) -> MainWindow.BannerScrim
```

### Mandatory Opacity Floors by Layer

| Surface Class | Tokens | Minimum Alpha | Why |
| :--- | :--- | :---: | :--- |
| **Floating Popups & Menus** | `SurfacePopup` | **>= 95% (`#F2`–`#FF`)** | Separate Win32 `Popup` HWND with zero backdrop blur over sharp UI text |
| **Modal Dialogs & Toasts** | `OverlayBackgroundPrimary`, `BackgroundCard` (in toasts) | **>= 92% (`#EB`–`#FF`)** | Prevents underlying tab lists from bleeding into modal forms |
| **Cards, Inputs & Buttons over Banner** | `BackgroundCard`, `BackgroundSurface`, `InputBackground`, `HoverBackgroundDefaultBtn` | **>= 78% (`#C8`–`#FF`)** | Protects text legibility over arbitrary user-chosen bright banners |
| **Standalone Hover Fills** | `HoverBackgroundDefaultBtn`, `HoverBackgroundNav` | **Never pure low-alpha white (`#28FFFFFF`)** | Hovering a dark button over a bright banner must never make it *more* transparent |

---

## 3. Safe Multi-Layer Frosted Glass Recipe for WPF

If you want a genuine, readable glassmorphic aesthetic in WPF, blur the **backing layers** and use **specular borders + high-opacity tinted glass**:

1. **Blur the Hero Banner Itself:** Override `MainWindow.BannerContainer.Style` with `<BlurEffect Radius="16" RenderingBias="Performance" />` and deepen `MainWindow.BannerScrim.Style` (e.g., `#66060B18` → `#CC060B18`).
2. **Blur `MainPanel` Behind Open Modals:** Define `<BlurEffect Radius="14" RenderingBias="Performance" x:Key="ModalBackdropEffect" />` and darken `<Color x:Key="ModalBackdropScrim">#88040812</Color>`. The launcher automatically applies `ModalBackdropEffect` to `MainPanel` **only while an overlay is open** (zero idle cost).
3. **Keep Readable Surfaces High-Opacity:** Use `#CC`–`#E6` for `BackgroundCard` / `BackgroundSurface`, `#ED`–`#F5` for `OverlayBackgroundPrimary`, and `#F5`–`#FC` for `SurfacePopup`.
4. **Create "Glass" via Specular Rim Borders, Not Transparency:** Use a subtle 1px `LinearGradientBrush` border (`#4DFFFFFF` top → `#1AFFFFFF` bottom) and a subtle top-edge sheen gradient (`#1FFFFFFF` at `0.0` → `#00FFFFFF` at `0.35`).
5. **Respect Content Z-Order:** In custom `ControlTemplate`s, **always** place decorative sheen/highlight `<Border>` layers **before** `PART_ContentHost` or `ContentPresenter`—never after them (otherwise the sheen paints over typed text and the caret).

---

## 4. Animations, Hover & Effect Restraint

- **Prefer color, border, and opacity transitions** (`120–200ms`, `CubicEase` / `SineEase`) over geometric scaling.
- **Avoid `ScaleTransform` on text-bearing controls in tight containers:** `MainWindow` uses `TextOptions.TextFormattingMode="Display"`, which makes scaled text visibly blurry, and scaling clips against `PlayContainer`, `Header`, `Footer`, and `ScrollViewer` bounds.
- **Effect performance budget:**
  - Always set `RenderingBias="Performance"` on custom `DropShadowEffect`s and keep `BlurRadius <= 24`.
  - **Never** apply `BlurEffect` or `DropShadowEffect` inside scrolling `ItemsControl` rows (`VersionElement`, `SkinCard`, `AccountCard`, `ComboBoxItem`).
- **Keep theme visual language uniform:** Do not override only 5 of 9 `TextBox` styles or 5 of 15 buttons—use shared tokens and `*Brush` overrides so every screen feels cohesive.

---

## 5. Pre-Flight Quality Checklist (Humans & AI Agents)

Before packaging your `.zip`, verify all 12 items:

- [ ] **All 9 `ThemePreviewCard` color keys** are defined (`AppBackground`, `BorderPrimary`, `BackgroundSurface`, `BorderSecondary`, `InputBackground`, `BackgroundAccent`, `ForegroundOnAccent`, `ForegroundPrimary`, `ForegroundSecondary`).
- [ ] **No low-alpha popups:** `SurfacePopup` alpha is `>= 0xF2` (95%).
- [ ] **No low-alpha modals:** `OverlayBackgroundPrimary` alpha is `>= 0xEB` (92%) or paired with `ModalBackdropEffect` (`Radius >= 12`) + `ModalBackdropScrim >= #80...`.
- [ ] **Bright-banner tested:** `SearchBox`, `VersionElement`, `DefaultButton` (resting + hover), and `PlayView` remain `>= 4.5:1` over a bright banner (`#D8E2EE`), not just a custom dark banner.
- [ ] **Accent & Danger CTA contrast:** `ForegroundOnAccent` on `BackgroundAccent`, `PlayButtonForeground` on `PlayButtonBackground`, and `ForegroundOnDanger` on `DangerButtonBackground` are all `>= 4.5:1`.
- [ ] **Badge icon contrast:** `BadgeIconForeground` is `>= 4.5:1` on `BackgroundAccent`, `SuccessForeground`, and `AlertForeground`.
- [ ] **Visible input & card borders:** `BorderPrimary` / `BorderSecondary` achieve `>= 3:1` separation (or clear surface luminance step).
- [ ] **Play progress bar visible:** `PlayView.ProgressBar.Style` foreground contrasts clearly against `PlayView.PlayContainer.Style` (`PlayButtonBackgroundBrush`).
- [ ] **Correct Z-order in custom templates:** No sheen/gloss `Border` sits after `PART_ContentHost` or `ContentPresenter`.
- [ ] **No scrolling shader passes:** Zero `BlurEffect` / `DropShadowEffect` on `VersionElement`, `SkinCard`, `AccountCard`, or `ComboBoxItem`.
- [ ] **Uniform controls:** All inputs, buttons, and modals share the same visual finish (no half-themed screens).
- [ ] **Root ZIP layout:** `manifest.json` (`schemaVersion: 1`, `type: "theme"`, `themeApi: 1`) and `Theme.xaml` (plus optional `Icons.xaml`) are at archive root, UTF-8 without BOM.
