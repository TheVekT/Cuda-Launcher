# 06 — Complete Semantic & Base Styles Catalog

Every key below appears **verbatim on its own row** (100% `Ctrl+F` searchable). Because application routing, visibility gates, localization, and icon `Tag`s live in Views, **243 of 247 semantic styles are pure visual (`Safe`)**.

**Risk Legend:**
- `Safe` — Pure visual setters; safe to override freely.
- `Trigger` — Contains a lightweight non-structural trigger (recommended badge text or disabled opacity).
- `Template` — Defines a `ControlTemplate` (preserve `ContentPresenter` / selection visuals if overridden).

---

## Part A: Base Styles (`Global.xaml`)

| Base Style Key | TargetType | Source Dictionary | Purpose |
| :--- | :--- | :--- | :--- |
| `AccentButtonStyle` | `Button` | `Buttons.xaml` | Primary accent CTA button (`StandardButtonTemplate`, hover/pressed opacity) |
| `DefaultButtonStyle` | `Button` | `Buttons.xaml` | Surface-filled secondary button (`StandardButtonTemplate`) |
| `OverlayDefaultButtonStyle` | `Button` | `Buttons.xaml` | Translucent button inside modal overlays |
| `NavRadioButtonStyle` | `RadioButton` | `Buttons.xaml` | Top header navigation tab button |
| `TitleBarButtonStyle` | `Button` | `Buttons.xaml` | Minimize/Maximize caption button (`Segoe MDL2 Assets`) |
| `TitleBarCloseButtonStyle` | `Button` | `Buttons.xaml` | Close caption button with danger hover |
| `UploadDropZoneStyle` | `Button` | `Buttons.xaml` | Dashed drag-and-drop upload zone |
| `GitHubButtonStyle` | `Button` | `Buttons.xaml` | About page GitHub link pill |
| `DefaultTextInputStyle` | `TextBox` | `Inputs.xaml` | Modal text input (`InputBackgroundBrush`, `Tag` placeholder, focus accent border) |
| `SearchTextBoxStyle` | `TextBox` | `Inputs.xaml` | Search input with `Icon.Search` and `TextBoxHelper.Placeholder` |
| `DefaultToggleSwitchStyle` | `CheckBox` | `Inputs.xaml` | Animated pill toggle switch |
| `SegmentedTabButtonStyle` | `RadioButton` | `Inputs.xaml` | Segmented modal tab selector |
| `PointOptionRadioStyle` | `RadioButton` | `Inputs.xaml` | Card-style radio option with description (`Tag`) and optional recommended badge |
| `DefaultSliderStyle` | `Slider` | `Inputs.xaml` | Custom track + thumb slider |
| `DefaultHyperlinkStyle` | `Hyperlink` | `Inputs.xaml` | Accent hyperlink |
| `DefaultComboBox` | `ComboBox` | `ComboBoxes.xaml` | Standard combo box (`SurfacePopupBrush` dropdown) |
| `OverlayComboBox` | `ComboBox` | `ComboBoxes.xaml` | Modal combo box (`OverlayBackgroundSurfaceBrush` trigger, `SurfacePopupBrush` dropdown) |
| `LoaderComboBox` | `ComboBox` | `ComboBoxes.xaml` | Mod loader combo box (`BasedOn OverlayComboBox`) |
| `InstanceComboBox` | `ComboBox` | `ComboBoxes.xaml` | Footer instance selector combo box |
| `ImageComboBoxItemStyle` | `ComboBoxItem` | `ComboBoxes.xaml` | Icon + text dropdown item |
| `InstanceItemContainerStyle` | `ComboBoxItem` | `ComboBoxes.xaml` | Footer instance dropdown item |
| `MoreContentExpanderStyle` | `Expander` | `Expanders.xaml` | Collapsible section with rotating `Icon.ExpanderArrow` |
| `MinimalScrollViewer` | `ScrollViewer` | `Scrollbars.xaml` | Minimal vertical/horizontal scrollbars (`8px` hit target, `4px` thumb) |
| `HorizontalScrollViewerStyle` | `ScrollViewer` | `Scrollbars.xaml` | Horizontal carousel scrollviewer |
| `ContextMenuStyle` | `ContextMenu` | `ContextMenu.xaml` | Floating menu (`SurfacePopupBrush`, padded drop shadow) |
| `{x:Type controls:OverlayCard}` | `controls:OverlayCard` | `OverlayCard.xaml` | Universal modal card frame with header/footer/skeleton/close slots |
| `{x:Type controls:TransitioningContentControl}` | `controls:TransitioningContentControl` | `Animations.xaml` | Lightweight GPU-accelerated screen transition host (`PART_ContentHost`) |

### Part A.2: Cascading Base `ControlTemplate` Keys (`DynamicResource`, 10 Keys)

Overriding any of these keys in `Theme.xaml` automatically cascades to all base and semantic styles built on them:

