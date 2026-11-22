# 05 — Advanced Styling, Security & `ControlTemplate` Contracts

Read this guide when building **Tier 2–4** themes (gradients, frosted glass, semantic style overrides, `Storyboard` animations, or custom `ControlTemplate`s).

---

## 1. Resource Pipeline & Runtime Rules

### 1.1. Slot Order & Custom `*Brush` Preservation
`ResourceDictionarySlotManager` maintains the following `MergedDictionaries` order:
1. `Theme.Default.xaml` → `Global.xaml` → `SemanticDefaults.xaml`
2. `_themeSlot` (`Theme.xaml`)
3. `_brushesSlot` (`Brushes.xaml` — re-instantiated so overridden `<Color>` tokens update their `<SolidColorBrush>`, **while skipping any `*Brush` key explicitly defined in `Theme.xaml`**)
4. `_themeIconsSlot` (optional bundled `Icons.xaml`)
5. `_iconPackSlot` (optional standalone Icon Pack)

This means you can directly override `*Brush` keys at the root of `Theme.xaml` with a `LinearGradientBrush` or `RadialGradientBrush` (e.g., `<LinearGradientBrush x:Key="PlayButtonBackgroundBrush">`), and it will **not** be clobbered by `Brushes.xaml`.

### 1.2. Clean `BasedOn` Isolation
`ResourceDictionarySlotManager` detaches the previous `_themeSlot` **before** `ThemeXamlLoader` parses an incoming `Theme.xaml` (with atomic rollback on failure). As a result:
- `BasedOn="{StaticResource AccentButtonStyle}"` and `BasedOn="{StaticResource PlayView.PlayButton.Style}"` always resolve deterministically against built-in base dictionaries—never leaking styles from a previously active theme.
- **Note:** Built-in `SemanticDefaults.xaml` styles derive from `Global.xaml` via `StaticResource`. Overriding `AccentButtonStyle` alone will not retroactively re-parent existing semantic styles; override `*Brush` tokens (recommended) or the target semantic styles directly.

### 1.3. Global Converters Available in `App.xaml`
`LocalizationProxy`, `EdgeConverter`, `ImagePathConverter`, `TypeMatchConverter`, `StringFormatConverter`, `EqualConverter`, `NotEqualConverter`, `InverseBoolToVis`, `BoolToVis`, `PercentToScaleConverter`.

---

## 2. Security & Namespace Whitelist (`XamlSecurityValidator`)

### 2.1. Allowed XML Namespaces in `Theme.xaml`
- `http://schemas.microsoft.com/winfx/2006/xaml/presentation`
- `http://schemas.microsoft.com/winfx/2006/xaml`
- `http://schemas.openxmlformats.org/markup-compatibility/2006`
- **Strictly 4 internal launcher CLR namespaces** (external `Theme.xaml` **must** specify `;assembly=Launcher.UI.WPF` so `ThemeXamlLoader` maps them to the runtime UI assembly):
  - `xmlns:controls="clr-namespace:Launcher.UI.WPF.Controls;assembly=Launcher.UI.WPF"`
  - `xmlns:helpers="clr-namespace:Launcher.UI.WPF.Helpers;assembly=Launcher.UI.WPF"`
  - `xmlns:localization="clr-namespace:Launcher.UI.WPF.Helpers.Localization;assembly=Launcher.UI.WPF"`
  - `xmlns:enums="clr-namespace:Launcher.UI.WPF.Helpers.Enums;assembly=Launcher.UI.WPF"`

> [!CAUTION]
> Any other CLR namespace (including `Launcher.UI.WPF.Services`, `ViewModels`, `Stores`) or any other `assembly=` value (`mscorlib`, `System`, `System.Diagnostics.Process`, etc.) is immediately rejected by `XamlSecurityValidator`.

