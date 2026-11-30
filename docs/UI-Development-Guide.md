# UI Development Guide (`Launcher.UI.WPF`)

A short, practical workflow for adding or updating UI in Cuda Launcher without breaking custom themes, icon packs, or startup performance.

---

## The Order of Work

Follow these 5 steps whenever you build a new screen, modal, or component:

### 1. Reuse Before Creating
Before writing new styles or tokens, check what already exists:
- **Colors & metrics:** [03-tokens-reference.md](theming/03-tokens-reference.md) (`Theme.Default.xaml`, `Brushes.xaml`, `Effects.xaml`)
- **Base controls & styles:** `Global.xaml` (`Buttons.xaml`, `Inputs.xaml`, `ComboBoxes.xaml`, `Scrollbars.xaml`, `OverlayCard.xaml`)
- **Built-in helpers:**
  - `controls:OverlayCard` — frame for all modal overlays (header, footer, close button, skeleton slot)
  - `controls:IconPresenter` — renders `Icon.*` vectors & multi-color `DrawingGroup`s
  - `helpers:CachedImageHelper` — async cached thumbnails for disk images (automatically delegates `.gif` to `WpfAnimatedGif`)
  - `helpers:BorderHelper.ClipToCornerRadius="True"` — clips images/cards cleanly to dynamic `CornerRadius`
  - `behaviors:TabSlidingIndicatorBehavior` — animated sliding pill for tab/nav bars

### 2. Add Tokens Only If Needed
If an existing token doesn't fit semantically:
1. Add the base value in `Launcher.UI.WPF/Resources/Styles/Theme.Default.xaml`.
   - For `double` tokens, use `<helpers:DoubleValue Value="..." x:Key="..." />` (external themes cannot use `mscorlib`/`sys:Double`).
   - To disable a WPF `Effect` by default, use `<x:Null x:Key="..." />` — **never** `<BlurEffect Radius="0" />` (it still allocates a full-window GPU offscreen texture).
2. For `<Color>` tokens, add the matching `<SolidColorBrush>` in `Brushes.xaml`.
3. Never hardcode `#RRGGBB` colors, font names, or corner radii directly in Views.

### 3. Define Semantic Styles (`Resources/Styles/Semantic/<Domain>.xaml`)
Add styles to the matching domain file (`Common.xaml`, `Config.xaml`, `Game.xaml`, `Identity.xaml`, `Instances.xaml`, or `MainWindow.xaml`):
- **Naming:** `<ViewName>.<ElementName>.Style` (e.g., `ExportLogsView.Title.Style`).
- **Inheritance:** Derive from base styles with `BasedOn="{StaticResource AccentButtonStyle}"` (base `ControlTemplate`s use `{DynamicResource}`, so theme overrides cascade automatically).
- **Keep styles pure visual (`Safe`):** Put only colors, fonts, spacing, borders, and sizes in styles. **Never** put visibility gates, auth checks, routing, localization, or button icon `Tag`s in semantic styles—keep those in the View so themes cannot break app logic.
- **Typography roles:** Use `HeadingFontFamily` for titles/CTAs, `BodyFontFamily` for regular UI text, and `MonospaceFontFamily` for logs/JVM args/codes.
- **Button icon sizes:** Inherit `DefaultButtonIconSize` from base button styles rather than hardcoding `16`.

### 4. Build the View (`.xaml`) & Wire It Up
- Set `FontFamily="{DynamicResource BodyFontFamily}"` on the root `UserControl`.
- Always reference semantic styles with **`{DynamicResource ...}`** (never `{StaticResource ...}`), so live theme switching updates them immediately.
- Use `{localization:Loc KeyName}` for all user-visible text and `Tag="{DynamicResource Icon.*}"` for button icons.
- **Performance rules:**
  - Use `helpers:CachedImageHelper.SourcePath` + `DecodePixelWidth` instead of `gif:ImageBehavior.AnimatedSource` on lists/pickers.
  - For heavy multi-tab overlays or skeleton modals, lazy-load inactive tabs/pages into a `<Border x:Name="...Host" />` via `DataTemplate.LoadContent()` on first click (and keep them loaded). **Never** use `<ContentControl Content="{Binding}" />` with `ContentTemplate="{x:Null}"` for a ViewModel that has an implicit `DataTemplate` in `MainWindow.xaml`—it will recurse infinitely.
  - When showing a skeleton before async loading, call `await _dispatcherService.YieldToRenderAsync()` at the start of `InitializeAsync()` so the skeleton actually paints before work begins.