| Template Key | TargetType | Source Dictionary | Purpose |
| :--- | :--- | :--- | :--- |
| `StandardButtonTemplate` | `Button` | `Buttons.xaml` | Action buttons (`IconPresenter`, `ContentPresenter`, `BalanceText`, `IsLoading` spinner) |
| `NavRadioButtonTemplate` | `RadioButton` | `Buttons.xaml` | Top navigation buttons (works with `MainWindow.NavIndicator.Style`) |
| `SearchTextBoxTemplate` | `TextBox` | `Inputs.xaml` | Search input with `Icon.Search` and `TextBoxHelper.Placeholder` |
| `DefaultToggleSwitchTemplate` | `CheckBox` | `Inputs.xaml` | Animated pill toggle switch (`ScaleHelper.ScaleFactor`) |
| `SegmentedTabTemplate` | `RadioButton` | `Inputs.xaml` | Modal segmented tab buttons (works with `TabIndicator.Style`) |
| `DefaultTextInputTemplate` | `TextBox` | `Inputs.xaml` | Standard form text input (`Tag` placeholder) |
| `PointOptionRadioTemplate` | `RadioButton` | `Inputs.xaml` | Card-style radio option with description (`Tag`) and recommended badge |
| `DefaultSliderTemplate` | `Slider` | `Inputs.xaml` | Custom slider track using `{DynamicResource SliderThumbStyle}` & `{DynamicResource SliderRepeatButtonStyle}` |
| `DefaultComboBoxTemplate` | `ComboBox` | `ComboBoxes.xaml` | Standard combo box with `SurfacePopupBrush` dropdown and `EdgeConverter` |
| `StandardComboBoxItemTemplate` | `ComboBoxItem` | `ComboBoxes.xaml` | Dropdown list item template |

---

## Part B: Complete Semantic Styles Catalog (247 Keys)

### 1. `Semantic/Common.xaml` (37 Keys)

| Key | TargetType | BasedOn | Risk | Notes |
| :--- | :--- | :--- | :---: | :--- |
| `OverlayCard.Container.Style` | `Border` | — | `Safe` | Outer modal card border (`OverlayBackgroundPrimaryBrush`) |
| `OverlayCard.Title.Style` | `TextBlock` | — | `Safe` | Modal card title (`PART_Title`) |
| `OverlayCard.Subtitle.Style` | `TextBlock` | — | `Safe` | Modal card subtitle (`PART_Subtitle`) |
| `OverlayCard.CloseButton.Style` | `Button` | — | `Template` | `28×28` hit area close button (`PART_CloseButton`) |
| `OverlayCard.CloseIcon.Style` | `controls:IconPresenter` | — | `Safe` | `12×12` `Icon.Close` inside close button |
| `CustomTitleBar.Container.Style` | `Border` | — | `Safe` | Titlebar outer backdrop (`AppBackgroundBrush`) |
| `CustomTitleBar.RootGrid.Style` | `Grid` | — | `Safe` | Titlebar translucent overlay (`BackgroundTransparentBrush`) |
| `CustomTitleBar.Logo.Style` | `Image` | — | `Safe` | `18×18` launcher logo |
| `CustomTitleBar.Title.Style` | `TextBlock` | — | `Safe` | Window title typography |
| `CustomTitleBar.Button.Style` | `Button` | `TitleBarButtonStyle` | `Safe` | Minimize / Maximize caption buttons |
| `CustomTitleBar.CloseButton.Style` | `Button` | `TitleBarCloseButtonStyle` | `Safe` | Window close button |
| `Notification.ShadowLayer.Style` | `Border` | — | `Safe` | Toast drop shadow layer (`RenderingBias=Performance`) |
| `Notification.Container.Style` | `Border` | — | `Safe` | Toast card border (`BackgroundCardBrush`) |
| `Notification.ContentGrid.Style` | `Grid` | — | `Safe` | Toast icon host container |
| `Notification.VectorIcon.Style` | `controls:IconPresenter` | — | `Safe` | Info / Error notification icon styling |
| `Notification.Badge.Style` | `Border` | — | `Safe` | Circular badge container for Success / Warning toasts (`20×20`, `IconSize=12×12`) |
| `Notification.BadgeIcon.Style` | `controls:IconPresenter` | — | `Safe` | Check/Alert icon inside badge (`BadgeIconForegroundBrush`) |
| `Notification.Title.Style` | `TextBlock` | — | `Safe` | Toast heading |
| `Notification.Message.Style` | `TextBlock` | — | `Safe` | Toast body |
| `Notification.CloseButton.Style` | `Button` | — | `Template` | `24×24` hit area toast close button |
| `Notification.CloseIcon.Style` | `controls:IconPresenter` | — | `Safe` | `10×10` `Icon.Close` inside toast close button |
| `Common.ConfirmDialog.TitleContainer.Style` | `Border` | — | `Safe` | Confirm dialog header padding wrapper |
| `Common.ConfirmDialog.Title.Style` | `TextBlock` | — | `Safe` | Confirm dialog title |
| `Common.ConfirmDialog.Message.Style` | `TextBlock` | — | `Safe` | Confirm dialog body text |
| `Common.ConfirmDialog.Divider.Style` | `Border` | — | `Safe` | Horizontal divider above actions |
| `Common.ConfirmDialog.CancelButton.Style` | `Button` | `DefaultButtonStyle` | `Safe` | Cancel CTA (`Icon.Close` set in View) |
| `Common.ConfirmDialog.DeleteButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Destructive CTA (`DangerButtonBackgroundBrush` / `ForegroundOnDangerBrush`) |
| `Common.ConfirmDialog.ConfirmButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Confirm CTA (`Icon.Accept` set in View) |
| `Common.ConfirmDialog.AlertBadge.Style` | `Border` | — | `Safe` | Top-left warning badge (`AlertBackgroundBrush`) |
| `Common.ConfirmDialog.AlertIcon.Style` | `controls:IconPresenter` | — | `Safe` | `Icon.Alert` inside alert badge |
| `Common.ProgressDialog.TitleContainer.Style` | `Border` | — | `Safe` | Progress dialog header wrapper |
| `Common.ProgressDialog.Title.Style` | `TextBlock` | — | `Safe` | Progress dialog title |
| `Common.ProgressDialog.Message.Style` | `TextBlock` | — | `Safe` | Progress dialog status text |
| `Common.ProgressDialog.ProgressMask.Style` | `Border` | — | `Safe` | Rounded opacity mask for progress bar |
| `Common.ProgressDialog.ProgressBar.Style` | `ProgressBar` | — | `Safe` | Determinate/indeterminate bar |
| `Common.ProgressDialog.ProgressText.Style` | `TextBlock` | — | `Safe` | Percentage readout |
| `Common.ProgressDialog.CancelButton.Style` | `Button` | `DefaultButtonStyle` | `Safe` | Cancel operation button |

