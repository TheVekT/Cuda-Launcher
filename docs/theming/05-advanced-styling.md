# 05 — Advanced Styling, Security & `ControlTemplate` Contracts

Read this guide when building **Tier 2–4** themes (gradients, frosted glass, Pixel-Art, Neo-Brutalism, semantic style overrides, `Storyboard` animations, or custom `ControlTemplate`s).

---

## 1. Resource Pipeline & Runtime Rules

### 1.1. Slot Order & Custom `*Brush` / `*Effect` Preservation
`ResourceDictionarySlotManager` maintains the following `MergedDictionaries` order:
1. `Theme.Default.xaml` → `Global.xaml` → `SemanticDefaults.xaml`
2. `_themeSlot` (`Theme.xaml`)
3. `_typographyAliasSlot` (auto-aliases `GlobalFont` → `BodyFontFamily` / `HeadingFontFamily` when a legacy theme only overrides `GlobalFont`)
4. `_brushesSlot` (`Brushes.xaml` — re-instantiated so overridden `<Color>` tokens update their `<SolidColorBrush>`, **while skipping any `*Brush` key explicitly defined in `Theme.xaml`**)
5. `_effectsSlot` (`Effects.xaml` — re-instantiated so overridden `DefaultShadow*` tokens update drop shadows, **while skipping any `*Effect` key explicitly defined in `Theme.xaml`**)
6. `_themeIconsSlot` (optional bundled `Icons.xaml`)
7. `_iconPackSlot` (optional standalone Icon Pack)

This means you can directly override `*Brush` keys (e.g., `<LinearGradientBrush x:Key="PlayButtonBackgroundBrush">`) or `*Effect` keys (e.g., `<DropShadowEffect x:Key="OverlayShadowEffect" ... />`) at the root of `Theme.xaml`, and they will **not** be clobbered.

### 1.2. Clean `BasedOn` Isolation & Cascading `DynamicResource` Templates
`ResourceDictionarySlotManager` detaches the previous `_themeSlot` **before** `ThemeXamlLoader` parses an incoming `Theme.xaml` (with atomic rollback on failure). As a result:
- `BasedOn="{StaticResource AccentButtonStyle}"` and `BasedOn="{StaticResource PlayView.PlayButton.Style}"` always resolve deterministically against built-in base dictionaries—never leaking styles from a previously active theme.
- **Cascading Template Overrides (NEW):** All 10 core base `ControlTemplate`s are bound via `{DynamicResource ...}` inside `Buttons.xaml`, `Inputs.xaml`, and `ComboBoxes.xaml`. Overriding a single template key in `Theme.xaml` (e.g., `<ControlTemplate x:Key="StandardButtonTemplate" ...>` or `<ControlTemplate x:Key="DefaultTextInputTemplate" ...>`) **automatically cascades to every semantic control** that derives from that base style—no need to copy-paste 30 semantic button or input styles!

| Cascading Template Key | TargetType | Affected Controls |
| :--- | :--- | :--- |
| `StandardButtonTemplate` | `Button` | All `AccentButtonStyle`, `DefaultButtonStyle`, `OverlayDefaultButtonStyle`, `PlayView.PlayButton.Style`, modal/row buttons |
| `NavRadioButtonTemplate` | `RadioButton` | `MainWindow.NavButton.Style` (header tabs) |
| `DefaultTextInputTemplate` | `TextBox` | All modal/form text inputs (`LoginView.OfflineInput`, `AddInstanceView.NameInput`, JVM args, etc.) |
| `SearchTextBoxTemplate` | `TextBox` | `InstallationsView.SearchBox.Style` |
| `SegmentedTabTemplate` | `RadioButton` | `SettingsView.TabButton.Style`, `EditInstanceView.TabButton.Style` |
| `PointOptionRadioTemplate` | `RadioButton` | Isolation & account-type & skin-model option cards |
| `DefaultComboBoxTemplate` | `ComboBox` | `DefaultComboBox`, `OverlayComboBox`, `LoaderComboBox`, `InstanceComboBox` |
| `StandardComboBoxItemTemplate` | `ComboBoxItem` | All `ComboBoxItem` dropdown items |
| `DefaultToggleSwitchTemplate` | `CheckBox` | All settings & instance toggle switches |
| `DefaultSliderTemplate` | `Slider` | `SettingsView.Slider.Style`, `InstanceSettings.Slider.Style` (also consumes `{DynamicResource SliderThumbStyle}` and `{DynamicResource SliderRepeatButtonStyle}`) |
| `DefaultToolTipTemplate` | `ToolTip` | All implicit `ToolTip` popups (theme/icon-pack validation errors, hints) |

