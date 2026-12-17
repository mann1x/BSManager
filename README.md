# BSManager


BSManager is a small utility to switch automatically on and off the Vive Base Stations with the VR Headset.

It does support all Pimax models, the original Vive, Vive Pro, Vive Pro 2, Vive Cosmos and Bigscreen Beyond headsets and the Vive Wireless Adapter.

If your headset is not detected, enable the Debug Log and look for the `[USB Discovery] DID=` lines in BSManager.log with the headset on: open an issue with them and it can be added.

Base Stations v1 and v2 are both supported.


## **USE AT YOUR OWN RISK**


## Installation

Download `BSManager-setup.exe` from the [releases](https://github.com/mann1x/BSManager/releases) and run it. It installs for the current user without admin rights (you can choose all users instead), and can add a desktop icon and run BSManager at logon.

BSManager is also available as a portable, self-contained executable (`BSManager.exe`, or zipped as `BSManager.zip`) with no pre-requisites: move it into a permanent directory, you can create a shortcut to launch it or use the drop-down menu option to create it on the desktop. Windows 10 1809 or later, x64.

If you wish in the drop-down menu you can also select "Run at Startup" and it will be run at every current user logon.

To control the Base Stations you need a BLE adapter. The HeadSet Bluetooth adapter, if any, can't be used.

In theory there's no need to pair the Base Stations in Windows but if they are not seen try it (their name starts with "HTC BS " or "LHB-").

If you get many errors or can't see the Base Stations they are too far from to the USB dongle/antenna, shorten the distance.


## Usage

There's no main window, only the drop-down menu accessible clicking with right mouse button on the system tray icon.


![Tray Menu Picture](https://github.com/mann1x/BSManager/raw/master/BSManager/BSManager_tray.png)


You can check the BS discovered, the HMD status, configure the startup, the Steam VR DB and enable logging (it will create a BSManager.log file).

At startup if the HMD is found active the software will send the base stations a wake-up command or a sleep command if the HMD is off (this only for v1).

Base stations are not discovered, the App will listen to BLE Advertisement messages.

The 2nd number is "Discovered:" after the / is the count of Base Stations found in the SteamVR database.

The icon on the left of the Base Station will change upon a correct wake-up or sleep command is received. After the name the pending action, if any, is displayed.

Only for the BS v2 if the last issued command is Sleep and the Base Stations are still On after 5 minutes the command will be re-sent.

Only for the BS v1 the Stations will be briefly powered on, about 30 seconds, to set the Sleep mode (they don't report the power state).

The Base Stations can also be controlled by hand from the "Base Stations" menu, for example to use the headset in inside-out (SLAM) tracking mode with the stations off: "Wake up now" and "Standby now" switch all the stations on or off and stop following the HMD. The choice is kept across restarts. Check "Follow HMD" again to go back to automatic control.

BSManager can automatically start & kill Pimax Runtime & close selected SteamVR components (which reduces risk of SteamVR crashes).

BSManager can also make SteamVR the OpenXR runtime while the headset is on: enable "OpenXR to SteamVR" in the System Tray Icon drop-down menu. When the headset goes off the runtime that was active before (Oculus, WMR, ...) is restored. Windows keeps the active OpenXR runtime in HKLM, so enabling the option asks once for administrator permission (UAC): BSManager registers a scheduled task that makes the switches from then on without further prompts. Only runtimes registered with OpenXR (Oculus, SteamVR, WMR, ...) can be selected.

Manage Runtime is an option that can be enabled in the System Tray Icon drop-down menu; it can be enabled if the Pimax Runtime is not in the default directory running only once BSManager with Admin privileges.

With Manage Runtime enabled Pitool is automatically open and closed. The process will start about 15 seconds after the HMD has changed state to allow reboots (HMD reboot, Pimax service restart or manual on/off) without disruptions.

There's also support for customizable lists of processes to close when the Headset is powered off. There's a graceful and an immediate killing list. It's better if possible to use the graceful list. Unfortunately this will not work for processes that doesn't directly close like Pitool which are asking for user input to quit the application.

The default list for processes to be killed gracefully is: "vrmonitor", "vrdashboard", "ReviveOverlay", "vrmonitor" (twice in the list to repeat attempts to close). To customize the graceful list use a "BSManager.grace.txt" file in the same directory of BSManager.exe, one process per line (will replace the default).

The immediate killing list (SIGTERM) is empty by default and can be customized using a "BSManager.kill.txt" file in the same directory of BSManager.exe, one process per line

**Please use the Issues tab on GitHub if you find issues or have a request**


## Credits

- Thanks to:
    - The excellent BLEConsole from SeNSSoFT [https://github.com/sensboston/BLEConsole]
    - LightHouseController from Alex Flynn [https://bitbucket.org/Flynny75/lighthousecontroller/src/master/]
    - SparkerInVR's great support in testing [https://www.twitch.tv/sparkerinvr]
    - Contributors: drowhunter (startup fix, Vive Wireless Adapter and the OpenXR runtime switch idea), zra123 (Vive Cosmos support), glazkovalex (the first .NET 8 port)


## Compilation

You can compile with the .NET 10 SDK (Visual Studio 2026 or `dotnet build`).

Branches, CI and the release process are described in [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md): changes go through pull requests into `dev`, releases are published from `master`.


## Changelog:

- v2.5.4
    - Fix: A Base Station that kept failing (e.g. "Failed to get services") was retried every couple of seconds forever, flooding notifications until the tray menu was unusable. Retries now wait 5 s, 10 s, 20 s... (up to 5 minutes) and stop after 6 attempts with a single notification; "Base Stations > Retry failed Base Stations" tries again, and so does a new command (HMD on/off, Wake up/Standby now)
    - Fix: A failing station no longer holds up the other stations
    - New: After a failure the station's Windows pairing is removed: a stale pairing made every request fail with "Unreachable" while Base Stations work without pairing (no manual Remove device in Windows needed); services and characteristics are also retried with the cached GATT database
    - Fix: BLE calls time out after 30 s instead of possibly blocking for good
    - Fix: Windows is asked to open and keep the BLE connection before reading the station (stations answered "Unreachable" when not connected yet), characteristics fall back to the cached GATT database, and the log shows the GATT status and the signal strength
    - Fix: Dev builds show their own version (e.g. 2.5.4-dev.61) in the menu, the log and the installer instead of the last release
    - Fix: The logs could never be written when BSManager is installed in Program Files: they are now in %LOCALAPPDATA%\BSManager ("Help and Info > Open Log Folder"), and Debug Log takes effect at once
- v2.5.3
    - Fix: The "Commandeering the Base Stations" toast counted every station ever paired in the SteamVR/Pimax database (e.g. 2/4 with two stations), now it counts the stations found nearby
    - Fix: The toast showed a misleading "[Errors 50%]" after one failed try followed by a successful one, now it shows "[Attempt N]" when a command needed more than one try
    - Fix: The toast is removed from the notification center once all the stations got the command
- v2.5.2
    - Fix: Auto-updater download failed with "An exception occurred during a WebClient request" when BSManager is installed for all users (Program Files): the update is now downloaded to the temp folder and installed with an administrator prompt when needed. Copies already installed there must be updated manually once (or run BSManager as administrator and accept the update)
- v2.5.1
    - New: Manual Base Stations control from the "Base Stations" menu: "Wake up now" and "Standby now" switch all the stations on or off and stop following the HMD (kept across restarts), "Follow HMD" goes back to automatic (thanks gildahl for the request)
    - New: Detection of the original HTC Vive, Vive Pro 2 and Bigscreen Beyond (not tested on hardware yet, please report)
- v2.5.0
    - New: Moved from .NET Core 3.1 to .NET 10 (smaller self-contained executable, about 100 MB instead of 160 MB)
    - New: Installer (`BSManager-setup.exe`), per user or for all users, with desktop icon and Run at logon options
    - New: Support for the Vive Cosmos (thanks zra123) and the Vive Wireless Adapter (thanks drowhunter)
    - New: Optional "OpenXR to SteamVR": SteamVR is the OpenXR runtime while the headset is on, the previous runtime is restored when it goes off (asks for administrator permission once; idea by drowhunter)
    - Fix: Startup error when Run at Startup was never enabled, which skipped the rest of the initialization (thanks drowhunter)
- v2.4.1
    - Fix: Bug in Run at Startup (watch out the AutoUpdater is impacted as well, you may need to update manually!)
- v2.4.0
    - New: Toast for BS commands progress (so you know if it's actually doing something), can be disabled from Help and Info drop-down menu
    - New: Notifications and BLE errors improvements
    - New: Run at Startup executable path will be replaced with the current if different from registry (avoid startup of an old version)
    - New: Moved from .NET 5 to .NET Core 3.1 (less memory requirements, more stable development environment); .NET install now self-contained (bigger file size)
    - New: Improved routine to kill processes 
    - Fix: Support for HTC manufactured Base Stations v2
    - Fix: Added support for Pimax LightHouses DB
    - Fix: Bug in Run at Startup
- v2.3.0
    - New: Option to automatically start & kill Pimax Runtime & close SteamVR components (reduces risk of SteamVR crashes)
    - New: Manage Runtime is an option that can be enabled in the System Tray Icon drop-down menu
    - New: Manage Runtime can be enabled if the Pimax Runtime is not in the default directory running only once BSManager with Admin privileges
    - New: Delayed Base Stations control; rebooting HMD or PiService will not trigger a Base Stations power off/on cycle
    - New: Customizable list for processes to be killed gracefully, default: "vrmonitor", "vrdashboard", "ReviveOverlay", "vrmonitor" (twice in the list to repeat) 
    - New: Graceful list can be customized using a "BSManager.grace.txt" file in the same directory of BSManager.exe, one process per line (will replace the default)
    - New: Immediate killing list (SIGTERM) can be customized using a "BSManager.kill.txt" file in the same directory of BSManager.exe, one process per line
    - Fix: Improved log files readability
- v2.2.1
    - New: Unified BLE workflow for BS v1 and v2, no functional changes
- v2.1.0
    - New: Background thread that will start and stop the BLE Advertisement watcher on demand
    - New: Reduced CPU usage from 0.01-0.02% to almost 0% in idle
    - New: Optimized memory usage, should be stable at about 65MB (Garbage collector every 10 minutes)
- v2.0.0
    - New: Support for Base Stations v2
    - New: Removed discovery to use BLE Advertisement messages instead
    - New: Icon to display BS status, action pending
    - New: Switch to enable/disable Debug Log
    - Fix: Many fixes and code improvements
- v1.2.5
    - Fix: Tentative fix for BS v2, wrong characteristic
    - Fix: Improved reliability of SteamVR DB parsing
    - Fix: Improved BLE Discovery
- v1.2.4
    - Fix: Bug in BS v2 discovery
- v1.2.3
    - New: Implemented AutoUpdater
- v1.2.1
    - New: Added blind experimental Base Stations v2 support
- v1.2.0
    - New: Added mutex for only one instance active
    - Fix: Fixed critical bug, mistake on BT devicelist trim
    - New: Cycling through command retries and looping the whole command sequence
    - New: Added error and exception management
    - New: Exceptions are now saved in a log file
    - New: Implemented tooltip balloons to display error messages
    - New: Tray icon will display HeadSet status via a green dot, means active
    - Fix: Fixed BT commands loop with close (open should disconnected previously connected device but seems not doing it)
    - Fix: Other small fixes    
- v1.0.1
    - New: Introduced a wait of 2.5 seconds between BLE discovery cycles to wait for BLE adapter to be available at system startup 
- v1.0.0
    - Initial release
