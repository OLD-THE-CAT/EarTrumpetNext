# Changelog

## 3.1.0 — EarTrumpet Next
- 34 languages: English, Russian and all 32 translations of the original are back, completed with every setting EarTrumpet Next added (Settings > Appearance > Language). Each language is listed under its own name with its code (DE, JA…); Same as Windows, the default, takes the language of Windows when there is a translation for it and English otherwise. Many old translations were corrected along the way, most of all the phrases of Actions. If something reads wrong in your language, please open an issue
- Actions (Settings > Actions) are on for everyone: hotkeys and automation, built from "When → Only if → Do" ("when Ctrl+Alt+1 is pressed, make the headphones the default device", "when a game starts, lower the browser's volume"). Redesigned in the Windows 11 style: a list of actions, each opened on its own page and saved as you edit it, and import and export of actions. Fixed: opening Actions created an empty, unsaved action by itself (File-New-Project/EarTrumpet#834, #1647); an action stopped finding its device after Windows changed the device's ID (#1712); actions reacting to the default device changing could set each other off endlessly until EarTrumpet crashed (#1720); importing the same file twice duplicated the actions, and their hotkeys clashed (#1775); the hotkey of a deleted or changed action stayed taken until a restart
- Drag an app onto another device to move it there, in the mixer and in the expanded volume window, the same as picking the device in the app's menu; apps of microphones too, between microphones. Dropped on the default device, the app follows the default device again
- Volume of new apps (Settings > Community settings, off by default): an app EarTrumpet sees for the first time starts at the volume you set instead of 100%; apps it already knows keep the volume Windows remembers for them
- New tray icon: By device type, showing speakers, headphones, a headset or a display, wherever the sound goes; muted, it shows the crossed-out speaker
- Fixed the tray icon lagging one step behind when only mute changed
- The tray icon menu: the playback devices moved into a Default output device submenu, next to a new Default microphone submenu; every item has an icon; Volume mixer and Settings are named without "EarTrumpet Next"; the Windows Legacy submenu can be turned off (Settings > Community settings)
- Also change the communications device (Settings > Community settings, off by default): a device picked in the tray icon menu also becomes the communications device, which Discord, Teams and Zoom use for calls; for speakers and microphones alike
- The volume step: how much one mouse wheel notch and the volume shortcuts change the volume, 1 to 100% (2% by default), separately for sound and for microphones (Settings > Mouse settings)
- On the logarithmic scale one mouse wheel notch now changes the volume by the same step everywhere (the step from Settings > Mouse settings, 2% of the scale by default): it used to be 0.2 dB on the tray icon and the sliders but 2 dB with the wheel outside the window and the volume shortcuts
- Fixed touchpads and smooth-scrolling mouse wheels changing the volume in jumps: the volume now changes once per whole notch, however the wheel reports it
- An app assigned to a device that is unplugged shows that device in its Move menu, marked "not connected", instead of showing no device at all
- In the Windows 11 style the speaker and microphone icons of devices are the ones Windows 11 shows, drawn as smoothly as in Windows Settings > Sound; in the Windows 10 style the volume window and the mixer have square corners, as in Windows 10
- Screen readers: Narrator now names every toggle, list, slider and shortcut box in Settings (by the title of its card), reads the whole microphones column of the volume window, and reads the volume in dB on the logarithmic scale

## 3.0.1 — EarTrumpet Next
- Fixed app volume sliders jumping to the end and showing NaN for a moment while being dragged on the logarithmic scale (also reported for the original EarTrumpet as File-New-Project/EarTrumpet#1859)
- An app at zero volume shows the bottom of the logarithmic scale instead of -∞
- Fixed the per-channel levels of a device being read wrong on the logarithmic scale after the volume changed (EarTrumpet keeps them internally; there are no balance sliders yet)

## 3.0.0 — EarTrumpet Next (modified build by OLD_THE_CAT)
- Renamed to EarTrumpet Next: window titles, the About page, the tray tooltip and the file's properties (the file is still EarTrumpet.exe, so the startup shortcut and portable folders keep working)
- English and Russian only, chosen in Settings > Appearance > Language: Same as Windows (the default: Russian on a Russian Windows, English on any other), Русский or English. It applies after a restart, which the Restart button under the list does. The original's other translations are left out of the build, as they don't cover the new settings; the download has 269 files instead of 508
- New welcome window in the Windows 11 style (Mica, light or dark), with a gallery of six slides that change by themselves every 5 seconds (paused under the mouse; arrows, dots and the arrow keys to go through them). The slides are screenshots of made-up devices and apps, in English and Russian; the old Windows 10 window and its animated GIF are gone
- For screenshots: EARTRUMPET_DEMO=1 shows made-up devices and apps instead of the real ones (nothing is changed in Windows), EARTRUMPET_LANGUAGE=ru or en picks the language regardless of the setting (see COMPILING.md)
- Removed error reporting (Bugsnag) and its switch on the About page and in the welcome window: EarTrumpet Next sends nothing anywhere (see PRIVACY.md)
- The website, feedback and privacy policy links lead to EarTrumpet Next's repository (github.com/OLD-THE-CAT/EarTrumpetNext)
- Replaced "Use the legacy EarTrumpet icon" with a choice of the notification area icon (Settings > Appearance), each shown with its icon: the Windows 11 speaker (default), a filled speaker (both follow the volume and mute), headphones with sound, a sound wave, colored headphones, a colored megaphone, colored sliders and the classic EarTrumpet icon (Fluent UI System Icons, MIT), drawn at the exact tray size; the monochrome ones are drawn as bold as in the Settings list (lines of 4/3 px per 16 px of icon size instead of 1 px). The Windows speaker in the tray is now the same outline speaker Settings shows, instead of the older speaker icons from Windows (SndVolSSO.dll, still used if drawing fails). Whoever had the legacy icon on keeps it; the colored horn was replaced, and whoever had it gets the Windows speaker
- Fixed the mouse cursor stuttering while the app/device popup was open: the blurred window behind it was re-blurred on every frame of the peak meters (one CPU core at 100%, which also held up the global mouse wheel hook). It is now blurred once when the popup opens (about 11% instead of 100%); same in the mixer
- Less CPU while the volume window is open and sound is playing: the level meters of playback devices and microphones now move together on one clock, about 20 times a second instead of two separate 30 per second timers; a step is skipped while the window is still drawing the previous one, the meters only change when they move by a whole pixel, and the volume scale setting is no longer read from the registry on every step. With every meter moving, about a quarter less CPU (measured 16.7% → 12.4% of one core)
- About page: the "Modified by OLD_THE_CAT" credit moved to the right of the app card, next to OLD_THE_CAT's logo; the version is shown as major.minor.patch
- Added microphones to the volume flyout: recording devices and the apps using them, with their own volume, mute and level meters
- Added a setting to show or hide the microphones (Settings > Community settings)
- Added "Microphones in a separate column" under it: the volume window becomes two columns wide, playback devices on the left and recording devices on the right (off by default). The long default device name of the collapsed list is trimmed instead of widening the left column and pushing the right one out of the window
- Windows 11 style for the mixer window: Mica (or the chosen window background), Windows 11 caption buttons, thin scroll bars and device cards
- The window background (Settings > Appearance: Mica, Mica Alt, Acrylic or solid) now also applies to the volume window, so all three windows look the same; before, the volume window always had its own acrylic. On Windows 11 22H2 and later the volume window is no longer a layered window, which Windows needs to draw these materials; it now slides in without fading, and with "Show accent color on Start and taskbar" it no longer takes the accent color
- Checked the new windows, menus and popups in the dark theme
- Removed the Back button from the settings window: with one short list of pages it only repeated the navigation pane
- Added a Theme setting (Settings > Appearance): use the system setting, light or dark for EarTrumpet's windows, flyout and menus; the tray icon keeps following the taskbar
- Settings window: opens on About, pages ordered Appearance, Mouse, Community, Shortcuts, About
- Added links to the Windows sound settings and volume mixer at the bottom of the settings navigation pane (on Windows 10 the second one opens App volume and device preferences)
- Fixed "Find a setting" only finding page names: it now finds every setting by its name, description or choices (for example "тем" finds Theme), shows the page it is on, scrolls to it and moves focus to it, and also finds the Windows sound links
- Colored icons in the settings navigation pane, as in Windows 11 Settings (Fluent UI System Icons color style and Fluent Emoji flat style, both MIT): 20 px, each reaching the edges of that square with its longer side, so they all look the same size; the Windows links and the icons on the pages stay monochrome
- The Classic style is now called Windows 10; until it is changed in Settings, the style follows the installed Windows (Windows 10 or Windows 11)
- New installs start with the Compact flyout and mixer size, without the ring around the slider knob, and with the mouse wheel changing the volume both over the tray icon and while the flyout is open (Settings > Mouse settings; the second one was off in the original)
- Added hiding devices, microphones and apps from the volume window: right-click one and select the crossed-out eye. The mixer still shows them, the default device is always shown, and an app stays hidden on every device and after it restarts
- Windows 11 style: hovering anywhere on a volume slider (where the mouse wheel changes the volume) now highlights it with a short animation, so it's clear which slider the wheel moves. Settings > Appearance > Slider highlight on hover offers four looks: thicker rail (default), highlight behind the slider, colored rail, or the knob only; all of them also grow the knob's dot
- App and device icons in the volume window and the mixer now show they are mute buttons: a soft highlight appears behind them on hover, and the tooltip says "Mute" or "Unmute"; the crossed-out speaker of a muted app or device is now red (the Windows 11 red, lighter in the dark theme)
- Added "Red volume slider when muted" (Settings > Appearance, on by default): the slider of a muted app or device is drawn in the same red as its icon (filled part and knob, in both styles) instead of only fading
- Fixed a muted microphone still showing the plain microphone icon: it now shows the red crossed-out microphone
- A muted app that uses a microphone now shows the crossed-out microphone instead of the crossed-out speaker
- Fixed clicks on a mute icon sometimes doing nothing: the mute state is now read from Windows each time instead of only from the last notification, so a change made by another program (some apps keep their microphone mute and the device mute in sync) can't leave the icon out of date
- Fixed the default microphone not following mute and volume changes (its icon stayed the same after a click): its change notification failed while trying to update the tray icon, which only belongs to playback devices
- The Windows 11 app and device popup (right-click) is now as wide as the device cards, so it sits inside the window with a gap on both sides instead of covering its border
- Added a Hidden items page to the settings (between Community and Shortcuts): lists what is hidden, with a Show button for each; "Find a setting" finds hidden items by name
- Russian: the settings window and tray menu item are now called "Параметры EarTrumpet"

## 2.4.2 (modified build by OLD_THE_CAT)
- Fixed memory leaks: every closed settings or mixer window, and every app row that went away, stayed in memory for the rest of the session, and closed mixer windows kept reacting to device changes
- Fixed volume sliders no longer following the logarithmic scale setting after being shown again

## 2.4.1 (modified build by OLD_THE_CAT)
- Windows 11 style for the notification area menu and other menus: rounded corners, soft shadow, rounded highlights and Fluent icons
- Windows 11 style for the app and device popup (including the "move to another device" menu)
- Both follow Settings > Appearance > Style, so the Classic (Windows 10) style keeps the original look

## 2.4.0 (modified build by OLD_THE_CAT)
- Redesigned the settings window in the Windows 11 style: navigation pane, setting cards, toggle switches and drop-down lists
- Added Mica, Mica Alt and Acrylic window backgrounds for the settings window (Windows 11 22H2 or later, solid background elsewhere)
- Settings icons now come from Fluent UI System Icons (MIT, the Windows 11 icon set) and are drawn as smooth vector shapes
- Added an Appearance page: Classic or Windows 11 style, slider knob ring, flyout and mixer size (Standard, Compact, Very compact) and the legacy tray icon option (the Legacy settings page is gone)
- Added a "Start EarTrumpet with Windows" option for the portable build
- Fixed audio sessions going missing after device changes and after resuming from sleep
- Added Russian translations for the new settings

## x.x.x.x
- Added support for StartAllBack multitaskbar notification area (thanks @Simplestas!)
- Fixed various process lifecycle trigger bugs (thanks @spacechase0!)
- Fixed an issue with EarTrumpet tooltips not updating in some scenarios (thanks @Tester798!)
- Fixed an issue with EarTrumpet Actions getting disconnected with updated packaged applications
- Fixed an issue where volume mixer entries were not properly differentiated
- Added setting to show the full mixer window on startup
- Added support for adjusting volumes by 10% in one step from the flyout when the `Ctrl` key is pressed in combination with `Right`/`Left` or `+`/`-` (thanks @ryanspain!)
- Migrated EarTrumpet from .NET Framework 4.6.2 to .NET 8.0
- Fixed an issue with EarTrumpet packaging that affected the languages shown in the Microsoft Store
- Dropped support for some end-of-life versions of Windows 10
- Added a help dialog to assist when EarTrumpet can't start automatically due to missing Windows policies
- Fixed the duplicate Windows Legacy > Volume Mixer entries that appear on Windows 11
- Updated translations for Turkish, Russian, Croatian, German, Portuguese, Japanese, Swedish, Catalan, Korean, Hebrew, and Spanish
- Fixed an issue with EarTrumpet Actions not recording packaged application IDs correctly
- Added new and improved logarithmic volume implementation (thanks @Dwscdv3!)
- Added logarithmic peak metering (thanks @Dwscdv3!)
- Added adjustable logarithmic slider range (thanks @Dwscdv3!)

## 2.3.0.0
- Added setting to turn on/off ability to change volume with the scroll wheel anywhere (thanks @Tester798!)
- Added setting to turn on/off ability to change volume with the scroll wheel when hovering over the EarTrumpet icon (thanks @Tester798!)
- Added new community settings area
- Added new community setting to turn on/off use of a logarithmic volume scale (thanks @yonatan-mitmit!)
- Added legacy shortcuts to the context menu pointing to [App volume and device preferences] / [Volume mixer]
- Added ability to use the Windows key in shortcuts (thanks @iamevn!)
- Added linguistic display name sorting for audio devices (thanks @Tester798!)
- Added a workaround for Windows Search (CortanaUI) showing a default asset (X) icon
- Fixed an issue where installation of EarTrumpet via AppInstaller would fail if the Visual C++ libs package was not installed
- Fixed an issue where EarTrumpet tooltips were not updating live while scrolling the mouse wheel on Windows 10 (thanks @krlvm!)
- Forced EarTrumpet to render in software-only mode to keep it off power hungry GPUs.
- Improved the flyout animation (thanks @krlvm!)

## 2.2.2.0
- Fixed an issue with the volume changing when scrolling in certain scenarios (e.g. virtual reality)
- Updated Japanese translations
- Cleaned up old language resources

## 2.2.1.0
- Fixed touch context menu behavior on Windows 11 machines with future "ShyTaskbar" enabled
- Fixed appearance of flyout on Windows 10 with light mode enabled (thanks @xmha97)
- Fixed flyout animation not respecting correct system settings on Windows 10 and Windows 11
- Upgraded GIF playback library to reduce memory usage (thanks @rocksdanister)
- Reduced use of a workaround for Acrylic slowdowns for most builds of Windows (thanks @krlvm)
- Updated translations from Crowdin contributors
- Updated Microsoft Store Product Detail Page metadata to correct localization issues

## 2.2.0.0
- Added hotkeys to control volume of multiple devices at once (thanks @Taknok!)
- Adjusted how application data is stored to increase reliability
- Fixed crash that could occur when the flyout Acrylic was toggled on/off in certain scenarios
- Fixed an issue with the expanded flyout becoming too tall on Windows 11
- Updated Japanese, Greek, Croatian, and Russian translations (thank you Crowdin contributors!)

## 2.1.10.0
- Flyout now remembers if it was expanded/collapsed between launches (thanks @Tester798!)
- Fixed an issue with the flyout open animation behaving erratically with some mice
- Fixed an issue where devices without certain characteristics would interfere with mute and other actions
- Fixed an issue with device names not appearing correctly if they contained underscores
- Fixed an issue with the flyout opening outside the working area in additional cases
- Adjusted the flyout position from the edge of the screen to match Windows 11 look and feel
- Removed solid color plating behind application icons
- Updated Finnish, German, and other translations

## 2.1.9.0
- Added basic support for Windows 11
- Added/updated Italian, Hungarian, Spanish, Portuguese, Turkish, Chinese, Norwegian, Arabic, Czech, Polish, Swedish, Romanian, and Russian translations
- Fixed an issue with the flyout opening outside the working area
- Fixed an issue with slow window movement when dragging

## 2.1.8.0
- Added Hungarian, Swedish, Korean, and Tamil translations
- Updated Japanese translations
- Added a fluent icon
- Fixed an issue with missing Czech and Afrikaans translations 
- Fixed an issue with icons not appearing for packaged desktop applications (e.g. Microsoft Flight Simulator)
- Fixed an issue with the [Windows Legacy > Sound settings] menu item opening the wrong panel
- Fixed an issue with notification area icon handling
- Fixed an issue that prevented the use of system keys in keyboard shortcuts

## 2.1.7.0
- Fixed crash when retrieving region info for GDPR compliance on some machines

## 2.1.6.0
- Added ability to turn on/off crash reporting
- Added missing translations
- Added privacy policy link
- Fixed an icon display issue with libmpv-based apps (e.g. Plex)
- Fixed an issue that made volume sliders difficult to manipulate with a mouse at high DPI
- Restored pre-2.1.2.0 tray icon behavior until we can address icon duplication issues

## 2.1.5.0
- Fixed an issue with line in icon not appearing
- Fixed an issue with context menu submenus disappearing unexpectedly

## 2.1.4.0
- Fixed various bugs with the search textbox in Settings
- Fixed tray icon disappearing when the Windows Shell crashes/restarts
- Fixed master volume slider dimming on mute
- Fixed flyout track color in light theme
- Fixed mute icon when at zero volume
- Added mixer window width constraints when a high number of audio devices are present
- Added Slovenian language support
- Added hover states to buttons
- Additional crash bugfixes

## 2.1.3.0
- Fixed a crash causing EarTrumpet disappear on startup
- Fixed various potential leaks
- Added a help dialog to assist when EarTrumpet can't start due to broken fonts

## 2.1.2.0
- Fixed icon handle leak that caused a crash
- Fixed hotkeys not being properly unregistered
- Fixed arrow keys changing the default device volume
- Fixed High Contrast theme colors
- Fixed settings window covering the Taskbar when maximized
- Tray icon should remain in place after updates going forward
- Tray and app icons will now scale correctly
- Tray icon supports scrolling without opening the flyout
- Removed unwanted metadata from telemetry

## 2.1.1.0
- Fixed a crash when parsing numbers on non-English systems

## 2.1.0.0
- Added new settings experience
- Added support for Windows light mode
- Added keyboard shortcuts for opening the mixer and settings windows
- Reduced clutter in the context menu
- Fixed various display issues when using RTL writing systems
- Changed app naming behavior to align with Windows
- Added mute text to the notification area icon
- Added 'Open sound settings' link to context menu
- Added text to notification area icon tooltip to indicate mute state
- Re-added flyout window shadow and borders
- Added additional telemetry points
- Removed Arabic, Hungarian, Korean, Norwegian Bokmål, Portuguese, Romanian, and Turkish until we complete localization
- Additional bugfixes

## 2.0.8.0
- Changed grouping behavior to key off app install path vs. executable name
- Disabled flyout window blur when not visible to ensure it doesn't appear in task switcher
- Fixed an issue where the Enhancements tab was missing in playback devices dialog
- Fixed an issue where the flyout was too tall when the taskbar is configured to auto-hide
- Fixed an issue where disabled or unplugged devices would unexpectedly appear
- Fixed a crash when no default audio endpoint was present
- Fixed a crash when right-clicking an audio session after moving it

## 2.0.7.0
- Added additional support for high contrast themes
- Added per-monitor DPI support
- Added internal diagnostic logging buffer limit
- Disabled Alt+Space on the flyout window
- Fixed a rendering issue when the DPI was greater than 100% and there were more devices than would fit in the flyout without a scrollbar
- Fixed a rendering issue where the Notification Area icon becomes blurry at DPIs geater than 100%
- Fixed the icon and name of recording devices in 'Listen' mode
- Fixed Notification Area icon scaling
- Fixed overflow flyout at greater than 100% DPI

## 2.0.6.0
- Fixed an issue that affected localization on non-English systems

## 2.0.5.0
- Fixed System Sounds icon on ARM64
- High Contrast colors updated
- Added collection of debug information when device enumeration fails

## 2.0.4.0
- Scoped the mouse wheel scrolling to only over the Notification Area icon.
- Added support for RS3.
- Fixed a bug that caused the flyout to show 'It doesn't look like you have any playback devices.' when removing the default device.
- Fixed a crash during adding/removing devices.
- Removed non-fatal errors from telemetry.

## 2.0.3.0
- Fixed an issue with certain apps (e.g. Sea of Thieves) not appearing correctly
- Added additional languages (Arabic, Spanish, Hungarian, Korean, Turkish, and Ukrainian)

## 2.0.2.0
- Changes to telemetry 

## 2.0.1.0
- Fixed a crash when a device is quickly added/removed
- Fixed a crash with multi-process audio sessions
- Fixed a crash launching web links
- Fixed a crash when closing EarTrumpet windows
- Fixed a crash when expanding/collapsing the main window
- Fixed a crash when Taskbar auto-hide is in use
- Fixed a crash when the registry has invalid personalization data
- Fixed a crash when calling application data storage APIs

## 2.0.0.0
- Added middle click on notification area icon to mute
- Added ability to use mouse wheel to change device volume when window is open
- Added multi-channel peak metering
- Added ability to move apps between devices
- Added ability to view multiple devices
- Added volume mixer window
- Enhanced app session grouping
- Enhanced keyboarding
- Added keyboard shortcut to open flyout
- Added support for Windows light/dark mode
- Added Sounds, Recording, etc. links to context menu
- Enhanced animations and detail work
- Additional fixes for RTL, Accessibility, and apps without icons

## 1.5.3.0
- Improved slider performance
- Fixed Acrylic Blur compatibility for Windows 10 1803

## 1.5.2.0

## 1.5.1.0

## 1.5.0.0

## 1.4.4.0

## 1.4.3.0

## 1.4.2.0

## 1.4.1.0

## 1.4.0.0

## 1.3.2.0
- Fixed changing audio devices in Windows 10 (RS1)

## 1.3.1.0
- Fixed DWM scaling issue where window appeared in the wrong position
- Fixed UI issues when no audio devices found
- Fixed changing audio devices in Windows 10 (TH1) and Windows 10 November Update (TH2)
- Fixed multiple sessions not appearing for some applications
- Added company metadata for Task Manager

## 1.3.0.0
- Fixed Speech Runtime display
- Fixed positioning when Taskbar auto-hide is enabled
- Installer/uninstaller now checks if the app is running
- Added ability to change default audio device (right-click the tray icon)
- Added ability to mute apps/audio device
- Added default audio device master volume slider

## 1.2.0.0
- Fixed issue with a number of apps not appearing in Ear Trumpet when using background audio services (e.g. iHeartRadio)
- Fixed issue with a number of apps not appearing in Ear Trumpet when playing protected media (e.g. Netflix)
- Fixed issue with apps not showing due to unexpected logo/icon paths (e.g. Skype Translator)
- Added base localization to Ear Trumpet (defaults to English for now - feel free to provide translations as pull requests)

## 1.1.1.0

## 1.1.0.0
- Fixed DPI scaling issue
- Fixed Ear Trumpet not displaying correctly when the Taskbar was in a different location or not on the primary monitor
- Initial fix for modern app missing extracted logo
- Ear Trumpet will now only allow one open instance
- GitHub readme updated with details and minimum versions
- Installer no longer allows installs on Windows versions before Windows 10
- Fixed issue with Windows 10 tablet mode
- Fixed Ear Trumpet window not having the correct border and drop shadow 

## 1.0.0.0
- Initial release