### 1.3. Engine Helpers & Dynamic Components Available in `Theme.xaml`
- **`helpers:BorderHelper.ClipToCornerRadius` (`bool`):** Dynamically computes and freezes (`Freeze()`) a rounded `RectangleGeometry` (uniform radii) or `StreamGeometry` (asymmetric radii) clip matching `Border.CornerRadius`. Enabled by default on `OverlayCard.Container.Style`, `MainWindow.BannerContainer.Style`, `SkinCard.Container.Style`, `ThemePreviewCard.Container.Style`, and `IconPackPreviewCard.Container.Style`.
- **`helpers:RenderingHelper.BitmapScalingMode` / `EdgeMode`:** Bridges `{DynamicResource GlobalBitmapScalingMode}` and `{DynamicResource GlobalEdgeMode}` to WPF `RenderOptions`.
- **`helpers:DoubleValue`:** `mscorlib`-free numeric resource for `<double>` tokens such as `DefaultShadow*`. Supports both `<helpers:DoubleValue Value="0" x:Key="DefaultShadowBlurRadius" />` and `{helpers:DoubleValue 0}`.
- **Sliding Tab/Nav Indicators:** `MainWindow` header nav, `SettingsView` tabs, and `EditInstanceView` tabs automatically animate a sliding indicator `<Border>` behind the active button. Customize its shape, fill, border, or glow via:
  - `MainWindow.NavIndicator.Style`
  - `SettingsView.TabIndicator.Style`
  - `EditInstanceView.TabIndicator.Style`
  - **Coordinate Origin:** Indicator `TranslateTransform` offsets are calculated from the **top-left corner** (`HorizontalAlignment="Left"`, `VerticalAlignment="Top"`). Always keep `HorizontalAlignment="Left"` and `VerticalAlignment="Top"` (or inherit via `BasedOn`) when styling `*.NavIndicator.Style` / `*.TabIndicator.Style`; `TabSlidingIndicatorBehavior` also enforces `Left`/`Top` at runtime as a safety guard.
  - *(Note: `NavRadioButtonTemplate` and `SegmentedTabTemplate` intentionally keep `Background="Transparent"` on `IsChecked="True"` so the sliding indicator shows underneath. Only set `Foreground` on checked state.)*
- **Screen Transitions (`controls:TransitioningContentControl`):** Main tab switching (`Play` / `Installations` / `Skins`) is wrapped in `MainWindow.TabsTransition.Style`, driven by `PageTransitionMode` (`None`, `Fade`, `SlideHorizontal`) and `PageTransitionDuration` (`Duration`).
- **Global Converters in `App.xaml`:** `LocalizationProxy`, `EdgeConverter`, `ImagePathConverter`, `TypeMatchConverter`, `StringFormatConverter`, `EqualConverter`, `NotEqualConverter`, `InverseBoolToVis`, `BoolToVis`, `PercentToScaleConverter`.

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
> Any other CLR namespace (including `Launcher.UI.WPF.Services`, `ViewModels`, `Stores`) or any other `assembly=` value (`mscorlib`, `System`, `System.Diagnostics.Process`, etc.) is immediately rejected by `XamlSecurityValidator`. Use `helpers:DoubleValue` instead of `sys:Double`.