### 2.2. Blacklisted Tags & Path Security
- **Blacklisted elements:** `ObjectDataProvider`, `XmlDataProvider`, `Code` (`x:Code`), `EventSetter`, `FactoryMethod`, `Arguments`, `Frame`, `WebBrowser`, `WebView2`, `MediaElement`.
- **Allowed presentation features:** `DropShadowEffect`, `BlurEffect`, `OpacityMask`, `VisualBrush`, `LinearGradientBrush`, `RadialGradientBrush`, `DrawingBrush`, `ImageBrush`, `Storyboard`, all standard WPF animations & easings, `{Binding}`, `{TemplateBinding}`.
- **Path traversal (`..`, `../`, `..\`, `%2e%2e`)** is rejected in all attributes, text nodes, and `CDATA`.

---

## 3. Animations, Storyboards & Binding Rules

- **No `ElementName` in `Theme.xaml`:** View `x:Name` scopes are inaccessible from `Application.Resources`. Use `RelativeSource={RelativeSource TemplatedParent}` or `RelativeSource={RelativeSource AncestorType=...}`.
- **`BasedOn` + Named `BeginStoryboard`/`StopStoryboard`:** In WPF, a derived `Style` cannot call `StopStoryboard` on a `BeginStoryboard Name="..."` declared in its base `Style`. Declare named storyboard pairs inside the same `Style` or inside a `ControlTemplate`, or omit `Name="..."` when `StopStoryboard` is unnecessary.

---

## 4. Reference `ControlTemplate` Contracts

### 4.1. Button Template (`StandardButtonTemplate`)

> [!IMPORTANT]
> **`Setter.TargetName` Restriction:** In WPF, `Setter.TargetName` inside a `ControlTemplate` can only target visual `FrameworkElement`s—**never** `ColumnDefinition` or `RowDefinition`. Declare `SharedSizeGroup="SideColumns"` directly on both side columns and bind `Grid.IsSharedSizeScope` to `helpers:ButtonHelper.BalanceText`.

```xml
<ResourceDictionary
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:controls="clr-namespace:Launcher.UI.WPF.Controls;assembly=Launcher.UI.WPF"
    xmlns:helpers="clr-namespace:Launcher.UI.WPF.Helpers;assembly=Launcher.UI.WPF"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <ControlTemplate TargetType="Button" x:Key="CustomButtonTemplate">
        <Border
            Background="{TemplateBinding Background}"
            BorderBrush="{TemplateBinding BorderBrush}"
            BorderThickness="{TemplateBinding BorderThickness}"
            CornerRadius="{Binding Path=(helpers:ButtonHelper.CornerRadius), RelativeSource={RelativeSource TemplatedParent}}"
            Padding="{TemplateBinding Padding}"
            x:Name="PART_Border">
            <Grid
                IsSharedSizeScope="{Binding Path=(helpers:ButtonHelper.BalanceText), RelativeSource={RelativeSource TemplatedParent}}"
                x:Name="RootGrid">
                <Grid.ColumnDefinitions>
                    <ColumnDefinition SharedSizeGroup="SideColumns" Width="Auto" />
                    <ColumnDefinition Width="*" />
                    <ColumnDefinition SharedSizeGroup="SideColumns" Width="Auto" />
                </Grid.ColumnDefinitions>

                <controls:IconPresenter
                    Foreground="{TemplateBinding Foreground}"
                    Grid.Column="0"
                    Height="{Binding Path=(helpers:ButtonHelper.IconSize), RelativeSource={RelativeSource TemplatedParent}}"
                    HorizontalAlignment="Center"
                    Source="{TemplateBinding Tag}"
                    VerticalAlignment="Center"
                    Width="{Binding Path=(helpers:ButtonHelper.IconSize), RelativeSource={RelativeSource TemplatedParent}}"
                    x:Name="PART_Icon" />

                <ContentPresenter
                    Grid.Column="1"
                    HorizontalAlignment="Center"
                    Margin="6,0,0,0"
                    VerticalAlignment="Center"
                    x:Name="ContentView" />

                <Viewbox
                    Grid.Column="0"
                    Grid.ColumnSpan="3"
                    Height="{Binding Path=(helpers:ButtonHelper.IconSize), RelativeSource={RelativeSource TemplatedParent}}"
                    HorizontalAlignment="Center"
                    RenderTransformOrigin="0.5,0.5"
                    VerticalAlignment="Center"
                    Visibility="Collapsed"
                    Width="{Binding Path=(helpers:ButtonHelper.IconSize), RelativeSource={RelativeSource TemplatedParent}}"
                    x:Name="LoadingSpinner">
                    <Viewbox.RenderTransform>
                        <RotateTransform Angle="0" />
                    </Viewbox.RenderTransform>
                    <controls:IconPresenter
                        Foreground="{TemplateBinding Foreground}"
                        Height="24"
                        Source="{DynamicResource Icon.Spinner}"
                        StrokeThickness="2.5"
                        Width="24" />
                </Viewbox>
            </Grid>
        </Border>

        <ControlTemplate.Triggers>
            <Trigger Property="IsEnabled" Value="False">
                <Setter Property="Opacity" Value="0.6" />
            </Trigger>
            <Trigger Property="Tag" Value="{x:Null}">
                <Setter Property="Visibility" TargetName="PART_Icon" Value="Collapsed" />
                <Setter Property="Margin" TargetName="ContentView" Value="0" />
            </Trigger>
            <Trigger Property="Content" Value="{x:Null}">
                <Setter Property="Grid.Column" TargetName="PART_Icon" Value="1" />
                <Setter Property="Visibility" TargetName="ContentView" Value="Collapsed" />
            </Trigger>
            <Trigger Property="helpers:ButtonHelper.IsLoading" Value="True">
                <Setter Property="Opacity" TargetName="PART_Icon" Value="0" />
                <Setter Property="Opacity" TargetName="ContentView" Value="0" />
                <Setter Property="Visibility" TargetName="LoadingSpinner" Value="Visible" />
                <Trigger.EnterActions>
                    <BeginStoryboard Name="SpinStoryboard">
                        <Storyboard>
                            <DoubleAnimation
                                Duration="0:0:1"
                                From="0"
                                RepeatBehavior="Forever"
                                Storyboard.TargetName="LoadingSpinner"
                                Storyboard.TargetProperty="(UIElement.RenderTransform).(RotateTransform.Angle)"
                                To="360" />
                        </Storyboard>
                    </BeginStoryboard>
                </Trigger.EnterActions>
                <Trigger.ExitActions>
                    <StopStoryboard BeginStoryboardName="SpinStoryboard" />
                </Trigger.ExitActions>
            </Trigger>
        </ControlTemplate.Triggers>
    </ControlTemplate>

</ResourceDictionary>
```

### 4.2. `TextBox` Templates (`DefaultTextInputStyle` & `SearchTextBoxStyle`)
- **`DefaultTextInputStyle`:** Reads placeholder from `{TemplateBinding Tag}`, hosts input in `<ScrollViewer x:Name="PART_ContentHost" />`, shows placeholder when `Text=""` and `IsKeyboardFocused=False`, highlights border with `BorderAccentBrush` on focus.
- **`SearchTextBoxStyle`:** Renders `Icon.Search` in Column 0, reads placeholder from `helpers:TextBoxHelper.Placeholder`, hosts input in `<ScrollViewer x:Name="PART_ContentHost" />`.
- **Z-Order Rule:** Any decorative sheen/gloss `<Border>` **must** precede `PART_ContentHost` in the visual tree so it renders *behind* typed text.

---

## 5. Verified Frosted Glass Example (Tier 2 — High Contrast, Zero Broken Controls)

```xml
<ResourceDictionary
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <!-- 1. Contrast-Safe High-Opacity Glass Palette -->
    <Color x:Key="AppBackground">#0B1020</Color>
    <Color x:Key="BackgroundSurface">#D9141E33</Color>
    <Color x:Key="BackgroundCard">#E0121B2E</Color>
    <Color x:Key="BackgroundTransparent">#99080D1A</Color>
    <Color x:Key="BackgroundAccent">#38BDF8</Color>
    <Color x:Key="OverlayBackgroundPrimary">#F2111827</Color>
    <Color x:Key="OverlayBackgroundSurface">#263348</Color>
    <Color x:Key="OverlayBorderPrimary">#4D94A3B8</Color>
    <Color x:Key="OverlaySelection">#94A3B8</Color>
    <Color x:Key="OverlayButtonBackground">#212E42</Color>
    <Color x:Key="OverlayHoverButtonBackground">#2C3C56</Color>
    <Color x:Key="SurfacePopup">#FA141C2E</Color>
    <Color x:Key="ModalBackdropScrim">#88040812</Color>
    <Color x:Key="InputBackground">#182336</Color>
    <Color x:Key="ForegroundPrimary">#F8FAFC</Color>
    <Color x:Key="ForegroundSecondary">#CBD5E1</Color>
    <Color x:Key="ForegroundPlaceholder">#94A3B8</Color>
    <Color x:Key="ForegroundOnAccent">#041E30</Color>
    <Color x:Key="BadgeIconForeground">#041E30</Color>
    <Color x:Key="BorderPrimary">#4D94A3B8</Color>
    <Color x:Key="BorderSecondary">#5994A3B8</Color>
    <Color x:Key="BorderAccent">#38BDF8</Color>
    <Color x:Key="HoverBackgroundNav">#BF1C2942</Color>
    <Color x:Key="HoverBackgroundDefaultBtn">#E621304D</Color>
    <Color x:Key="PlayButtonBackground">#38BDF8</Color>
    <Color x:Key="PlayButtonForeground">#041E30</Color>
    <Color x:Key="DangerButtonBackground">#DC2626</Color>
    <Color x:Key="ForegroundOnDanger">#FFFFFF</Color>
    <CornerRadius x:Key="DefaultCorner">10</CornerRadius>
    <CornerRadius x:Key="PlayButtonCorner">12</CornerRadius>

    <!-- 2. Genuine WPF Backdrop Blur Behind Open Modals & Banner -->
    <BlurEffect Radius="14" RenderingBias="Performance" x:Key="ModalBackdropEffect" />

    <Style TargetType="Border" x:Key="MainWindow.BannerContainer.Style">
        <Setter Property="Effect">
            <Setter.Value>
                <BlurEffect Radius="16" RenderingBias="Performance" />
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType="Border" x:Key="MainWindow.BannerScrim.Style">
        <Setter Property="Background">
            <Setter.Value>
                <LinearGradientBrush EndPoint="0.5,1" StartPoint="0.5,0">
                    <GradientStop Color="#66060B18" Offset="0.0" />
                    <GradientStop Color="#CC060B18" Offset="1.0" />
                </LinearGradientBrush>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- 3. Custom Gradient Brushes Preserved by ResourceDictionarySlotManager -->
    <LinearGradientBrush EndPoint="1,1" StartPoint="0,0" x:Key="PlayButtonBackgroundBrush">
        <GradientStop Color="#7DD3FC" Offset="0.0" />
        <GradientStop Color="#38BDF8" Offset="0.5" />
        <GradientStop Color="#60A5FA" Offset="1.0" />
    </LinearGradientBrush>

    <LinearGradientBrush EndPoint="0,1" StartPoint="0,0" x:Key="BorderPrimaryBrush">
        <GradientStop Color="#66FFFFFF" Offset="0.0" />
        <GradientStop Color="#26FFFFFF" Offset="1.0" />
    </LinearGradientBrush>

</ResourceDictionary>
```
