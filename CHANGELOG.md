# Changelog

## 0.3.1

1. Fixed text alignment in themes. Dates, clocks and readings were cut off or covered their labels in over a dozen themes.
2. Themes now use their own date and time format, in the language selected in the settings. This also fixes clocks that did not fit on the screen.
3. Dashboards now send only the changed parts of the image to the display.
4. Unused graphics cards are no longer read.
5. Removed the `digital` and `geforce` fonts because of their licenses. The four themes that used them now use Roboto.
6. Added the missing license texts of the bundled themes and the Fusion Pixel font.

## 0.3.0

1. Added support for my DIY laptop cooling pad. ESP32 firmware: https://github.com/sefinek/esp32-cooling-pad
2. Other improvements and bug fixes.
3. Updated dependencies to their latest versions.

## 0.2.1

1. Improved the update and install flow. Setup now waits until the previous version is fully removed, shows the progress, and records the result in its log. The language dialog is shown at every install.
2. Optimized startup and memory usage.
3. Release packages now include third-party licenses and notices.

## 0.2.0

1. Added photo screens. While Windows is locked, the display shows a photo with a clock and a small animation. An "Offline" photo appears when you stop monitoring, exit the app, or shut down Windows. The app uses a built-in cat photo until you select a photo folder.
2. Added cat speech bubbles in Polish and English, enabled by default. You can customize the captions in the Photos settings.
3. Added a second built-in dashboard layout with large disk, download and upload tiles. It is now the default.
4. Completely redesigned the settings window with a sidebar, grouped options, and a date and time preview. The Cancel button discards unsaved changes.
5. Added builds for Windows on ARM (`win-arm64`, untested). The ARM64 installer requires Windows 11.
6. Upgraded to .NET 11. The standard ZIP now requires the .NET 11 Desktop Runtime.
7. Release packages now omit fonts unused by the bundled themes. See the README for instructions on using these fonts in a custom theme.
8. Added a Windows installer that installs to Program Files by default. It requires the .NET 11 Desktop Runtime.
9. Fixed several bugs and improved error logging.
10. Prepared the app for distribution via winget.
11. Improved text readability throughout the app and added a direct release link to About when an update is available.

The installer is recommended and requires the .NET 11 Desktop Runtime. If you don't have it, you can use the portable `standalone` ZIP instead.