### 2.2. Blacklisted Tags, Network Restrictions & Path Security
- **Blacklisted elements:** `ObjectDataProvider`, `XmlDataProvider`, `Code` (`x:Code`), `EventSetter`, `FactoryMethod`, `Arguments`, `Frame`, `WebBrowser`, `WebView2`, `MediaElement`, `SoundPlayerAction`.
- **Allowed presentation features:** `DropShadowEffect`, `BlurEffect`, `OpacityMask`, `LinearGradientBrush`, `RadialGradientBrush`, `DrawingBrush`, `ImageBrush`, `BitmapImage`, `CroppedBitmap`, `Storyboard`, all standard WPF animations & easings, `{Binding}`, `{TemplateBinding}`.
- **No External Network URIs:** `http://`, `https://`, and `ftp://` are rejected in all attribute values (outside `xmlns` declarations) and text/`CDATA` nodes across both `Theme.xaml` and `Icons.xaml`. Only local relative paths inside supported asset folders (`Fonts/`, `Images/`, `Icons/`, `Textures/`, `Assets/` + any nested subdirectories) or local `file:///` URIs are permitted.
- **Path traversal (`..`, `../`, `..\`, `%2e%2e`)** is rejected in all attributes, text nodes, and `CDATA`.

---

## 3. Animations, Storyboards & Binding Rules

- **No `ElementName` in `Theme.xaml`:** View `x:Name` scopes are inaccessible from `Application.Resources`. Use `RelativeSource={RelativeSource TemplatedParent}` or `RelativeSource={RelativeSource AncestorType=...}`.
- **`BasedOn` + Named `BeginStoryboard`/`StopStoryboard`:** In WPF, a derived `Style` cannot call `StopStoryboard` on a `BeginStoryboard Name="..."` declared in its base `Style`. Declare named storyboard pairs inside the same `Style` or inside a `ControlTemplate`, or omit `Name="..."` when `StopStoryboard` is unnecessary.
- **Avoid `VisualBrush` blur hacks & zero-radius `BlurEffect`:** Never use `VisualBrush` to fake local acrylic blur behind cards—it causes severe WPF layout/rendering stalls. Likewise, never set `<BlurEffect Radius="0" />` on `ModalBackdropEffect` or `MainWindow.BannerContainer.Style` to "disable" blur: any non-null `Effect` still forces WPF to allocate a full-window offscreen GPU render target. Use `<x:Null x:Key="ModalBackdropEffect" />` or `<Setter Property="Effect" Value="{x:Null}" />` instead.

---

## 4. Complete Reference `ControlTemplate` Contracts

Every template below can be copied directly into `Theme.xaml` (preserving required namespaces) and customized. Overriding the exact `x:Key` cascades automatically across the launcher.

### 4.1. Button (`StandardButtonTemplate`)

> [!IMPORTANT]
> **`Setter.TargetName` Restriction:** In WPF, `Setter.TargetName` inside a `ControlTemplate` can only target visual `FrameworkElement`s—**never** `ColumnDefinition` or `RowDefinition`. Declare `SharedSizeGroup="SideColumns"` directly on both side columns and bind `Grid.IsSharedSizeScope` to `helpers:ButtonHelper.BalanceText`.

```xml
<ControlTemplate TargetType="Button" x:Key="StandardButtonTemplate">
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
```

### 4.2. TextBox (`DefaultTextInputTemplate` & `SearchTextBoxTemplate`)

- **Z-Order Rule:** Any decorative sheen/gloss `<Border>` **must** precede `PART_ContentHost` so it renders *behind* typed text.

```xml
<!-- Modal & form inputs (placeholder via TemplateBinding Tag) -->
<ControlTemplate TargetType="TextBox" x:Key="DefaultTextInputTemplate">
    <Grid>
        <Border
            Background="{TemplateBinding Background}"
            BorderBrush="{TemplateBinding BorderBrush}"
            BorderThickness="{TemplateBinding BorderThickness}"
            CornerRadius="{DynamicResource DefaultCorner}"
            x:Name="border">
            <ScrollViewer
                Focusable="false"
                HorizontalScrollBarVisibility="Hidden"
                VerticalScrollBarVisibility="Hidden"
                x:Name="PART_ContentHost" />
        </Border>
        <TextBlock
            FontFamily="{TemplateBinding FontFamily}"
            FontSize="{TemplateBinding FontSize}"
            Foreground="{DynamicResource ForegroundPlaceholderBrush}"
            IsHitTestVisible="False"
            Margin="{TemplateBinding Padding}"
            Text="{TemplateBinding Tag}"
            VerticalAlignment="Center"
            Visibility="Collapsed"
            x:Name="PlaceholderText" />
    </Grid>
    <ControlTemplate.Triggers>
        <MultiTrigger>
            <MultiTrigger.Conditions>
                <Condition Property="Text" Value="" />
                <Condition Property="IsKeyboardFocused" Value="False" />
            </MultiTrigger.Conditions>
            <Setter Property="Visibility" TargetName="PlaceholderText" Value="Visible" />
        </MultiTrigger>
    </ControlTemplate.Triggers>
</ControlTemplate>

<!-- Search box (placeholder via helpers:TextBoxHelper.Placeholder) -->
<ControlTemplate TargetType="TextBox" x:Key="SearchTextBoxTemplate">
    <Border
        Background="{TemplateBinding Background}"
        BorderBrush="{TemplateBinding BorderBrush}"
        BorderThickness="{TemplateBinding BorderThickness}"
        CornerRadius="{DynamicResource DefaultCorner}"
        x:Name="border">
        <Grid>
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width="Auto" />
                <ColumnDefinition Width="*" />
            </Grid.ColumnDefinitions>
            <controls:IconPresenter
                Foreground="{DynamicResource ForegroundPrimaryBrush}"
                Grid.Column="0"
                Height="16"
                Margin="10,0"
                Source="{DynamicResource Icon.Search}"
                StrokeThickness="1"
                VerticalAlignment="Center"
                Width="16" />
            <ScrollViewer
                Focusable="False"
                Grid.Column="1"
                HorizontalAlignment="Stretch"
                Margin="{TemplateBinding Padding}"
                VerticalAlignment="Center"
                x:Name="PART_ContentHost" />
            <TextBlock
                FontFamily="{TemplateBinding FontFamily}"
                FontSize="{TemplateBinding FontSize}"
                Foreground="{DynamicResource ForegroundPlaceholderBrush}"
                Grid.Column="1"
                IsHitTestVisible="False"
                Margin="{TemplateBinding Padding}"
                Padding="2,0,0,0"
                Text="{Binding Path=(helpers:TextBoxHelper.Placeholder), RelativeSource={RelativeSource TemplatedParent}}"
                VerticalAlignment="Center"
                Visibility="Collapsed"
                x:Name="PlaceholderText" />
        </Grid>
    </Border>
    <ControlTemplate.Triggers>
        <Trigger Property="Text" Value="">
            <Setter Property="Visibility" TargetName="PlaceholderText" Value="Visible" />
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>
```

### 4.3. ComboBox (`DefaultComboBoxTemplate` & `StandardComboBoxItemTemplate`)

```xml
<ControlTemplate TargetType="{x:Type ComboBox}" x:Key="DefaultComboBoxTemplate">
    <Grid>
        <Border
            Background="{TemplateBinding Background}"
            BorderBrush="{TemplateBinding BorderBrush}"
            BorderThickness="{TemplateBinding BorderThickness}"
            CornerRadius="{DynamicResource DefaultCorner}"
            x:Name="MainBorder">
            <Grid>
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width="*" />
                    <ColumnDefinition Width="Auto" />
                </Grid.ColumnDefinitions>
                <ContentPresenter
                    Content="{TemplateBinding SelectionBoxItem}"
                    ContentStringFormat="{TemplateBinding SelectionBoxItemStringFormat}"
                    ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}"
                    Grid.Column="0"
                    HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}"
                    IsHitTestVisible="False"
                    Margin="{TemplateBinding Padding}"
                    VerticalAlignment="Center"
                    x:Name="SelectedContent" />
                <controls:IconPresenter
                    Foreground="{DynamicResource ForegroundSecondaryBrush}"
                    Grid.Column="1"
                    Height="16"
                    Margin="0,0,12,0"
                    RenderTransformOrigin="0.5,0.5"
                    Source="{DynamicResource Icon.DropDownArrow}"
                    VerticalAlignment="Center"
                    Width="16"
                    x:Name="Arrow">
                    <controls:IconPresenter.RenderTransform>
                        <RotateTransform Angle="0" />
                    </controls:IconPresenter.RenderTransform>
                </controls:IconPresenter>
            </Grid>
        </Border>

        <ToggleButton
            Background="Transparent"
            BorderThickness="{DynamicResource SecondaryBorderThickness}"
            IsChecked="{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}"
            x:Name="PART_ToggleButton">
            <ToggleButton.Template>
                <ControlTemplate TargetType="ToggleButton">
                    <Border Background="Transparent" CornerRadius="{DynamicResource DefaultCorner}" />
                </ControlTemplate>
            </ToggleButton.Template>
        </ToggleButton>

        <Popup
            AllowsTransparency="True"
            Focusable="False"
            IsOpen="{Binding IsDropDownOpen, RelativeSource={RelativeSource TemplatedParent}}"
            MaxHeight="{Binding MaxDropDownHeight, RelativeSource={RelativeSource TemplatedParent}}"
            Placement="{Binding Path=(helpers:ComboBoxHelper.PopupPlacement), RelativeSource={RelativeSource TemplatedParent}}"
            PopupAnimation="Slide"
            x:Name="PART_Popup">
            <Border
                Background="{TemplateBinding Background}"
                BorderBrush="{TemplateBinding BorderBrush}"
                BorderThickness="{TemplateBinding BorderThickness}"
                CornerRadius="{DynamicResource DefaultCorner}"
                MinWidth="{Binding ActualWidth, ElementName=MainBorder}"
                x:Name="PopupBorder">
                <ScrollViewer
                    CanContentScroll="True"
                    MaxHeight="300"
                    Style="{DynamicResource MinimalScrollViewer}"
                    VerticalScrollBarVisibility="Auto">
                    <ItemsPresenter KeyboardNavigation.DirectionalNavigation="Contained" />
                </ScrollViewer>
            </Border>
        </Popup>
    </Grid>
    <ControlTemplate.Triggers>
        <Trigger Property="IsDropDownOpen" Value="True">
            <Trigger.EnterActions>
                <BeginStoryboard>
                    <Storyboard>
                        <DoubleAnimation
                            Duration="0:0:0.2"
                            Storyboard.TargetName="Arrow"
                            Storyboard.TargetProperty="(UIElement.RenderTransform).(RotateTransform.Angle)"
                            To="180">
                            <DoubleAnimation.EasingFunction><CubicEase EasingMode="EaseOut" /></DoubleAnimation.EasingFunction>
                        </DoubleAnimation>
                    </Storyboard>
                </BeginStoryboard>
            </Trigger.EnterActions>
            <Trigger.ExitActions>
                <BeginStoryboard>
                    <Storyboard>
                        <DoubleAnimation
                            Duration="0:0:0.2"
                            Storyboard.TargetName="Arrow"
                            Storyboard.TargetProperty="(UIElement.RenderTransform).(RotateTransform.Angle)"
                            To="0">
                            <DoubleAnimation.EasingFunction><CubicEase EasingMode="EaseOut" /></DoubleAnimation.EasingFunction>
                        </DoubleAnimation>
                    </Storyboard>
                </BeginStoryboard>
            </Trigger.ExitActions>
        </Trigger>
        <Trigger Property="SelectedItem" Value="{x:Null}">
            <Setter Property="Visibility" TargetName="SelectedContent" Value="Collapsed" />
        </Trigger>
        <MultiDataTrigger>
            <MultiDataTrigger.Conditions>
                <Condition Binding="{Binding IsDropDownOpen, RelativeSource={RelativeSource Self}}" Value="True" />
                <Condition Binding="{Binding Path=(helpers:ComboBoxHelper.PopupPlacement), RelativeSource={RelativeSource Self}}" Value="Bottom" />
            </MultiDataTrigger.Conditions>
            <Setter Property="CornerRadius" TargetName="MainBorder" Value="{Binding RelativeSource={RelativeSource Self}, Converter={StaticResource EdgeConverter}, ConverterParameter=Bottom}" />
            <Setter Property="BorderThickness" TargetName="MainBorder" Value="{Binding BorderThickness, RelativeSource={RelativeSource TemplatedParent}, Converter={StaticResource EdgeConverter}, ConverterParameter=Bottom}" />
            <Setter Property="CornerRadius" TargetName="PopupBorder" Value="{Binding RelativeSource={RelativeSource Self}, Converter={StaticResource EdgeConverter}, ConverterParameter=Top}" />
            <Setter Property="BorderThickness" TargetName="PopupBorder" Value="{Binding BorderThickness, RelativeSource={RelativeSource TemplatedParent}, Converter={StaticResource EdgeConverter}, ConverterParameter=Top}" />
        </MultiDataTrigger>
        <MultiDataTrigger>
            <MultiDataTrigger.Conditions>
                <Condition Binding="{Binding IsDropDownOpen, RelativeSource={RelativeSource Self}}" Value="True" />
                <Condition Binding="{Binding Path=(helpers:ComboBoxHelper.PopupPlacement), RelativeSource={RelativeSource Self}}" Value="Top" />
            </MultiDataTrigger.Conditions>
            <Setter Property="CornerRadius" TargetName="MainBorder" Value="{Binding RelativeSource={RelativeSource Self}, Converter={StaticResource EdgeConverter}, ConverterParameter=Top}" />
            <Setter Property="BorderThickness" TargetName="MainBorder" Value="{Binding BorderThickness, RelativeSource={RelativeSource TemplatedParent}, Converter={StaticResource EdgeConverter}, ConverterParameter=Top}" />
            <Setter Property="CornerRadius" TargetName="PopupBorder" Value="{Binding RelativeSource={RelativeSource Self}, Converter={StaticResource EdgeConverter}, ConverterParameter=Bottom}" />
            <Setter Property="BorderThickness" TargetName="PopupBorder" Value="{Binding BorderThickness, RelativeSource={RelativeSource TemplatedParent}, Converter={StaticResource EdgeConverter}, ConverterParameter=Bottom}" />
        </MultiDataTrigger>
    </ControlTemplate.Triggers>