### 2. `Semantic/MainWindow.xaml` (29 Keys)

| Key | TargetType | BasedOn | Risk | Notes |
| :--- | :--- | :--- | :---: | :--- |
| `MainWindow.NavButton.Style` | `RadioButton` | `NavRadioButtonStyle` | `Safe` | Top navigation buttons (`Play`, `Installations`, `Skins`) |
| `MainWindow.NavIndicator.Style` | `Border` | — | `Safe` | Animated sliding pill behind active top navigation button |
| `MainWindow.TabsTransition.Style` | `controls:TransitioningContentControl` | — | `Safe` | Main tab transition container (`PageTransitionMode`, `PageTransitionDuration`) |
| `MainWindow.HeaderBackdrop.Style` | `Border` | — | `Safe` | Solid backing behind header (`AppBackgroundBrush`) |
| `MainWindow.Header.Style` | `Grid` | — | `Safe` | Header strip (`Height=45`) |
| `MainWindow.HeaderBorder.Style` | `Border` | — | `Safe` | Header bottom divider & padding |
| `MainWindow.LoginButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Account / Login button (text switching handled in View) |
| `MainWindow.BannerContainer.Style` | `Border` | — | `Safe` | Banner host (`Effect="{x:Null}"` by default; set `BlurEffect` for frosted glass — never `Radius="0"`) |
| `MainWindow.BannerScrim.Style` | `Border` | — | `Safe` | Gradient scrim layered over banner |
| `MainWindow.Footer.Style` | `Grid` | — | `Safe` | Bottom dock (`Height=47`) |
| `MainWindow.FooterBorder.Style` | `Border` | — | `Safe` | Footer top divider & padding |
| `MainWindow.InstanceComboBox.Style` | `ComboBox` | `InstanceComboBox` | `Safe` | Footer instance picker (`SurfacePopupBrush` dropdown) |
| `MainWindow.InstanceComboBoxItem.Style` | `ComboBoxItem` | `InstanceItemContainerStyle` | `Safe` | Instance dropdown item |
| `MainWindow.PlayButtonCompact.Style` | `Button` | `AccentButtonStyle` | `Safe` | `35×35` compact play/close button (icon state in View) |
| `MainWindow.OpenFolderButton.Style` | `Button` | `DefaultButtonStyle` | `Safe` | Footer folder button (`Icon.Folder` in View) |
| `MainWindow.FolderContextMenu.Style` | `ContextMenu` | `ContextMenuStyle` | `Safe` | Folder actions menu |
| `MainWindow.SettingsButton.Style` | `Button` | `DefaultButtonStyle` | `Safe` | Footer settings button (`Icon.Settings` in View) |
| `MainWindow.InstallationsTab.Style` | `UserControl` | — | `Safe` | Installations tab visual container (routing in View) |
| `MainWindow.PlayTab.Style` | `UserControl` | — | `Safe` | Play tab visual container (routing in View) |
| `MainWindow.SkinsTab.Style` | `UserControl` | — | `Safe` | Skins tab visual container (routing in View) |
| `MainWindow.OverlayBackdrop.Style` | `Border` | — | `Safe` | Modal scrim (`ModalBackdropScrimBrush`) |
| `MainWindow.OverlaySurface.Style` | `Border` | — | `Safe` | Modal drop-shadow caster (`OverlayBackgroundPrimaryBrush`) |
| `MainWindow.FlashOverlay.Style` | `Border` | — | `Safe` | Modal attention flash layer |
| `MainWindow.DragDropBackdrop.Style` | `Border` | — | `Safe` | Drag-drop outer scrim |
| `MainWindow.DragDropCard.Style` | `Border` | — | `Safe` | Drag-drop center card |
| `MainWindow.DragDropIcon.Style` | `controls:IconPresenter` | — | `Safe` | `Icon.Upload` in drag-drop card |
| `MainWindow.DragDropTitle.Style` | `TextBlock` | — | `Safe` | Drag-drop heading |
| `MainWindow.DragDropSubtitle.Style` | `TextBlock` | — | `Safe` | Drag-drop subtitle |
| `MainWindow.DragDropDashedBorder.Style` | `Rectangle` | — | `Safe` | Dashed outline (`StrokeDashArray="4 2"`) |

### 3. `Semantic/Instances.xaml` (73 Keys)

| Key | TargetType | BasedOn | Risk | Notes |
| :--- | :--- | :--- | :---: | :--- |
| `AddInstanceView.OverlayCard.Style` | `controls:OverlayCard` | `{x:Type controls:OverlayCard}` | `Safe` | Add Instance modal card (skeleton binding in View) |
| `AddInstanceView.Title.Style` | `TextBlock` | — | `Safe` | Wizard step heading |
| `AddInstanceView.Subtitle.Style` | `TextBlock` | — | `Safe` | Wizard step subtitle |
| `AddInstanceView.ScrollViewer.Style` | `ScrollViewer` | `MinimalScrollViewer` | `Safe` | Wizard form scrollviewer |
| `AddInstanceView.FieldLabel.Style` | `TextBlock` | — | `Safe` | Form label |
| `AddInstanceView.LoaderComboBox.Style` | `ComboBox` | `LoaderComboBox` | `Safe` | Mod loader selector |
| `AddInstanceView.LoaderComboBoxItem.Style` | `ComboBoxItem` | `ImageComboBoxItemStyle` | `Safe` | Mod loader item |
| `AddInstanceView.VersionComboBox.Style` | `ComboBox` | `OverlayComboBox` | `Safe` | Game & loader version selector |
| `AddInstanceView.LoaderExpander.Style` | `Expander` | `MoreContentExpanderStyle` | `Safe` | Loader version expander (Vanilla visibility in View) |
| `AddInstanceView.NameInput.Style` | `TextBox` | `DefaultTextInputStyle` | `Safe` | Instance name input |
| `AddInstanceView.FieldHint.Style` | `TextBlock` | — | `Safe` | Helper text |
| `AddInstanceView.IconPicker.Style` | `UserControl` | — | `Safe` | Icon picker host |
| `AddInstanceView.NextButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Step 1 → Step 2 button (`FlowDirection=RightToLeft`) |
| `AddInstanceView.IsolationCard.Style` | `Border` | — | `Safe` | Isolation options container |
| `AddInstanceView.IsolationTitle.Style` | `TextBlock` | — | `Safe` | Isolation card title |
| `AddInstanceView.IsolationDesc.Style` | `TextBlock` | — | `Safe` | Isolation card description |
| `AddInstanceView.NoIsolationRadio.Style` | `RadioButton` | `PointOptionRadioStyle` | `Trigger` | Sets optional `RecommendedBadgeText` when `IsGlobalIsolationRecommended=True` |
| `AddInstanceView.FullIsolationRadio.Style` | `RadioButton` | `PointOptionRadioStyle` | `Trigger` | Sets optional `RecommendedBadgeText` when `IsFullIsolationRecommended=True` |
| `AddInstanceView.PartialIsolationGrid.Style` | `Grid` | — | `Safe` | Partial isolation row container (visibility animation in View) |
| `AddInstanceView.PartialIsolationRadio.Style` | `RadioButton` | `PointOptionRadioStyle` | `Safe` | Partial isolation option |
| `AddInstanceView.AlertBanner.Style` | `Border` | — | `Safe` | UAC alert badge |
| `AddInstanceView.AlertIcon.Style` | `controls:IconPresenter` | — | `Safe` | `Icon.Alert` inside UAC badge |
| `AddInstanceView.AlertText.Style` | `TextBlock` | — | `Safe` | UAC alert caption |
| `AddInstanceView.Hyperlink.Style` | `Hyperlink` | `DefaultHyperlinkStyle` | `Safe` | Isolation guide link |
| `AddInstanceView.PerformanceModsToggle.Style` | `CheckBox` | `DefaultToggleSwitchStyle` | `Safe` | Auto-install Iris/Sodium switch |
| `AddInstanceView.MoreOptionsExpander.Style` | `Expander` | `MoreContentExpanderStyle` | `Safe` | Advanced settings expander |
| `AddInstanceView.BackButton.Style` | `Button` | `OverlayDefaultButtonStyle` | `Safe` | Wizard back button |
| `AddInstanceView.CreateButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Create instance CTA (`IsLoading` supported) |
| `EditInstanceView.OverlayCard.Style` | `controls:OverlayCard` | `{x:Type controls:OverlayCard}` | `Safe` | Edit Instance modal card (skeleton binding in View) |
| `EditInstanceView.TabBar.Style` | `Border` | — | `Safe` | General / Advanced tab bar track |
| `EditInstanceView.TabButton.Style` | `RadioButton` | `SegmentedTabButtonStyle` | `Safe` | Segmented tab button |
| `EditInstanceView.TabIndicator.Style` | `Border` | — | `Safe` | Animated sliding pill behind active Edit Instance tab |
| `EditInstanceView.ScrollViewer.Style` | `ScrollViewer` | `MinimalScrollViewer` | `Safe` | Form body scrollviewer |
| `EditInstanceView.FieldLabel.Style` | `TextBlock` | — | `Safe` | Form label |
| `EditInstanceView.NameInput.Style` | `TextBox` | `DefaultTextInputStyle` | `Safe` | Instance name input |
| `EditInstanceView.FieldHint.Style` | `TextBlock` | — | `Safe` | Form hint |
| `EditInstanceView.LoaderComboBox.Style` | `ComboBox` | `LoaderComboBox` | `Safe` | Read-only loader selector |
| `EditInstanceView.LoaderComboBoxItem.Style` | `ComboBoxItem` | `ImageComboBoxItemStyle` | `Safe` | Mod loader item |
| `EditInstanceView.VersionComboBox.Style` | `ComboBox` | `OverlayComboBox` | `Safe` | Version selector |
| `EditInstanceView.LoaderExpander.Style` | `Expander` | `MoreContentExpanderStyle` | `Safe` | Loader version expander (Vanilla visibility in View) |
| `EditInstanceView.IconPicker.Style` | `UserControl` | — | `Safe` | Icon picker host |
| `EditInstanceView.CancelButton.Style` | `Button` | `DefaultButtonStyle` | `Safe` | Cancel edits button |
| `EditInstanceView.SaveButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Save edits CTA |
| `InstallationsView.Title.Style` | `TextBlock` | — | `Safe` | Installations page heading |
| `InstallationsView.AddButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | New installation CTA |
| `InstallationsView.SearchBox.Style` | `TextBox` | `SearchTextBoxStyle` | `Safe` | Filter search input |
| `InstallationsView.SortComboBox.Style` | `ComboBox` | `DefaultComboBox` | `Safe` | Sort order dropdown |
| `VersionElement.Card.Style` | `Grid` | — | `Safe` | Instance list row wrapper (`Height=60`) |
| `VersionElement.Container.Style` | `Border` | — | `Safe` | Instance card border (`BackgroundCardBrush`) |
| `VersionElement.Title.Style` | `TextBlock` | — | `Safe` | Instance name |
| `VersionElement.LoaderText.Style` | `TextBlock` | — | `Safe` | Mod loader label |
| `VersionElement.MetaText.Style` | `TextBlock` | — | `Safe` | Version & last-played metadata |
| `VersionElement.ActionsPanel.Style` | `StackPanel` | — | `Safe` | Row actions container (hover fade handled in View) |
| `VersionElement.SettingsButton.Style` | `Button` | `DefaultButtonStyle` | `Safe` | Row edit button (`32×32`, `Padding=6`, макс. `IconSize=18×18`, `Icon.Settings` in View) |
| `VersionElement.DeleteButton.Style` | `Button` | `DefaultButtonStyle` | `Safe` | Row delete button (`DangerForegroundBrush`, `Icon.Trash` in View) |
| `InstanceSettings.InheritToggle.Style` | `CheckBox` | `DefaultToggleSwitchStyle` | `Safe` | Inherit global settings switch |
| `InstanceSettings.SettingsSection.Style` | `StackPanel` | — | `Trigger` | Visual `IsEnabled=False -> Opacity=0.5` |
| `InstanceSettings.SectionTitle.Style` | `TextBlock` | — | `Safe` | Settings section label |
| `InstanceSettings.Slider.Style` | `Slider` | `DefaultSliderStyle` | `Safe` | RAM slider |
| `InstanceSettings.FullscreenToggle.Style` | `CheckBox` | `DefaultToggleSwitchStyle` | `Safe` | Fullscreen switch |
| `InstanceSettings.ResolutionPanel.Style` | `StackPanel` | — | `Safe` | Resolution block (animated visibility in View) |
| `InstanceSettings.ComboBox.Style` | `ComboBox` | `OverlayComboBox` | `Safe` | Resolution & backup frequency dropdown |
| `InstanceSettings.JvmInput.Style` | `TextBox` | `DefaultTextInputStyle` | `Safe` | JVM arguments input |
| `InstanceSettings.BackupToggle.Style` | `CheckBox` | `DefaultToggleSwitchStyle` | `Safe` | Auto-backups switch |
| `InstanceSettings.BackupLabel.Style` | `TextBlock` | — | `Safe` | Backup label |
| `InstanceSettings.BackupCountInput.Style` | `TextBox` | `DefaultTextInputStyle` | `Safe` | Numeric backup limit input |
| `InstanceIconPicker.Label.Style` | `TextBlock` | — | `Safe` | Icon picker heading |
| `InstanceIconPicker.GridContainer.Style` | `Border` | — | `Safe` | Built-in icons grid container |
| `InstanceIconPicker.GridListBox.Style` | `ListBox` | — | `Safe` | Icon grid list |
| `InstanceIconPicker.GridListBoxItem.Style` | `ListBoxItem` | — | `Template` | Selectable icon tile template |
| `InstanceIconPicker.UploadDropZone.Style` | `Button` | `UploadDropZoneStyle` | `Safe` | Drag-drop custom icon button |
| `AddInstanceSkeleton.Root.Style` | `Grid` | — | `Safe` | Add Instance skeleton container (pulse animation in View) |
| `EditInstanceSkeleton.Root.Style` | `Grid` | — | `Safe` | Edit Instance skeleton container (pulse animation in View) |

### 4. `Semantic/Identity.xaml` (26 Keys)

| Key | TargetType | BasedOn | Risk | Notes |
| :--- | :--- | :--- | :---: | :--- |
| `LoginView.Title.Style` | `TextBlock` | — | `Safe` | Account manager / add account heading |
| `LoginView.Subtitle.Style` | `TextBlock` | — | `Safe` | Account modal subtitle |
| `LoginView.SelectedAccountCard.Style` | `Border` | — | `Safe` | Active account highlight card |
| `LoginView.SelectedAvatarBorder.Style` | `Border` | — | `Safe` | Circular avatar container (`32×32`, `Padding=4`, макс. `IconSize=24×24`) |
| `LoginView.SelectedAvatarIcon.Style` | `controls:IconPresenter` | — | `Safe` | `Icon.Account` inside avatar |
| `LoginView.SelectedAccountName.Style` | `TextBlock` | — | `Safe` | Active username |
| `LoginView.SelectedAccountType.Style` | `TextBlock` | — | `Safe` | Active account type (Microsoft/Offline switching in View) |
| `LoginView.SelectedBadge.Style` | `Border` | — | `Safe` | Active account checkmark circle (`BackgroundAccentBrush`) |
| `LoginView.SelectedBadgeIcon.Style` | `controls:IconPresenter` | — | `Safe` | `Icon.Accept` (`BadgeIconForegroundBrush`) |
| `LoginView.AccountListTitle.Style` | `TextBlock` | — | `Safe` | Saved accounts list header |
| `LoginView.AddAccountButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Add account CTA (`Icon.Add` in View) |
| `LoginView.AccountTypeLabel.Style` | `TextBlock` | — | `Safe` | Account type prompt |
| `LoginView.AccountTypeRadio.Style` | `RadioButton` | `PointOptionRadioStyle` | `Safe` | Microsoft / Offline radio option |
| `LoginView.MicrosoftDesc.Style` | `TextBlock` | — | `Safe` | Microsoft OAuth explanation |
| `LoginView.MicrosoftLoginButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Microsoft login CTA (`IsLoading` supported) |
| `LoginView.OfflineInput.Style` | `TextBox` | `DefaultTextInputStyle` | `Safe` | Offline username input |
| `LoginView.OfflineLoginButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Offline login CTA |
| `AccountCard.Container.Style` | `Grid` | — | `Safe` | Account row wrapper |
| `AccountCard.CardBorder.Style` | `Border` | — | `Safe` | Account row card |
| `AccountCard.AvatarBorder.Style` | `Border` | — | `Safe` | Row avatar circle (`36×36`, `Padding=4`, макс. `IconSize=28×28`) |
| `AccountCard.AvatarIcon.Style` | `controls:IconPresenter` | — | `Safe` | Row `Icon.Account` |
| `AccountCard.Username.Style` | `TextBlock` | — | `Safe` | Row username |
| `AccountCard.AccountType.Style` | `TextBlock` | — | `Safe` | Row account type |
| `AccountCard.UseButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Switch-to-account button (hover fade in View) |
| `AccountCard.OptionsButton.Style` | `Button` | `OverlayDefaultButtonStyle` | `Safe` | Account options trigger (`28×28`, `Padding=6`, макс. `IconSize=16×16`, `Icon.Dots` in View) |
| `AccountCard.ContextMenu.Style` | `ContextMenu` | `ContextMenuStyle` | `Safe` | Rename / Remove menu |

### 5. `Semantic/Config.xaml` (36 Keys)

| Key | TargetType | BasedOn | Risk | Notes |
| :--- | :--- | :--- | :---: | :--- |
| `SettingsView.TabBar.Style` | `Border` | — | `Safe` | Settings segmented tab track |
| `SettingsView.TabButton.Style` | `RadioButton` | `SegmentedTabButtonStyle` | `Safe` | General / Game / Language / Theme / About tabs |
| `SettingsView.TabIndicator.Style` | `Border` | — | `Safe` | Animated sliding pill behind active Settings tab |
| `SettingsView.ToggleSwitch.Style` | `CheckBox` | `DefaultToggleSwitchStyle` | `Safe` | Settings switches (`ScaleFactor=0.8`) |
| `SettingsView.FieldLabel.Style` | `TextBlock` | — | `Safe` | Settings field label |
| `SettingsView.FieldHint.Style` | `TextBlock` | — | `Safe` | Settings description text |
| `SettingsView.Slider.Style` | `Slider` | `DefaultSliderStyle` | `Safe` | UI Scale & RAM sliders |
| `SettingsView.ScrollViewer.Style` | `ScrollViewer` | `MinimalScrollViewer` | `Safe` | Vertical tab scrollviewer |
| `SettingsView.ResolutionPanel.Style` | `StackPanel` | — | `Safe` | Resolution block (animated visibility in View) |
| `SettingsView.ComboBox.Style` | `ComboBox` | `OverlayComboBox` | `Safe` | Resolution, backup frequency & language dropdowns |
| `SettingsView.BackupPanel.Style` | `StackPanel` | — | `Safe` | Backup block (animated visibility in View) |
| `SettingsView.BackupExpander.Style` | `Expander` | `MoreContentExpanderStyle` | `Safe` | Backup expander |
| `SettingsView.BackupLabel.Style` | `TextBlock` | — | `Safe` | Backup label |
| `SettingsView.BackupCountInput.Style` | `TextBox` | `DefaultTextInputStyle` | `Safe` | Numeric backup limit input |
| `SettingsView.JvmInput.Style` | `TextBox` | `DefaultTextInputStyle` | `Safe` | Global JVM arguments input |
| `SettingsView.ActionButton.Style` | `Button` | `OverlayDefaultButtonStyle` | `Safe` | Import / Check Updates buttons |
| `SettingsView.AlertPanel.Style` | `StackPanel` | — | `Safe` | Alert wrapper |
| `SettingsView.AlertBanner.Style` | `Border` | — | `Safe` | Alert banner container |
| `SettingsView.AlertIcon.Style` | `controls:IconPresenter` | — | `Safe` | `Icon.Alert` inside banner |
| `SettingsView.AlertText.Style` | `TextBlock` | — | `Safe` | Alert banner text |
| `SettingsView.HorizontalScrollViewer.Style` | `ScrollViewer` | `HorizontalScrollViewerStyle` | `Safe` | Theme & IconPack horizontal carousels |
| `SettingsView.AboutVersionText.Style` | `TextBlock` | — | `Safe` | Current launcher version text |
| `SettingsView.UpdateStatusText.Style` | `TextBlock` | — | `Safe` | Update status text (conditional visibility in View) |
| `SettingsView.UpdateAvailableButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Restart & update CTA |
| `SettingsView.GitHubButton.Style` | `Button` | `GitHubButtonStyle` | `Safe` | Author GitHub pill |
| `ThemePreviewCard.Container.Style` | `Border` | — | `Safe` | Theme preview card border (selection ring in View) |
| `ThemePreviewCard.PreviewSurface.Style` | `Border` | — | `Safe` | Mini surface swatch |
| `ThemePreviewCard.PreviewInput.Style` | `Border` | — | `Safe` | Mini input swatch |
| `ThemePreviewCard.PreviewAccent.Style` | `Border` | — | `Safe` | Mini accent CTA swatch |
| `ThemePreviewCard.PreviewAccentText.Style` | `TextBlock` | — | `Safe` | Mini accent button text |
| `ThemePreviewCard.Title.Style` | `TextBlock` | — | `Safe` | Theme display name |
| `ThemePreviewCard.Author.Style` | `TextBlock` | — | `Safe` | Theme author caption |
| `IconPackPreviewCard.Container.Style` | `Border` | — | `Trigger` | Icon pack card container (`Transparent` when unselected, `OverlayBackgroundSurfaceBrush` when `IsSelected=True`; selection ring in View) |
| `IconPackPreviewCard.PreviewGridBorder.Style` | `Border` | — | `Safe` | Inner 3×2 icon preview grid container (`Height=48`) |
| `IconPackPreviewCard.Title.Style` | `TextBlock` | — | `Safe` | Icon pack display name (`Auto` text handled in View) |
| `IconPackPreviewCard.Author.Style` | `TextBlock` | — | `Safe` | Icon pack author caption (`Auto` text handled in View) |

