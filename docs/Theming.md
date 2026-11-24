# Cuda Launcher — Theming & Icon Packs Guide

Create custom **Themes** (`.zip`) and **Icon Packs** (`.zip` or `.xaml`) for `Launcher.UI.WPF` without modifying application code.

> [!TIP]
> **Start at Tier 1.** Over 90% of polished themes only override **Color, Font, and Structural Tokens** (~50 lines of XAML). Drop to Tier 2–4 only when you specifically need custom gradients, frosted glass, or bespoke control templates.

---

## Customization Tiers

| Tier | What You Override | Best For | Fragility |
| :--- | :--- | :--- | :--- |
| **Tier 1 — Tokens** | `<Color>`, `<FontFamily>`, `<CornerRadius>`, `<Thickness>`, `ModalBackdropEffect` | Dark/light palettes, brand themes, custom fonts & banners | Lowest (safest) |
| **Tier 2 — Brushes & Surfaces** | `*Brush` keys (e.g. `LinearGradientBrush`), `MainWindow.BannerContainer.Style`, `MainWindow.BannerScrim.Style`, `Safe` semantic styles | Frosted glass, subtle gradients, specular rims | Low |
| **Tier 3 — Control Styling** | Semantic styles with `BasedOn` + `Storyboard` transitions | Custom button hover effects, card styling | Medium |
| **Tier 4 — Custom `ControlTemplate`s** | `StandardButtonTemplate`, `DefaultTextInputStyle`, `SearchTextBoxStyle` | Complete control redesigns | High |

---

## Reading Map — Read Only What You Need

| Your Goal | Read These Docs | You Can Skip |
| :--- | :--- | :--- |
| **Color, Font & Radius Theme (Tier 1)** | [01 Quick Start](theming/01-quick-start.md), [02 Design Guidelines](theming/02-design-guidelines.md), [03 Tokens Reference](theming/03-tokens-reference.md) | `04`, `05`, `06` |
| **Icon Pack (Standalone or Bundled)** | [04 Icon Packs](theming/04-icon-packs.md) | `02`, `03`, `05`, `06` |
| **Gradients, Frosted Glass & Targeted Styles (Tier 2)** | `01`, `02`, `03`, [05 Advanced Styling](theming/05-advanced-styling.md) + `Safe` styles in [06 Catalog](theming/06-semantic-styles-catalog.md) | `ControlTemplate` contracts |
| **Custom `ControlTemplate`s & Animations (Tier 3–4)** | [02 Design Guidelines](theming/02-design-guidelines.md), [05 Advanced Styling](theming/05-advanced-styling.md), [06 Catalog](theming/06-semantic-styles-catalog.md) | — |
| **Adding New Launcher UI (Contributors)** | [UI Development Guide](UI-Development-Guide.md) | — |

---

## Architecture TL;DR

1. **Slot Pipeline (`MergedDictionaries`):** Resources resolve from last to first:
   `Theme.Default.xaml` → `Global.xaml` → `SemanticDefaults.xaml` → **`_themeSlot` (`Theme.xaml`)** → **`_brushesSlot` (`Brushes.xaml`)** → **`_themeIconsSlot` (theme `Icons.xaml`)** → **`_iconPackSlot` (standalone Icon Pack)**.
2. **Colors & Brushes:** Overriding a `<Color x:Key="...">` automatically updates its `<SolidColorBrush x:Key="...Brush">`. Explicitly overriding a `*Brush` key (for example with a `<LinearGradientBrush>`) is **preserved**—`Brushes.xaml` skips any key already defined in your `Theme.xaml`.
3. **Pure Visual Semantic Layer:** Application routing, visibility gates, auth states, localization, and button icons live in Views, so overriding semantic styles in `Theme.xaml` will not break launcher behavior.
4. **Local Assembly Aliasing:** External `Theme.xaml` files referencing launcher helpers/controls use `;assembly=Launcher.UI.WPF`; `ThemeXamlLoader` maps it locally at load time.
5. **Security Sandbox:** Every `Theme.xaml` and `Icons.xaml` is validated with `XamlSecurityValidator` (`XmlReader`, `DtdProcessing.Prohibit`, zero type instantiation) before `XamlReader.Load`.