</ControlTemplate>

<ControlTemplate TargetType="ComboBoxItem" x:Key="StandardComboBoxItemTemplate">
    <Border
        Background="{TemplateBinding Background}"
        BorderBrush="{TemplateBinding BorderBrush}"
        BorderThickness="{TemplateBinding BorderThickness}"
        CornerRadius="{DynamicResource DefaultCorner}"
        Padding="{TemplateBinding Padding}"
        x:Name="PART_Border">
        <ContentPresenter HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="Center" />
    </Border>
    <ControlTemplate.Triggers>
        <Trigger Property="IsMouseOver" Value="True">
            <Setter Property="Background" TargetName="PART_Border" Value="{DynamicResource HoverBackgroundDefaultBtnBrush}" />
        </Trigger>
        <Trigger Property="IsSelected" Value="True">
            <Setter Property="Background" TargetName="PART_Border" Value="{DynamicResource BackgroundAccentBrush}" />
            <Setter Property="Foreground" Value="{DynamicResource ForegroundOnAccentBrush}" />
        </Trigger>
        <Trigger Property="IsEnabled" Value="False">
            <Setter Property="Opacity" Value="0.6" />
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>
```

### 4.4. RadioButton (`NavRadioButtonTemplate`, `SegmentedTabTemplate`, `PointOptionRadioTemplate`)

```xml
<!-- Header Navigation Tab (active background rendered by MainWindow.NavIndicator.Style) -->
<ControlTemplate TargetType="RadioButton" x:Key="NavRadioButtonTemplate">
    <Border
        Background="{TemplateBinding Background}"
        BorderBrush="{TemplateBinding BorderBrush}"
        CornerRadius="{DynamicResource DefaultCorner}"
        Padding="{TemplateBinding Padding}"
        x:Name="PART_Border">
        <StackPanel HorizontalAlignment="Center" Orientation="Horizontal" VerticalAlignment="Center">
            <controls:IconPresenter
                Foreground="{Binding Foreground, RelativeSource={RelativeSource TemplatedParent}}"
                Height="16"
                Source="{TemplateBinding Tag}"
                Width="16"
                x:Name="PART_Icon" />
            <ContentPresenter
                Margin="6,0,0,0"
                TextElement.FontSize="14"
                VerticalAlignment="Center"
                x:Name="PART_Content" />
        </StackPanel>
    </Border>
    <ControlTemplate.Triggers>
        <Trigger Property="Tag" Value="{x:Null}">
            <Setter Property="Visibility" TargetName="PART_Icon" Value="Collapsed" />
            <Setter Property="Margin" TargetName="PART_Content" Value="0" />
        </Trigger>
        <Trigger Property="IsChecked" Value="True">
            <Setter Property="Foreground" Value="{DynamicResource ForegroundOnAccentBrush}" />
        </Trigger>
        <MultiTrigger>
            <MultiTrigger.Conditions>
                <Condition Property="IsMouseOver" Value="True" />
                <Condition Property="IsChecked" Value="False" />
            </MultiTrigger.Conditions>
            <Setter Property="Background" Value="{DynamicResource HoverBackgroundNavBrush}" />
        </MultiTrigger>
    </ControlTemplate.Triggers>
