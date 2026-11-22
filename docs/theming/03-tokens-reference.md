# 03 — Complete Tokens Reference

All base tokens are defined in `Launcher.UI.WPF/Resources/Styles/Theme.Default.xaml`, bound to brushes in `Brushes.xaml`, and bound to elevation shadows in `Effects.xaml`.

> [!IMPORTANT]
> **Colors vs. Custom Brushes & Effects:**
> - Overriding a `<Color x:Key="Foo">` automatically updates `<SolidColorBrush x:Key="FooBrush">`.
> - Overriding a `*Brush` key directly in `Theme.xaml` (e.g., `<LinearGradientBrush x:Key="PlayButtonBackgroundBrush">`) is **preserved**—`ResourceDictionarySlotManager` removes any theme-overridden `*Brush` keys from the re-instantiated `Brushes.xaml`.
> - Similarly, overriding `DefaultShadow*` tokens automatically updates `DefaultShadowEffect`, `OverlayShadowEffect`, and `ToastShadowEffect` via `Effects.xaml`, while overriding any `*Effect` key directly in `Theme.xaml` is preserved.

---

## 1. UI Anatomy Map

```text
┌─────────────────────────────────────────────────────────────────────────┐
│ CustomTitleBar (AppBackground + BackgroundTransparent)                  │
├─────────────────────────────────────────────────────────────────────────┤
│ Header (HeaderBackdrop: AppBackground + Header: BackgroundTransparent)  │
│  [NavButtons + NavIndicator (Accent)]        [LoginButton: Accent]      │
├─────────────────────────────────────────────────────────────────────────┤
│ Main (BannerContainer [ClipToCornerRadius] + BannerScrim)               │
│  └─ TabsTransition (PageTransitionMode / PageTransitionDuration)        │
│   ├─ Installations: SearchBox (BackgroundSurface), VersionElement       │
│   │                 (BackgroundCard, BorderPrimary)                     │
│   ├─ Play: PlayContainer (PlayContainer*) & PlayButton (PlayButton*)    │
│   └─ Modals: OverlayBackdrop (ModalBackdropScrim)                       │
│              └─ OverlayCard (OverlayBackgroundPrimary, OverlayBorder,   │
│                              OverlayShadowEffect, ClipToCornerRadius)   │
│                 ├─ TabBar + TabIndicator (BackgroundAccent)             │
│                 ├─ Inputs (InputBackground, BorderSecondary/Accent)     │
│                 └─ Dropdowns & ContextMenu (SurfacePopup,               │
│                                             DefaultShadowEffect)        │
├─────────────────────────────────────────────────────────────────────────┤
│ Footer (BackgroundTransparent, BorderPrimary)                           │
│  [InstanceComboBox -> SurfacePopup]  [Play]  [Folder] [Settings]        │
└─────────────────────────────────────────────────────────────────────────┘
```

---

## 2. Color & Brush Tokens (43 Tokens)

### 2.1. Base Surfaces (5)

| Color Key | Brush Key | Default Dark | Primary Paired Foreground | UI Purpose |
| :--- | :--- | :--- | :--- | :--- |
| `AppBackground` | `AppBackgroundBrush` | `#0A0A0A` | `ForegroundPrimary` | Window backdrop, titlebar/header backing, DWM caption/dark-mode detection |
| `BackgroundSurface` | `BackgroundSurfaceBrush` | `#90171717` | `ForegroundPrimary` | Default buttons, search box, default combo boxes, drag-drop card |
| `BackgroundCard` | `BackgroundCardBrush` | `#171717` | `ForegroundPrimary`, `ForegroundSecondary` | `VersionElement`, `SkinsView.Card`, `NotificationCard` |
| `BackgroundTransparent` | `BackgroundTransparentBrush` | `#70000000` | `ForegroundPrimary` | Header/footer/titlebar translucent strip, `SkinCard`, stacktrace box |
| `BackgroundAccent` | `BackgroundAccentBrush` | `#FFFFFF` | `ForegroundOnAccent`, `BadgeIconForeground` | Accent buttons, sliding nav/tab indicators, active indicators |

### 2.2. Overlays & Popups (8)

