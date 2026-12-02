# Politanism

![Politanism home](docs/preview.png)

![Politanism editor](docs/preview-editor.png)

A Roblox executor **interface** for Windows, written in C# on .NET Framework 4.8 with WinForms.
Dark, borderless, VS Code-ish: script sidebar, document tabs, Lua editor with colouring and line
numbers, console underneath, client panel on the right, and a Settings page that repaints the whole
shell live.

Open `Politanism.sln` in Visual Studio 2019/2022 and press F5, or from a Developer Command Prompt:

```
msbuild Politanism.sln /p:Configuration=Release
```

The exe lands in `Politanism\bin\Release\Politanism.exe`. Only .NET Framework 4.8 and Windows are
needed; nothing else is downloaded.

### Why the Visual Studio designer looks blank

There is no `.Designer.cs` file. Every control in this shell is built in code (that is the only
practical way to paint rounded buttons, a title-bar pill and a syntax-coloured editor), so opening
`MainForm.cs` in the WinForms designer shows an empty grey surface — that is expected, not a bug.
Press **F5** (or Ctrl+F5) to actually run it; the window is drawn when the program starts. If you hit
build errors, `.github/workflows/build.yml` is the exact MSBuild command CI uses, and the Actions tab
shows the compiler output.

## What it does

- **Four pages** in the title bar: Home, Editor, Console, Settings. Switch with the pill, with
  `Ctrl+1..4`, or with console commands.
- **Document tabs** — open, close, new, and switch scripts. Double-click a tab name to move between
  files; the dot means unsaved changes.
- **Lua editor** — regex syntax colouring, line-number gutter (current line in the accent colour),
  Tab inserts four spaces, auto brackets, word wrap toggle, any installed monospace font at any size.
- **Console** — timestamped, colour-coded output, filter box, and a command line:
  `/help`, `/clear`, `/theme <name>`, `/accent #hex`, `/run`, `/save`, `/new`, `/editor`,
  `/console`, `/settings`, `/clients`, `/version`.
- **Client panel** — lists running `RobloxPlayerBeta` processes, lets you select them, and shows
  attached/cold badges. `All Selected Attached`, `Kill Selected` and `Kill All` are wired to the
  list only.
- **Live themes** — Midnight, Obsidian, Futanium, Sakura, Daylight, plus six accent swatches or any
  colour via the picker. Everything is repainted at runtime, no restart.

## Making it yours

Everything the shell draws with comes from `Theme` (`Core/Theme.cs`): window, panel, border, text,
muted text, accent, accent-soft, danger, success, warning, editor, console, gutter, selection. Add a
preset by copying one of the small factory methods in `ThemePresets` and adding its name to `Names`.

Layout knobs:

- `Controls/UI.cs` — `UiButton.Radius`, paddings, `Fonts.Ui(...)` sizes.
- `Controls/Icons.cs` — every icon is hand-drawn vector, no image files; add a case and an
  `IconKind` and use it anywhere.
- `Controls/NavTabs.cs` — item width/height/gap of the top pill.
- `Pages/EditorPage.cs` — column widths (sidebar 238 px, clients 272 px), toolbar buttons, and the
  colours of the script list.

Preferences live in `%APPDATA%\Politanism\settings.ini` as plain `key=value` lines, and scripts open
from `%APPDATA%\Politanism\scripts`. Both folders are reachable from the Settings page.

Command line: `Politanism.exe --page editor --theme sakura` opens straight on a page with a theme
for that run only (handy for shortcuts; the CI screenshot uses it).

Keys: `Ctrl+N` new · `Ctrl+O` open · `Ctrl+S` save · `Ctrl+Shift+S` save as · `Ctrl+Enter`/`F5` run ·
`Ctrl+W` close tab · `Ctrl+Tab` next tab · `Ctrl+1..4` pages.

## What is not here

No injector, no DLL, no hooking, no memory access. Run and Inject print their intent to the console
and attach nothing. `EditorPage.ExecuteActive()` is the single seam: it currently echoes the
`print()` literals found in the active script and logs that the run was simulated. Point that method
(or the Inject button) at your own backend if you have one; per Roblox's terms, running scripts
inside someone else's client is a ban risk, and this project deliberately ships without it.

## Layout

```
Politanism/
  Program.cs              entry point
  MainForm.cs             borderless window, title bar, pages, status bar, shortcuts
  Core/
    AppInfo.cs            name, version, author
    Theme.cs              Theme, ThemePresets, ThemeManager
    Settings.cs           settings.ini load/save
    Workspace.cs          ScriptDocument + open/save/close
    LuaHighlighter.cs     regex tokeniser for the editor
    Log.cs                one output bus every console listens to
    Native.cs             a few user32 P/Invokes
  Controls/
    UI.cs                 ThemedControl/Panel/Label, UiButton, ToggleSwitch, SwatchButton
    Icons.cs              vector icons
    NavTabs.cs            top pill
    TabStrip.cs           document tabs
    CodeEditor.cs         RichTextBox + gutter + highlighting
    ConsoleView.cs        output, filter, prompt
    ClientPanel.cs        client list card
  Pages/
    HomePage.cs  EditorPage.cs  ConsolePage.cs  SettingsPage.cs
```
