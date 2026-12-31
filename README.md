# Smooth Startup

Opt-in Windows startup apps for Smooth Shell sessions. Part of [Smooth Shell](https://github.com/damian5602/smooth-shell).

Runs once from Smooth Shell when Startup apps is enabled, after the desktop and bar have reported ready. This module has no interactive UI. It reads standard Run entries for the user and machine, plus EXE and LNK files in both Startup folders. It includes the 32-bit machine Run view, checks StartupApproved and skips unknown flag formats. A separate **RunOnce** switch is off by default. When enabled it handles eligible current-user RunOnce entries. Ordinary entries are removed before launch and restored if launching fails. Entries starting with `!` are removed after a successful exit if the command has not changed. Machine-wide RunOnce and unsupported entries stay untouched. Run commands must point to local absolute EXE paths. Quote paths containing spaces. Duplicate commands are filtered within the launch batch.

Scheduled tasks, packaged apps and services keep their existing launch mechanisms. The same application can still be started by another mechanism.

## Build and test

Use Windows x64 and the .NET 10 SDK. Check out [smooth-shell](https://github.com/damian5602/smooth-shell) next to this repository. The shared Kit sources compile into this executable. There is no shared runtime DLL to replace.

```powershell
dotnet publish -c Release -o artifacts -p:DebugType=None
.\artifacts\SmoothStartup.exe --self-test | Out-Null
if ($LASTEXITCODE) { throw 'Self-test failed' }
```

For independent updates, publish the executable as `SmoothStartup.exe` on this repository's stable GitHub release. The tag must match the project version, for example `v0.1.1`. The manager verifies the GitHub asset digest and executable metadata. Building does not publish a release.

GPL-3.0. See [LICENSE](LICENSE).