| Color Key | Brush Key | Default Dark | Primary Paired Foreground | UI Purpose |
| :--- | :--- | :--- | :--- | :--- |
| `OverlayBackgroundPrimary` | `OverlayBackgroundPrimaryBrush` | `#171717` | `ForegroundPrimary`, `ForegroundSecondary` | Modal `OverlayCard` container & shadow backing, icon pack preview grid |
| `OverlayBackgroundSurface` | `OverlayBackgroundSurfaceBrush` | `#404040` | `ForegroundPrimary`, `OverlaySelection` | Nested overlay containers, tab bar track, switch/slider/progress tracks, skeletons |
| `OverlayBorderPrimary` | `OverlayBorderPrimaryBrush` | `#404040` | — | Borders inside modal cards & overlay buttons |
| `OverlaySelection` | `OverlaySelectionBrush` | `#A1A1A1` | — | Unchecked segmented tab text, toggle switch thumb, slider thumb |
| `OverlayButtonBackground` | `OverlayButtonBackgroundBrush` | `#0DFFFFFF` | `ForegroundPrimary` | `OverlayDefaultButtonStyle`, account/isolation cards inside modals |
| `OverlayHoverButtonBackground` | `OverlayHoverButtonBackgroundBrush` | `#16FFFFFF` | `ForegroundPrimary` | Hover state for overlay buttons and list items |
| `SurfacePopup` | `SurfacePopupBrush` | `#F51C1C1C` | `ForegroundPrimary` | **Floating `ContextMenu`s** (auto-aliases from `OverlayBackgroundPrimary` in legacy themes; ComboBox popups inherit `{TemplateBinding Background}`) |
| `ModalBackdropScrim` | `ModalBackdropScrimBrush` | `#10000000` | — | Click-to-close backdrop behind open modal overlays |

### 2.3. Typography & Foregrounds (5)

| Color Key | Brush Key | Default Dark | UI Purpose |
| :--- | :--- | :--- | :--- |
| `ForegroundPrimary` | `ForegroundPrimaryBrush` | `#FFFFFF` | Primary text and primary icons |
| `ForegroundSecondary` | `ForegroundSecondaryBrush` | `#99FFFFFF` | Subtitles, metadata, secondary icons |
| `ForegroundPlaceholder` | `ForegroundPlaceholderBrush` | `#66FFFFFF` | Input placeholders, modal/toast close icons, subtle hints |
| `ForegroundOnAccent` | `ForegroundOnAccentBrush` | `#000000` | Text and icons rendered over `BackgroundAccentBrush` |
| `BadgeIconForeground` | `BadgeIconForegroundBrush` | `#000000` | Icons rendered inside circular badges (`LoginView.SelectedBadgeIcon`, `Notification.BadgeIcon`) |

### 2.4. Borders & Focus (3)

| Color Key | Brush Key | Default Dark | UI Purpose |
| :--- | :--- | :--- | :--- |
| `BorderPrimary` | `BorderPrimaryBrush` | `#87262626` | Header/footer dividers, card borders, search box border, context menu border |
| `BorderSecondary` | `BorderSecondaryBrush` | `#80404040` | Default buttons, combo boxes, text inputs, dashed borders |
| `BorderAccent` | `BorderAccentBrush` | `#FFFFFF` | Focused text inputs, selected list items, scrollbar thumbs |

### 2.5. Interactive & Inputs (3)

| Color Key | Brush Key | Default Dark | UI Purpose |
| :--- | :--- | :--- | :--- |
| `InputBackground` | `InputBackgroundBrush` | `#1AFFFFFF` | `DefaultTextInputStyle` text boxes + `ThemePreviewCard` input swatch |
| `HoverBackgroundNav` | `HoverBackgroundNavBrush` | `#80171717` | Hover state for top navigation `NavRadioButtonStyle` |
| `HoverBackgroundDefaultBtn` | `HoverBackgroundDefaultBtnBrush` | `#80303030` | Hover state for `DefaultButtonStyle` and `ComboBoxItem` |

### 2.6. Main Play CTA & Container (6)

| Color Key | Brush Key | Default Dark | Paired With | UI Purpose |
| :--- | :--- | :--- | :--- | :--- |
| `PlayButtonBackground` | `PlayButtonBackgroundBrush` | `#FFFFFF` | `PlayButtonForeground` | Main `PlayView.PlayButton` background |
| `PlayButtonBorder` | `PlayButtonBorderBrush` | `#00000000` | — | Main `PlayView.PlayButton` border |
| `PlayButtonForeground` | `PlayButtonForegroundBrush` | `#000000` | `PlayButtonBackground` | Main `PlayView.PlayButton` text and icon |
| `PlayContainerBackground` | `PlayContainerBackgroundBrush` | `#FFFFFF` | `PlayContainerForeground` | Outer `PlayView.PlayContainer` dock background (decoupled from `PlayButtonBackground` — supports glass/dark dock with bright button or transparent frame) |
| `PlayContainerBorder` | `PlayContainerBorderBrush` | `#00000000` | — | Outer `PlayView.PlayContainer` dock border |
| `PlayContainerForeground` | `PlayContainerForegroundBrush` | `#FFFFFF` | `PlayContainerBackground` | Launch status & percentage text (`PlayView.StatusText.Style`, `PlayView.PercentText.Style`) inside `PlayContainer` |