- Register new ViewModels in `App.xaml.cs` / `ViewModelFactory`, and add overlay `DataTemplate` mappings in `MainWindow.xaml`.

### 5. Update the Documentation (Required)
Keep the theming docs in sync in the **same PR/commit**:
- Added/renamed semantic styles → [docs/theming/06-semantic-styles-catalog.md](theming/06-semantic-styles-catalog.md) (exact key, `TargetType`, `BasedOn`, `Risk`, and container/icon size limits if tight)
- Added tokens / brushes / effects → [docs/theming/03-tokens-reference.md](theming/03-tokens-reference.md)
- Added `Icon.*` resources → [docs/theming/04-icon-packs.md](theming/04-icon-packs.md)
- Added/changed base `ControlTemplate`s or helpers → [docs/theming/05-advanced-styling.md](theming/05-advanced-styling.md)

---

## Minimal Example: Adding an `ExportLogsView` Modal

### 1. Semantic styles (`Resources/Styles/Semantic/Common.xaml`)
```xml
<Style TargetType="TextBlock" x:Key="ExportLogsView.Description.Style">
    <Setter Property="FontSize" Value="13" />
    <Setter Property="Foreground" Value="{DynamicResource ForegroundSecondaryBrush}" />
    <Setter Property="Margin" Value="0,0,0,12" />
    <Setter Property="TextWrapping" Value="Wrap" />
</Style>

<Style
    BasedOn="{StaticResource AccentButtonStyle}"
    TargetType="Button"
    x:Key="ExportLogsView.ExportButton.Style">
    <Setter Property="Height" Value="35" />
    <Setter Property="helpers:ButtonHelper.IconSize" Value="{DynamicResource DefaultButtonIconSize}" />
</Style>
```

### 2. View (`Views/Common/ExportLogsView.xaml`)
```xml
<UserControl
    Background="Transparent"
    FontFamily="{DynamicResource BodyFontFamily}"
    x:Class="Launcher.UI.WPF.Views.Common.ExportLogsView"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:controls="clr-namespace:Launcher.UI.WPF.Controls"
    xmlns:localization="clr-namespace:Launcher.UI.WPF.Helpers.Localization"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <controls:OverlayCard
        CloseCommand="{Binding CloseSelfCommand}"
        Title="{localization:Loc ExportLogs_Title}"
        Width="420">
        <StackPanel>
            <!-- Behavior & localization live in the View; visuals come from DynamicResource styles -->
            <TextBlock
                Style="{DynamicResource ExportLogsView.Description.Style}"
                Text="{localization:Loc ExportLogs_Description}" />

            <Button
                Command="{Binding ExportCommand}"
                Content="{localization:Loc ExportLogs_ActionButton}"
                Style="{DynamicResource ExportLogsView.ExportButton.Style}"
                Tag="{DynamicResource Icon.Upload}" />
        </StackPanel>
    </controls:OverlayCard>
</UserControl>
```

### 3. Docs (`docs/theming/06-semantic-styles-catalog.md`)
Add the two new keys verbatim to the `Semantic/Common.xaml` table and update the key count:
```markdown
| `ExportLogsView.Description.Style` | `TextBlock` | — | `Safe` | Export logs helper text |
| `ExportLogsView.ExportButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Primary export CTA (`Icon.Upload` in View) |
```

---

## Quick Pre-Commit Checklist

- [ ] No hardcoded colors, font names, or `BlurEffect Radius="0"` in Views or semantic styles.
- [ ] All semantic styles referenced via `{DynamicResource ...}` and kept free of business logic/visibility gates.
- [ ] New overlays use `OverlayCard`; heavy tabs/pages are lazy-loaded via `<Border>` + `DataTemplate.LoadContent()`.
- [ ] Disk thumbnails use `helpers:CachedImageHelper` instead of direct `gif:ImageBehavior.AnimatedSource`.
- [ ] Every new semantic style key, token, or icon is documented in `docs/theming/`.
- [ ] `dotnet build Launcher.UI.WPF/Launcher.UI.WPF.csproj --no-restore` finishes with **0 warnings, 0 errors**.