</ControlTemplate>

<!-- Segmented Modal Tab (active background rendered by SettingsView/EditInstanceView TabIndicator) -->
<ControlTemplate TargetType="RadioButton" x:Key="SegmentedTabTemplate">
    <Border
        Background="{TemplateBinding Background}"
        CornerRadius="14"
        Padding="{TemplateBinding Padding}"
        x:Name="PART_Border">
        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" />
    </Border>
    <ControlTemplate.Triggers>
        <Trigger Property="IsChecked" Value="True">
            <Setter Property="Foreground" Value="{DynamicResource ForegroundOnAccentBrush}" />
            <Setter Property="FontWeight" Value="Medium" />
        </Trigger>
        <MultiTrigger>
            <MultiTrigger.Conditions>
                <Condition Property="IsMouseOver" Value="True" />
                <Condition Property="IsChecked" Value="False" />
            </MultiTrigger.Conditions>
            <Setter Property="Foreground" Value="{DynamicResource ForegroundPrimaryBrush}" />
        </MultiTrigger>
    </ControlTemplate.Triggers>
</ControlTemplate>

<!-- Radio Option with description (Tag) and RecommendedBadgeText -->
<ControlTemplate TargetType="RadioButton" x:Key="PointOptionRadioTemplate">
    <Grid Background="Transparent">
        <Grid.ColumnDefinitions>
            <ColumnDefinition Width="Auto" />
            <ColumnDefinition Width="*" />
        </Grid.ColumnDefinitions>
        <Grid Grid.Column="0" Margin="0,0,10,0" VerticalAlignment="Center">
            <Border
                BorderBrush="{DynamicResource ForegroundSecondaryBrush}"
                BorderThickness="1"
                CornerRadius="8"
                Height="16"
                Width="16"
                x:Name="OuterCircle" />
            <Ellipse
                Fill="{DynamicResource BackgroundAccentBrush}"
                Height="8"
                HorizontalAlignment="Center"
                Opacity="0"
                VerticalAlignment="Center"
                Width="8"
                x:Name="InnerDot" />
        </Grid>
        <StackPanel Grid.Column="1">
            <StackPanel Orientation="Horizontal">
                <ContentPresenter Content="{TemplateBinding Content}">
                    <ContentPresenter.Resources>
                        <Style TargetType="TextBlock">
                            <Setter Property="VerticalAlignment" Value="Center" />
                            <Setter Property="FontSize" Value="14" />
                            <Setter Property="FontFamily" Value="{DynamicResource BodyFontFamily}" />
                            <Setter Property="Foreground" Value="{DynamicResource ForegroundPrimaryBrush}" />
                        </Style>
                    </ContentPresenter.Resources>
                </ContentPresenter>
                <TextBlock
                    FontSize="13"
                    Foreground="{DynamicResource FeaturedForegroundBrush}"
                    Margin="10,0,0,0"
                    Text="{TemplateBinding helpers:RadioButtonHelper.RecommendedBadgeText}"
                    VerticalAlignment="Bottom"
                    x:Name="RecommendedBadge" />
            </StackPanel>
            <TextBlock
                FontSize="12"
                Foreground="{DynamicResource ForegroundSecondaryBrush}"
                Margin="0,2,0,0"
                Text="{TemplateBinding Tag}"
                TextWrapping="Wrap"
                x:Name="DescriptionText" />
        </StackPanel>
    </Grid>
    <ControlTemplate.Triggers>
        <Trigger Property="IsChecked" Value="True">
            <Setter Property="Opacity" TargetName="InnerDot" Value="1" />
            <Setter Property="BorderBrush" TargetName="OuterCircle" Value="{DynamicResource BackgroundAccentBrush}" />
        </Trigger>
        <Trigger Property="IsMouseOver" Value="True">
            <Setter Property="BorderBrush" TargetName="OuterCircle" Value="{DynamicResource ForegroundPrimaryBrush}" />
        </Trigger>
        <Trigger Property="Tag" Value="{x:Null}">
            <Setter Property="Visibility" TargetName="DescriptionText" Value="Collapsed" />
        </Trigger>
        <Trigger Property="Tag" Value="">
            <Setter Property="Visibility" TargetName="DescriptionText" Value="Collapsed" />
        </Trigger>
        <DataTrigger Binding="{Binding Path=(helpers:RadioButtonHelper.RecommendedBadgeText), RelativeSource={RelativeSource TemplatedParent}}" Value="">
            <Setter Property="Visibility" TargetName="RecommendedBadge" Value="Collapsed" />
        </DataTrigger>
    </ControlTemplate.Triggers>