### 2.7. Feedback & Status (12)

| Color Key | Brush Key | Default Dark | UI Purpose |
| :--- | :--- | :--- | :--- |
| `AlertBackground` | `AlertBackgroundBrush` | `#33461901` | Warning banner background |
| `AlertBorder` | `AlertBorderBrush` | `#807B3306` | Warning banner border |
| `AlertForeground` | `AlertForegroundBrush` | `#FEE685` | Warning text, icon, and notification warning badge |
| `DangerBackground` | `DangerBackgroundBrush` | `#33FF6467` | Error / crash badge surface background |
| `DangerBorder` | `DangerBorderBrush` | `#80FF6467` | Error surface border |
| `DangerForeground` | `DangerForegroundBrush` | `#FF6467` | Error/delete icons, titlebar close hover |
| `DangerButtonBackground` | `DangerButtonBackgroundBrush` | `#DC2626` | Destructive CTA fill (`Common.ConfirmDialog.DeleteButton`) |
| `ForegroundOnDanger` | `ForegroundOnDangerBrush` | `#FFFFFF` | Text & icon over `DangerButtonBackground` |
| `SuccessBackground` | `SuccessBackgroundBrush` | `#334ADE80` | Success surface background |
| `SuccessBorder` | `SuccessBorderBrush` | `#804ADE80` | Success surface border |
| `SuccessForeground` | `SuccessForegroundBrush` | `#4ADE80` | Success icon/text accent and notification success badge |
| `FeaturedForeground` | `FeaturedForegroundBrush` | `#FFD02B` | Recommended badge text in `PointOptionRadioStyle` |

---

## 3. Typography, Rendering, Structural, Shadow & Transition Tokens (25 Tokens)

### 3.1. Role-Based Typography (5)

| Key | XAML Type | Default | Purpose |
| :--- | :--- | :--- | :--- |
| `BodyFontFamily` | `FontFamily` | `Arial` | Primary UI body text across `MainWindow`, modals, inputs, labels (`Fonts/#FamilyName` for bundled fonts) |
| `HeadingFontFamily` | `FontFamily` | `Arial` | Display headings (`OverlayCard.Title`, `Notification.Title`, `InstallationsView.Title`, `AddInstanceView.Title`, `LoginView.Title`, `CrashView.Title`, `SkinsView.OfflineTitle`, `MainWindow.DragDropTitle`, `PlayView.PlayButton`) |
| `MonospaceFontFamily` | `FontFamily` | `Consolas, Courier New` | Technical inputs & diagnostics (`CrashView.StackTraceText`, `CrashView.ValueText`, `SettingsView.JvmInput`, `InstanceSettings.JvmInput`) |
| `GlobalFont` *(Legacy Fallback)* | `FontFamily` | `Arial` | Backwards-compatible fallback: if a theme overrides `GlobalFont` without specifying `BodyFontFamily` or `HeadingFontFamily`, `ResourceDictionarySlotManager` automatically aliases both to `GlobalFont` |
| `GlobalTextFormattingMode` | `TextFormattingMode` | `Display` | WPF text rendering mode (`Display` for crisp standard UI, `Ideal` for custom/pixel/geometric fonts) |

### 3.2. Global Rendering Mode (2)

| Key | XAML Type | Default | Purpose |
| :--- | :--- | :--- | :--- |
| `GlobalBitmapScalingMode` | `BitmapScalingMode` | `HighQuality` | Applied to `RootGrid` and `InstanceDataTemplate` via `helpers:RenderingHelper` (`NearestNeighbor` for sharp Pixel-Art/Minecraft retro themes) |
| `GlobalEdgeMode` | `EdgeMode` | `Unspecified` | Applied to `RootGrid` via `helpers:RenderingHelper` (`Aliased` for hard-edge pixel/retro vector geometry) |

### 3.3. Structural Metrics (9)

