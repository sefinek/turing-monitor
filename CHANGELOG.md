# Changelog

## 0.2.0

1. Added photo screens: a photo with a clock and a small animation while Windows is locked, and an "Offline" photo after Stop, exit or shutdown. A built-in cat photo is shown until you choose your own folder.
2. Added cat speech bubbles in Polish and English, enabled by default. You can replace them with your own texts from the Photos settings.
3. Added a second built-in dashboard layout with large disk, download and upload tiles. It is now the default.
4. Redesigned the settings window, with a sidebar, grouped options, a date and time preview, and a Cancel button that discards unsaved changes.
5. Added builds for Windows on ARM (`win-arm64`, untested).
6. Upgraded to .NET 11. The standard package now requires the .NET 11 Desktop Runtime.
7. Fonts that no bundled theme uses are no longer shipped. See the README if your own theme needs one.
8. Added a Windows installer. It includes .NET and installs into Program Files.
9. Fixed a number of bugs found in code review and improved error logging.
10. Prepared the app for publishing in winget.

The installer is recommended. For a portable ZIP, choose the `standalone` version if you do not have the .NET 11 Desktop Runtime installed.