</ControlTemplate>
```

### 4.5. Slider (`DefaultSliderTemplate`, `SliderThumbStyle`, `SliderRepeatButtonStyle`)

```xml
<ControlTemplate TargetType="{x:Type Slider}" x:Key="DefaultSliderTemplate">
    <Grid>
        <Grid.LayoutTransform>
            <ScaleTransform
                ScaleX="{Binding Path=(helpers:ScaleHelper.ScaleFactor), RelativeSource={RelativeSource TemplatedParent}}"
                ScaleY="{Binding Path=(helpers:ScaleHelper.ScaleFactor), RelativeSource={RelativeSource TemplatedParent}}" />
        </Grid.LayoutTransform>
        <Border
            Background="{TemplateBinding Background}"
            BorderBrush="{TemplateBinding BorderBrush}"
            BorderThickness="{TemplateBinding BorderThickness}"
            SnapsToDevicePixels="true"
            x:Name="BorderStyle">
            <Grid>
                <Grid.RowDefinitions>
                    <RowDefinition Height="Auto" />
                    <RowDefinition Height="Auto" MinHeight="{TemplateBinding MinHeight}" />
                    <RowDefinition Height="Auto" />
                </Grid.RowDefinitions>
                <Track Grid.Row="1" x:Name="PART_Track">
                    <Track.DecreaseRepeatButton>
                        <RepeatButton
                            Background="{DynamicResource BackgroundAccentBrush}"
                            Command="{x:Static Slider.DecreaseLarge}"
                            Style="{DynamicResource SliderRepeatButtonStyle}" />
                    </Track.DecreaseRepeatButton>
                    <Track.Thumb>
                        <Thumb Style="{DynamicResource SliderThumbStyle}" x:Name="Thumb" />
                    </Track.Thumb>
                    <Track.IncreaseRepeatButton>
                        <RepeatButton
                            Background="{DynamicResource OverlayBackgroundSurfaceBrush}"
                            Command="{x:Static Slider.IncreaseLarge}"
                            Style="{DynamicResource SliderRepeatButtonStyle}" />
                    </Track.IncreaseRepeatButton>
                </Track>
            </Grid>
        </Border>
    </Grid>
    <ControlTemplate.Triggers>
        <Trigger Property="IsEnabled" Value="false">
            <Setter Property="Opacity" TargetName="BorderStyle" Value="0.5" />
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>
```

### 4.6. ToggleSwitch (`DefaultToggleSwitchTemplate`)

```xml
<ControlTemplate TargetType="CheckBox" x:Key="DefaultToggleSwitchTemplate">
    <Grid Background="Transparent">
        <Grid.ColumnDefinitions>
            <ColumnDefinition Width="*" />
            <ColumnDefinition Width="Auto" />
        </Grid.ColumnDefinitions>
        <Grid Grid.Column="1" Height="24" Width="44" x:Name="SwitchTrack">
            <Grid.LayoutTransform>
                <ScaleTransform
                    ScaleX="{Binding Path=(helpers:ScaleHelper.ScaleFactor), RelativeSource={RelativeSource TemplatedParent}}"
                    ScaleY="{Binding Path=(helpers:ScaleHelper.ScaleFactor), RelativeSource={RelativeSource TemplatedParent}}" />
            </Grid.LayoutTransform>
            <Border Background="{DynamicResource OverlayBackgroundSurfaceBrush}" CornerRadius="12" />
            <Border Background="{DynamicResource BackgroundAccentBrush}" CornerRadius="12" Opacity="0" x:Name="ActiveTrack" />
            <Grid Height="20" HorizontalAlignment="Left" Margin="3,0,0,0" Width="20" x:Name="SwitchThumb">
                <Ellipse Fill="{DynamicResource OverlaySelectionBrush}" Stroke="{x:Null}" />
                <Grid.RenderTransform>
                    <TranslateTransform X="0" x:Name="ThumbTranslate" />
                </Grid.RenderTransform>
            </Grid>
        </Grid>
        <ContentPresenter
            Grid.Column="0"
            HorizontalAlignment="Left"
            RecognizesAccessKey="True"
            VerticalAlignment="{TemplateBinding VerticalContentAlignment}" />
        <VisualStateManager.VisualStateGroups>
            <VisualStateGroup x:Name="CheckStates">
                <VisualState x:Name="Unchecked">
                    <Storyboard>
                        <DoubleAnimation Duration="0:0:0.2" Storyboard.TargetName="ThumbTranslate" Storyboard.TargetProperty="X" To="0">
                            <DoubleAnimation.EasingFunction><CubicEase EasingMode="EaseOut" /></DoubleAnimation.EasingFunction>
                        </DoubleAnimation>
                        <DoubleAnimation Duration="0:0:0.2" Storyboard.TargetName="ActiveTrack" Storyboard.TargetProperty="Opacity" To="0" />
                    </Storyboard>
                </VisualState>
                <VisualState x:Name="Checked">
                    <Storyboard>
                        <DoubleAnimation Duration="0:0:0.2" Storyboard.TargetName="ThumbTranslate" Storyboard.TargetProperty="X" To="20">
                            <DoubleAnimation.EasingFunction><CubicEase EasingMode="EaseOut" /></DoubleAnimation.EasingFunction>
                        </DoubleAnimation>
                        <DoubleAnimation Duration="0:0:0.2" Storyboard.TargetName="ActiveTrack" Storyboard.TargetProperty="Opacity" To="1" />
                    </Storyboard>
                </VisualState>
            </VisualStateGroup>
            <VisualStateGroup x:Name="CommonStates">
                <VisualState x:Name="Normal" />
                <VisualState x:Name="MouseOver" />
                <VisualState x:Name="Pressed" />
                <VisualState x:Name="Disabled">
                    <Storyboard>
                        <DoubleAnimation Duration="0" Storyboard.TargetName="SwitchTrack" Storyboard.TargetProperty="Opacity" To="0.5" />
                    </Storyboard>
                </VisualState>
            </VisualStateGroup>
        </VisualStateManager.VisualStateGroups>
    </Grid>
