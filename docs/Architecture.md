# MinecraftLauncher Architecture Cheat Sheet

> This project uses **Bounded Contexts** (domain-oriented layering), **not** academic Onion/Clean Architecture separation by I/O type.

## Dependency Graph

Strict one-way dependency chain:

```text
Launcher.UI.WPF (Presentation & Composition Root)
       │                    │
       ▼                    ▼
Launcher.Desktop      Launcher.Engine
(Desktop Services)    (Game Domain & Launch Engine)
       │                    ▲
       └────────────────────┘
```

| Project | Bounded Context / Responsibility | Project References | Key External Dependencies |
| :--- | :--- | :--- | :--- |
| **Launcher.Engine** | Minecraft domain, auth, instances, mods, launch engine | *None* | BCL, `CmlLib.Core`, `XboxAuthNet`, `FluentResults` |
| **Launcher.Desktop** | Desktop launcher services (settings, themes, localization, Discord, updates) | `Launcher.Engine` | BCL, `DiscordRichPresence` |
| **Launcher.UI.WPF** | WPF UI, MVVM, Stores, DI Composition Root | `Launcher.Engine`, `Launcher.Desktop` | `CommunityToolkit.Mvvm`, WPF, Win32 APIs |

*Note: Satellite executables (`Launcher.Updater`, `Launcher.UAC`) are isolated projects orchestrated into the `Launcher.UI.WPF` output directory at build time via `ReferenceOutputAssembly="false"`.*

---

## Bounded Context Rules

### 1. `Launcher.Engine` (Game Domain & Launch Engine)
- **Scope**: Exclusively the Minecraft lifecycle — game versions, instance management and isolation, Mojang/Microsoft accounts, Modrinth mod installation, JVM argument validation, launch option construction, and game process session management.
- **I/O Policy**: Any disk or network I/O required for Minecraft operations (reading/writing `accounts.json`, managing instance folders/saves/mods, querying Modrinth API, resolving Java runtimes, launching `javaw.exe`) is **completely legitimate here** and must stay inside `Launcher.Engine`.
- **Constraint**: Strict zero-UI and zero-desktop-shell policy; completely unaware of launcher themes, localization files, Discord RPC, or self-updates.

### 2. `Launcher.Desktop` (Desktop Client Services)
- **Scope**: Desktop launcher services unrelated to the Minecraft game process — UI settings persistence (`settings.json`), theme archive extraction and caching, launcher localization JSON parsing, drag-and-drop file type detection, skin/icon asset caching, Discord Rich Presence, and launcher update checks.
- **Contracts**: Declares its own interfaces and DTOs (`ISettingsService`, `IThemeProvider`, `ILocalizationProvider`, `IFileTypeDetector`, `IDiscordService`, etc.) consumed by `Launcher.UI.WPF`.
- **Constraint**: Strictly pure .NET (`net8.0`). Any dependency on `System.Windows`, WPF, XAML, controls, or rendering types (such as `BitmapSource`) is **strictly forbidden** — return raw paths, `Stream`, or `byte[]` instead.

### 3. `Launcher.UI.WPF` (Presentation & Composition Root)
- **Scope**: WPF Views (`.xaml`), MVVM ViewModels, reactive UI Stores, WPF-bound OS/shell services (`IFileDialogService`, `IClipboardService`, `IDispatcherService`, `IBrowserService`), UI orchestration (`IViewModelFactory`, `IGameLaunchCoordinator`), and `LocalizationProxy`.
- **Composition Root**: `App.xaml.cs` binds all DI modules (`AddGameServices()`, `AddInfrastructureConfigServices()`, `AddFilesServices()`, `AddUiServices()`, etc.) and attaches `LocalizationProxy` to `ILocalizationService`.

---

## Directory & Namespace Structure

### `Launcher.Engine` (`Launcher.Engine.*`)
- `Common/` — Shared domain enums, constants, helpers, models, and validators
- `Config/` — Core launcher paths (`ILauncherPathsService`)
- `Game/` — Game launch (`ILaunchService`, `IGameSessionManager`), Java resolution (`IJavaPathResolver`), JVM validation (`JvmArgumentsValidator`, `IJvmValidationService`)
- `Identity/` — Microsoft/Mojang/Offline auth (`IAuthService`, `IAccountStorageService`)
- `Instances/` — Instance lifecycle, backups, and file system (`IInstanceService`, `IInstanceBackupService`, `IInstanceFileSystemService`)
- `Mods/` — Modrinth integration (`IModrinthService`)
- `System/` — Platform-neutral system info and elevated symlink invocation (`ISysInfoService`, `ISymlinkService`, `IConnectivityService`)

### `Launcher.Desktop` (`Launcher.Desktop.*`)
- `Assets/` — Icons, skin/cape cache, embedded base assets extraction (`IIconsService`, `ICharacterManagerService`, `IMojangAssetCacheService`)
- `Common/` — Desktop constants and helpers
- `Config/` — Atomic UI settings persistence (`ISettingsService`)
- `Customization/` — Zip-Slip-safe theme extraction and SHA-256 caching (`IThemeProvider`)
- `Files/Detection/` — Drag-and-drop file classifier (`IFileTypeDetector`, `ParsedFileType`)
- `Integrations/` — Discord Rich Presence (`IDiscordService`)
- `Localization/` — JSON translation provider (`ILocalizationProvider`)
- `Updates/` — Launcher update checker & updater launcher (`IUpdateCheckerService`, `IUpdateLauncherService`)

### `Launcher.UI.WPF` (`Launcher.UI.WPF.*`)
- `Behaviors/`, `Controls/`, `Helpers/`, `Messages/`, `Models/`, `Resources/`, `Services/`, `Stores/`, `ViewModels/`, `Views/`

---

## Architectural Guardrails & Common Misconceptions

1. **Do NOT Move Minecraft I/O Services Out of `Launcher.Engine`**:
   - Moving `IModrinthService`, `IAccountStorageService`, or `IInstanceFileSystemService` into `Launcher.Desktop` is a **GROSS ARCHITECTURAL ERROR**. They belong to the Minecraft bounded context (`Launcher.Engine`), regardless of performing HTTP requests or disk I/O.
2. **What Belongs in `Launcher.Desktop`**:
   - Move only operations that are needed by the **desktop launcher shell** (settings, themes, localization files, Discord RPC, update checks) and do **not** depend on WPF or UI types.
3. **Zero WPF in `Launcher.Desktop` & `Launcher.Engine`**:
   - Never reference `System.Windows`, XAML, or `BitmapSource` outside `Launcher.UI.WPF`.
4. **Modular DI Registration**:
   - Each module defines an `IServiceCollection` extension method (`AddGameServices()`, `AddFilesServices()`, etc.); `App.xaml.cs` only invokes these top-level registration methods.
5. **Reliable Offline Fallback**:
   - Probe `IConnectivityService` before networking, use local caches, and never silently swallow critical storage/network exceptions when required local files are missing.