| Key | XAML Type | Default | Purpose |
| :--- | :--- | :--- | :--- |
| `DefaultCorner` | `CornerRadius` | `6` | Standard buttons, inputs, cards, popups, modals, nav indicator, and Win11 DWM frame rounding |
| `SecondaryCorner` | `CornerRadius` | `10` | Drag-drop card, confirm dialog alert badge |
| `PlayButtonCorner` | `CornerRadius` | `6` | Main `PlayView.PlayButton` corner radius |
| `PlayContainerCorner` | `CornerRadius` | `6` | Outer `PlayView.PlayContainer` dock corner radius |
| `DefaultBorderThickness` | `Thickness` | `1` | Standard 1px borders (raise to `2`–`3` for Neo-Brutalism) |
| `SecondaryBorderThickness` | `Thickness` | `0` | Borderless accent/CTA controls |
| `PlayButtonBorderThickness` | `Thickness` | `0` | Main `PlayView.PlayButton` border thickness |
| `PlayContainerBorderThickness` | `Thickness` | `0` | Outer `PlayView.PlayContainer` border thickness |
| `DefaultButtonIconSize` | `helpers:DoubleValue` (`double`) | `16` | Global cascading icon size (`helpers:ButtonHelper.IconSize`) for `AccentButtonStyle`, `DefaultButtonStyle`, `OverlayDefaultButtonStyle`, and all semantic buttons derived from them |
| `NavButtonsCorner` *(Legacy)* | `CornerRadius` | `20` | Deprecated / currently unused (`NavRadioButtonStyle` uses `DefaultCorner`) |

### 3.4. Shadows & Elevation (`Effects.xaml`) (6 Tokens + 3 Effect Keys)

Because `mscorlib` (`sys:Double`) is blocked in external themes by `XamlSecurityValidator`, numeric shadow tokens use `helpers:DoubleValue` (either element syntax `<helpers:DoubleValue Value="0" x:Key="..." />` or markup extension syntax `{helpers:DoubleValue 0}`).

| Key | XAML Type | Default | Purpose |
| :--- | :--- | :--- | :--- |
| `DefaultShadowColor` | `Color` | `#000000` | Drop shadow tint across ContextMenus, Modals, and Toasts |
| `DefaultShadowOpacity` | `helpers:DoubleValue` (`double`) | `0.45` | Shadow opacity (`1.0` for solid Neo-Brutalism hard shadows, `0.0` to disable) |
| `DefaultShadowDepth` | `helpers:DoubleValue` (`double`) | `4` | Shadow offset distance in DIPs |
| `DefaultShadowBlurRadius` | `helpers:DoubleValue` (`double`) | `16` | Shadow blur radius (`0` for crisp hard-edge Neo-Brutalism / Pixel-Art shadows) |
| `DefaultShadowDirection` | `helpers:DoubleValue` (`double`) | `270` | Shadow light angle in degrees (`270` = straight down, `315` = bottom-right) |
| `ModalBackdropEffect` | `Effect` (`BlurEffect` or `x:Null`) | `{x:Null}` | Optional `BlurEffect` applied to `MainPanel` while an overlay modal is open (`Radius="6".."16"` for frosted modals; leave `{x:Null}` or omit when no blur is needed — never use `BlurEffect Radius="0"`, which still allocates a full-window GPU offscreen texture) |

Derived effect keys in `Effects.xaml` (can also be overridden directly in `Theme.xaml`):
- `DefaultShadowEffect` (`ContextMenuStyle`)
- `OverlayShadowEffect` (`MainWindow.OverlaySurface.Style`, `MainWindow.DragDropCard.Style`)
- `ToastShadowEffect` (`Notification.ShadowLayer.Style`)

### 3.5. Screen Transitions (2)

| Key | XAML Type | Default | Purpose |
| :--- | :--- | :--- | :--- |
| `PageTransitionMode` | `enums:TransitionMode` | `Fade` | Transition animation when switching main tabs (`None`, `Fade`, `SlideHorizontal`) |
| `PageTransitionDuration` | `Duration` | `0:0:0.18` | Duration of main tab transitions |

---

## 4. Mandatory `ThemePreviewCard` Colors

`ThemeProvider` statically reads raw `<Color>` literals from root `Theme.xaml` (without running `XamlReader`) to render the Settings theme picker card. Missing keys default to `Transparent`, producing blank swatches. Always define all 9:

1. `AppBackground`
2. `BorderPrimary`
3. `BackgroundSurface`
4. `BorderSecondary`
5. `InputBackground`
6. `BackgroundAccent`
7. `ForegroundOnAccent`
8. `ForegroundPrimary`
9. `ForegroundSecondary`

---

## 5. Native Windows DWM Coupling (`MainWindow.xaml.cs`)

- **`AppBackground`:** RGB luminance (`< 128` = dark, `>= 128` = light) sets Windows `DWMWA_USE_IMMERSIVE_DARK_MODE`. Its RGB channels (alpha discarded) paint the native caption color (`DWMWA_CAPTION_COLOR`) and `WM_ERASEBKGND` resize fill.
- **`DefaultCorner`:** `TopLeft` maps to Windows 11 `DWMWA_WINDOW_CORNER_PREFERENCE`: `0` → square, `<= 4` → small round, `> 4` → standard round.