</ControlTemplate>
```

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
    <Color x:Key="PlayContainerBackground">#CC0B1222</Color>
    <Color x:Key="PlayContainerBorder">#5938BDF8</Color>
    <Color x:Key="DangerButtonBackground">#DC2626</Color>
    <Color x:Key="ForegroundOnDanger">#FFFFFF</Color>
    <CornerRadius x:Key="DefaultCorner">10</CornerRadius>
    <CornerRadius x:Key="PlayButtonCorner">10</CornerRadius>
    <CornerRadius x:Key="PlayContainerCorner">12</CornerRadius>
    <Thickness x:Key="PlayContainerBorderThickness">1</Thickness>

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

---

## 6. Alternative Design System Recipes

### 6.1. Pixel-Art / Minecraft Retro Mode
Disables texture interpolation, forces crisp aliased edges, removes smooth page transitions, and pairs pixel headings with a clean monospace log font:

```xml
<ResourceDictionary
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:enums="clr-namespace:Launcher.UI.WPF.Helpers.Enums;assembly=Launcher.UI.WPF"
    xmlns:helpers="clr-namespace:Launcher.UI.WPF.Helpers;assembly=Launcher.UI.WPF"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <BitmapScalingMode x:Key="GlobalBitmapScalingMode">NearestNeighbor</BitmapScalingMode>
    <EdgeMode x:Key="GlobalEdgeMode">Aliased</EdgeMode>
    <TextFormattingMode x:Key="GlobalTextFormattingMode">Ideal</TextFormattingMode>
    <enums:TransitionMode x:Key="PageTransitionMode">None</enums:TransitionMode>

    <FontFamily x:Key="HeadingFontFamily">Fonts/#Press Start 2P</FontFamily>
    <FontFamily x:Key="BodyFontFamily">Fonts/#Silkscreen</FontFamily>
    <FontFamily x:Key="MonospaceFontFamily">Consolas</FontFamily>

    <CornerRadius x:Key="DefaultCorner">0</CornerRadius>
    <CornerRadius x:Key="SecondaryCorner">0</CornerRadius>
    <CornerRadius x:Key="PlayButtonCorner">0</CornerRadius>
    <CornerRadius x:Key="PlayContainerCorner">0</CornerRadius>
    <Thickness x:Key="DefaultBorderThickness">2</Thickness>

    <!-- Crisp 0-blur pixel drop shadow -->
    <Color x:Key="DefaultShadowColor">#000000</Color>
    <helpers:DoubleValue Value="1.0" x:Key="DefaultShadowOpacity" />
    <helpers:DoubleValue Value="3" x:Key="DefaultShadowDepth" />
    <helpers:DoubleValue Value="0" x:Key="DefaultShadowBlurRadius" />
    <helpers:DoubleValue Value="315" x:Key="DefaultShadowDirection" />
