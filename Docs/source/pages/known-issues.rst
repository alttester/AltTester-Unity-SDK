============
Known Issues
============

This section lists the known bugs and issues with the AltTester® Unity SDK. If
available, we list a workaround to help troubleshoot the issue.

To report a bug that isn't listed here, see our :doc:`contributing` section
to learn how to best report the issue.


.. contents:: Table of Contents
    :local:
    :depth: 2
    :backlinks: none


Driver
------

Calling ``GetPNGScreenshot`` throws ``StackOverflow`` error (.NET Driver)
~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

**Problem**: For high resolutions calling ``GetPNGScreenshot`` might throw a
``StackOverflow`` error.

**Workaround**: The issue only happens with .NET 6. As a workaround you can use
.NET 5, or if you can't downgrade to .NET 5, try to run your tests with a lower
resolution until this issue is fixed.

**Affects**: AltUnity Tester v1.7.* and AltTester® Unity SDK v1.8.* with .NET 6

Fatal error: Cannot access a disposed object 'System.Net.Sockets.NetworkStream'
~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

**Problem**: While running tests, the app unexpectedly disconnects from AltTester® Server and a ``[Fatal] Cannot access a disposed object. Object name: 'System.Net.Sockets.NetworkStream'.`` error is logged. This happens due to a race condition when the server attempts to send data to a client that has recently disconnected, often triggered by a "reconnection storm" from older versions of the C# Bindings.

**Workaround**: Update your C# Bindings to version 2.3.1 or higher. This version includes a fix that stabilizes the connection and prevents the reconnection loops that trigger this error.