### 6. `Semantic/Game.xaml` (46 Keys)

| Key | TargetType | BasedOn | Risk | Notes |
| :--- | :--- | :--- | :---: | :--- |
| `PlayView.PlayButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Main `200×50` Play/Close CTA (`PlayButton*` tokens, state switching in View) |
| `PlayView.EditBannerButton.Style` | `Button` | `DefaultButtonStyle` | `Safe` | Edit banner icon button (`Icon.EditBanner` in View) |
| `PlayView.PlayContainer.Style` | `Border` | — | `Safe` | Floating Play dock (`PlayContainer*` tokens, decoupled from `PlayButton*`) |
| `PlayView.StatusText.Style` | `TextBlock` | — | `Safe` | Launch status text above Play button |
| `PlayView.PercentText.Style` | `TextBlock` | — | `Safe` | Launch percentage text |
| `PlayView.ProgressBar.Style` | `ProgressBar` | — | `Safe` | Launch progress bar inside `PlayContainer` |
| `CrashView.AlertBadge.Style` | `Border` | — | `Safe` | Crash header badge (`DangerBackgroundBrush`) |
| `CrashView.AlertIcon.Style` | `controls:IconPresenter` | — | `Safe` | `Icon.XCircle` (`DangerForegroundBrush`) |
| `CrashView.Title.Style` | `TextBlock` | — | `Safe` | Crash modal heading |
| `CrashView.Label.Style` | `TextBlock` | — | `Safe` | Metadata field label |
| `CrashView.ValueText.Style` | `TextBlock` | — | `Safe` | Exit code / crash path value |
| `CrashView.StackTraceBorder.Style` | `Border` | — | `Safe` | Log box container |
| `CrashView.StackTraceScrollViewer.Style` | `ScrollViewer` | `MinimalScrollViewer` | `Safe` | Log scrollviewer (`MaxHeight=300`) |
| `CrashView.StackTraceText.Style` | `TextBlock` | — | `Safe` | Stack trace text |
| `CrashView.FilePanel.Style` | `StackPanel` | — | `Safe` | Crash file row (null-visibility in View) |
| `CrashView.CopyButton.Style` | `Button` | `DefaultButtonStyle` | `Safe` | Copy log button (`Icon.Copy` in View) |
| `CrashView.CloseButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Close crash modal CTA |
| `SkinsView.AuthenticatedGrid.Style` | `Grid` | — | `Safe` | Authenticated skins container (auth gating in View) |
| `SkinsView.Card.Style` | `Border` | — | `Safe` | 3D preview & library panel cards (`BackgroundCardBrush`) |
| `SkinsView.SectionTitle.Style` | `TextBlock` | — | `Safe` | Panel section header |
| `SkinsView.AddSkinButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Add skin CTA (`Icon.Add` in View) |
| `SkinsView.SkinsScrollViewer.Style` | `ScrollViewer` | — | `Safe` | Skin cards scroll container |
| `SkinsView.OfflineGrid.Style` | `Grid` | — | `Safe` | Offline empty-state container (auth gating in View) |
| `SkinsView.OfflineIcon.Style` | `controls:IconPresenter` | — | `Safe` | `Icon.Lock` offline stub icon |
| `SkinsView.OfflineTitle.Style` | `TextBlock` | — | `Safe` | Offline stub title |
| `SkinsView.OfflineDesc.Style` | `TextBlock` | — | `Safe` | Offline stub description |
| `SkinEditorView.ScrollViewer.Style` | `ScrollViewer` | `MinimalScrollViewer` | `Safe` | Skin editor form scrollviewer |
| `SkinEditorView.FieldLabel.Style` | `TextBlock` | — | `Safe` | Form label |
| `SkinEditorView.NameInput.Style` | `TextBox` | `DefaultTextInputStyle` | `Safe` | Character name input |
| `SkinEditorView.FieldHint.Style` | `TextBlock` | — | `Safe` | Helper text |
| `SkinEditorView.PreviewImage.Style` | `Image` | — | `Safe` | Uploaded skin thumbnail (null-visibility in View) |
| `SkinEditorView.UploadButton.Style` | `Button` | `OverlayDefaultButtonStyle` | `Safe` | Upload skin button (`Icon.Upload` in View) |
| `SkinEditorView.ValidationText.Style` | `TextBlock` | — | `Safe` | Validation message (`AlertForegroundBrush`) |
| `SkinEditorView.ModelOptionRadio.Style` | `RadioButton` | `PointOptionRadioStyle` | `Safe` | Classic / Slim model radio |
| `SkinEditorView.CapesContainer.Style` | `Border` | — | `Safe` | Cape picker container |
| `SkinEditorView.CapesListBox.Style` | `ListBox` | — | `Safe` | Cape picker list |
| `SkinEditorView.CapesListBoxItem.Style` | `ListBoxItem` | — | `Template` | Selectable cape tile template |
| `SkinEditorView.CancelButton.Style` | `Button` | `DefaultButtonStyle` | `Safe` | Cancel skin edits (`Icon.Close` in View) |
| `SkinEditorView.SaveButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Save skin CTA (`Icon.Accept` in View) |
| `SkinCard.Container.Style` | `Border` | — | `Safe` | `160×225` skin card frame |
| `SkinCard.NameText.Style` | `TextBlock` | — | `Safe` | Skin display name |
| `SkinCard.VariantText.Style` | `TextBlock` | — | `Safe` | Classic / Slim subtitle |
| `SkinCard.ButtonsPanel.Style` | `Grid` | — | `Safe` | Card action bar (hover fade in View) |
| `SkinCard.ApplyButton.Style` | `Button` | `AccentButtonStyle` | `Safe` | Apply skin button |
| `SkinCard.OptionsButton.Style` | `Button` | `DefaultButtonStyle` | `Safe` | Skin context menu button (`28×28`, `Padding=6`, макс. `IconSize=16×16`, `Icon.Dots` in View) |
| `SkinCard.ContextMenu.Style` | `ContextMenu` | `ContextMenuStyle` | `Safe` | Edit / Remove menu |
