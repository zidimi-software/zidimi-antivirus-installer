# Zidimi Antivirus Installer

The graphical setup wizard of **Zidimi Antivirus**. It is the program a person opens to put the
suite on a computer: it checks the machine, asks which parts should be installed, registers the
Windows services and shows what happened while it works.

![Setup wizard](screenshot/welcome.png)

---

## What it does

| Step | What happens there |
|---|---|
| 1. Welcome | What is installed, the folder of the program, and the two ways in: "Install now" and "Uninstall Zidimi Antivirus" |
| 2. System check | Windows version, administrator rights, .NET runtime, free disk space, an existing installation, the shared data folder and the package with the program files. Nothing is changed here |
| 3. Components | The four protection services, the shell extension, the right-click menu of Explorer, and whether the services start with Windows. Every switch can be turned off |
| 4. Installing | The live log of the engine, the progress bar and the stage that runs right now. The work can be cancelled |
| 5. Finished | The result, the state of every service, and the log of the run |

The "Uninstall Zidimi Antivirus" button starts the same walk through without the components step; it removes
the services, the right-click menu of Explorer, the shell extension and the program files.

The wizard does not carry the whole product with it. It carries the package of the suite
(`ZidimiAVSuite.zip`) and the few libraries it needs to run. When the installation starts, the
package is unpacked into the install folder `C:\Program Files\Zidimi\Antivirus`, the services
are registered from there and the right-click menu of Explorer points at the window of the suite
in that folder.

The wizard speaks **English** and **Vietnamese**. The sidebar has a combobox for the language:
the wizard starts in **English**, and every language is written in its own language in the list.
The theme of Windows is followed as well (light or dark), with a button next to the combobox.
When the work needs administrator rights, the wizard asks Windows for them and starts again with them.

---

## How it is built

The wizard does not do the work itself. It drives the **installer engine**, which lives in this
repository in the project `ZidimiAVInstallerEngine`: the catalogue of the services, the folders
that the installer and the suite share, the registration of the Explorer menu and of the shell
extension, and the part that puts the services on the computer.

The solution of this repository stands on its own. It references:

| Reference | What it brings |
|---|---|
| `ZidimiAVInstallerEngine` (this repository) | the engine that does the real work |
| [`zidimi-sdk`](../../zidimi-sdk) → `Zidimi.UI.Wpf` | the control suite, so the wizard looks like the window of the product |
| the framework itself | the zip support of .NET, for the package `ZidimiAVSuite.zip` |

Nothing else: the solution does **not** reference the repository of the suite. The suite is only
read at build time, to pack its program files into the package.

The command line installer `ZidimiAVKernelInstaller.exe` of the suite repository is the console
front of the same engine, so both do exactly the same thing.

The three repositories are expected next to each other:

```
D:\Data\Tailieu\Projects\CSharp\
├── zidimi-antivirus\          <- the suite
├── zidimi-antivirus-installer\ <- this repository
└── zidimi-sdk\                <- the control suite
```

### Build

The suite is built first, because the wizard installs its program files and therefore needs them
next to itself:

```powershell
# 1. the suite
cd ..\zidimi-antivirus
dotnet build ZidimiAV.sln -c Debug

# 2. this repository
cd ..\zidimi-antivirus-installer
dotnet build zidimi-antivirus-installer.slnx -c Debug
```

The build of this repository takes the program files of the suite from
`..\zidimi-antivirus\bin\<configuration>` and packs them into one file,
`ZidimiAVSuite.zip`. So `bin\debug` holds the wizard, the few libraries it needs and the
package - and nothing else. A folder somewhere else is used with:

```powershell
dotnet build zidimi-antivirus-installer.slnx -c Debug -p:ZidimiSuiteRoot="D:\somewhere\zidimi-antivirus\"
```

#### Why there is a `Directory.Build.rsp`

The wizard uses a project of the SDK, and that project is not part of this solution. When a
solution is built, MSBuild takes the configuration away from the projects it builds as references
and makes them with their own default, which is **Debug**. Without the response file in the root
of this repository, a release build would be half Debug and half Release, and the release folder
would hold libraries that were never meant to ship.

The response file keeps the configuration that was asked for all the way down the chain:

```
-p:ShouldUnsetParentConfigurationAndPlatform=false
```

### Publish

The suite is published the same way, so the two folders hold the same programs:

```powershell
cd ..\zidimi-antivirus
dotnet build ZidimiAV.sln -c Release

cd ..\zidimi-antivirus-installer
dotnet publish zidimi-antivirus-installer.slnx -c Release
```

The result is in `publish\ZidimiAVInstaller\`: the wizard, the libraries it needs and the
package `ZidimiAVSuite.zip` with the program files of the suite. That folder is the setup
package: it is small, and it installs the suite where it belongs.

---

## The command line installer

The engine also ships as a program of its own, `ZidimiAVKernelInstaller.exe`. It is part of the
suite repository, drives the same engine of this repository, and does the same work without a
window:

```powershell
ZidimiAVKernelInstaller.exe /install      # install all services next to the installer
ZidimiAVKernelInstaller.exe /uninstall    # remove the services
ZidimiAVKernelInstaller.exe /status       # show the status
ZidimiAVKernelInstaller.exe /start        # start all services
ZidimiAVKernelInstaller.exe /stop         # stop all services
ZidimiAVKernelInstaller.exe /dry-run      # preview the files that will be installed
```

---

## Layout

```
zidimi-antivirus-installer/
├── ZidimiAVInstallerEngine/            the engine - the part that does the real work
│   ├── InstallerEngine.cs              install, uninstall, start, stop, update
│   ├── ZidimiServiceCatalog.cs         the four services and what they do
│   ├── ZidimiInstallerPaths.cs         the folders the installer and the suite share
│   ├── StagedUpdateState.cs            what the updater left behind
│   ├── ExplorerContextMenu.cs          the right-click menu of Explorer
│   └── ShellExtension.cs               the shell extension of Windows
├── ZidimiAVInstaller/
│   ├── App.xaml / App.xaml.cs          the application and its theme dictionaries
│   ├── MainWindow.xaml / .cs           the window of the wizard
│   ├── Converters.cs                   the small helpers of the bindings
│   ├── Services/
│   │   ├── InstallerStrings.cs         every sentence, one block per language
│   │   ├── InstallerViewModel.cs       what the window shows
│   │   ├── SystemCheck.cs              the checks of the second step
│   │   └── ThemeManager.cs             light, dark and the theme of Windows
│   ├── Themes/Installer.xaml           the styles of the wizard
│   └── Assets/app.ico                  the icon of the program
├── screenshot/                         the pictures of the wizard
├── Directory.Build.rsp                 keeps the configuration of the build for the
│                                       projects of the SDK
└── zidimi-antivirus-installer.slnx
```