**Affects**: AltTester® Unity SDK v2.3.1 (when used with C# Bindings < 2.3.1)

New Input System
----------------

Touch or Mouse actions do not work in tests
~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

**Workaround**: In Analysis -> Input Debugger -> Options make sure the setting
Simulate Touch Input From Mouse or Pen is not checked and Lock Input to
Game View is checked.

**Affects**: AltUnity Tester v1.7.1, v1.7.2, AltTester® Unity SDK v1.8.*, v2.0.0 and Input System with a version below 1.3.0

The PressKey command does not work
~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

**Workaround**: This issue might happen if your code uses the methods
``wasPressedThisFrame`` and ``wasReleasedThisFrame*``. Use ``isPressed``
instead.

**Affects**: AltUnity Tester v1.7.1, v1.7.2, AltTester® Unity SDK v1.8.*, v2.0.x, v2.x

Player Input is not working when connected to AltTester® Unity SDK/Desktop
~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

**Problem**: Player Input is not working in the instrumented build when
connected to the tests or to AltTester® Desktop.

**Affects**: All input actions created with the New Input System for app
objects. The New Input System actions for UI objects are not affected, as well
as the Old Input System actions.

AltTester® Editor
-----------------

Playing in Editor throws ``EntryPointNotFoundException: WebSocketSetOnOpen assembly:<unknown assembly> type:<unknown type> member:(null)``
~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

**Problem**: The WebGL platform was previously selected (check Project Settings) and when playing in Editor the WebSocket is trying to compile the WebGL script

**Workaround**: Select a platform other than WebGL before Editor and if the error is still thrown while playing in Editor re-start de Unity project

**Affects**: AltTester® Unity SDK v2.0.x, v2.x

Play in Editor does not start the instrumented app in the Unity Editor
~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

**Problem**: If ``Keep ALTTESTER symbol defined`` is not checked, Play in Editor will not start the instrumented app in the Unity Editor.

**Workaround**: Check the ``Keep ALTTESTER symbol defined`` box. Note that this problem does not occur when building an instrumented app for different platforms, only in the Editor.

**Affects**: AltTester® Unity SDK v1.8.*, AltTester® Unity SDK v2.0.0

Opening AltTester® Editor throws ``IndexOutOfRangeException: Index was outside the bounds of the array``
~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

**Problem**: Sometimes when opening the AltTester® Editor window ``IndexOutOfRangeException: Index was outside the bounds of the array`` is thrown.

**Workaround**: Close and reopen the AltTester® Editor window.

**Affects**: AltTester® Unity SDK v2.0.0, v2.0.1

BlueStacks
----------

Instrumented app with AltTester® Unity SDK stops working in BlueStacks
~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

**Workaround**: The issue seems to happen because of the communication protocol
used inside the AltTester® Unity SDK. There are other alternatives that work with
instrumented builds. For Android you can use the Android Emulator inside the
Android Studio. For iOS you can use a simulator inside Xcode.

**Affects**: AltUnity Tester v1.7.*.

Note: In version 2.0.2 this issue has been fixed.

Networking & Connectivity
-------------------------

AltTester® does not support proxy configurations
~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

**Problem**: At the moment, AltTester® does not have built-in support for proxy configurations. When using AltTester®, the tool does not handle proxy settings, which can cause connectivity issues

**Affects**: AltUnity Tester v1.7.1, v1.7.2, AltTester® Unity SDK v1.8.*, v2.0.x, v2.x

WegGL app disconnects
~~~~~~~~~~~~~~~~~~~~~

**Problem**: The WebGL application disconnects due to WebSocket timeouts occurring over time when no data is transmitted.

**Affects**: AltTester® Unity SDK v2.x

Instrumented app built with Managed Stripping Level higher than ``Minimal`` can't connect
~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

**Problem**: An instrumented app built with Managed Stripping Level ``Low``, ``Medium`` or ``High`` can't be driven by AltTester®. This happens with both the ``IL2CPP`` and the ``Mono`` scripting backends. The ``link.xml`` file shipped with the AltTester® Unity SDK named assemblies the package doesn't contain, so the linker stripped code AltTester® creates through reflection. The app logs:

``Unable to find a constructor to use for type AltTester.AltTesterSDK.Driver.Commands.AltGetServerVersionParams. A class should either have a default constructor, one constructor with arguments or a constructor marked with the JsonConstructor attribute``

**Workaround**: Set the Managed Stripping Level setting to ``Minimal`` from Player Settings -> Other Settings -> Optimization or upgrade to AltTester® Unity SDK 2.4.0 or newer

**Affects**: AltTester® Unity SDK v2.x up to v2.3.2. Fixed in v2.4.0.

In BrowserStack can't connect iOS devices with version greater than 16 to AltTester® Server  
~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

**Problem**: A required setting for allowing arbitrary loads is missing from the instrumented build

**Workaround**: Open the ``plist.info`` file after the xcodeproject is generated from AltTester® Editor (for iOS building) and do the following:

- add ``App Transport Security Settings``, then ``Allow Arbitrary Loads`` and set to ``YES``

- proceed to build the ``ipa`` file from XCode

**Affects**: AltTester® Unity SDK v2.x

Unity 6.7
---------

Screenshots don't work in WebGPU builds without WebAssembly 2023
~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

**Problem**: In a Web build that uses the WebGPU graphics API, Unity can read the screen back only when the build targets WebAssembly 2023. Without it, the browser console logs ``ReadbackImage/CaptureScreenshot is not supported on this browser because it lacks JSPI support.``, even in browsers that support JSPI, and AltTester® can't take screenshots: ``GetPNGScreenshot`` returns a blank image, and ``GetScreenshot`` (also used by the AltTester® Desktop live view) stops the app with ``RuntimeError: memory access out of bounds``. From v2.4.2, both screenshot commands return an error instead, and the live view turns itself off.

**Workaround**: Enable WebAssembly 2023 (Player Settings -> Web -> Publishing Settings), or build with the WebGL 2 graphics API (Player Settings -> Other Settings -> Graphics APIs). Other commands, such as finding objects and input actions, work with WebGPU either way.

**Affects**: Web builds that use WebGPU without WebAssembly 2023, on Unity 6.7 and later. The crash affects AltTester® Unity SDK v2.4.1 and earlier.

UI Toolkit [Non-GPL]
--------------------

Input actions become unresponsive after using modifier keys and shifting application focus.
~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

**Problem**: Input actions such as clicking or dragging cease to function if the application loses focus after holding modifier keys (e.g., Alt, Ctrl, or Shift). This issue typically arises when the user switches to another window using keyboard shortcuts like Alt+Tab on Windows or Command+Tab on Mac, causing the application to lose focus. However, once the application regains focus, input actions resume and register correctly without needing to restart or reload the application.

**Workaround**: Avoid using modifier keys when switching between applications.

**Affects**: AltTester® Unity SDK v2.2.x