</ResourceDictionary>
```

### 6.2. Neo-Brutalism / Light Theme Hard Shadows
Combines thick ink borders, zero corner radius, directional horizontal screen transitions, and solid offset shadows without `mscorlib`:

```xml
<ResourceDictionary
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:enums="clr-namespace:Launcher.UI.WPF.Helpers.Enums;assembly=Launcher.UI.WPF"
    xmlns:helpers="clr-namespace:Launcher.UI.WPF.Helpers;assembly=Launcher.UI.WPF"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <CornerRadius x:Key="DefaultCorner">0</CornerRadius>
    <CornerRadius x:Key="SecondaryCorner">0</CornerRadius>
    <CornerRadius x:Key="PlayButtonCorner">0</CornerRadius>
    <CornerRadius x:Key="PlayContainerCorner">0</CornerRadius>
    <Thickness x:Key="DefaultBorderThickness">2</Thickness>
    <Thickness x:Key="PlayButtonBorderThickness">2</Thickness>
    <Thickness x:Key="PlayContainerBorderThickness">2</Thickness>

    <Color x:Key="DefaultShadowColor">#000000</Color>
    <helpers:DoubleValue Value="1.0" x:Key="DefaultShadowOpacity" />
    <helpers:DoubleValue Value="4" x:Key="DefaultShadowDepth" />
    <helpers:DoubleValue Value="0" x:Key="DefaultShadowBlurRadius" />
    <helpers:DoubleValue Value="315" x:Key="DefaultShadowDirection" />

    <enums:TransitionMode x:Key="PageTransitionMode">SlideHorizontal</enums:TransitionMode>
    <Duration x:Key="PageTransitionDuration">0:0:0.16</Duration>
</ResourceDictionary>
```
