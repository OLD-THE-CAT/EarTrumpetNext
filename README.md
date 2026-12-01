# EarTrumpet Next

**English** · [Русский](#русский)

A volume control for Windows with the look of Windows 11: per-app volume, microphones, Mica, and a lot of small fixes.
EarTrumpet Next is an unofficial fork of [EarTrumpet](https://github.com/File-New-Project/EarTrumpet) by
File-New-Project, modified by OLD_THE_CAT. It is not affiliated with or endorsed by the original authors.

<p align="center">
  <img src="EarTrumpet/Assets/Welcome/en/1.jpg" width="49%" alt="Volume window" />
  <img src="EarTrumpet/Assets/Welcome/en/2.jpg" width="49%" alt="Dark theme" />
  <img src="EarTrumpet/Assets/Welcome/en/3.jpg" width="49%" alt="Microphones in a column of their own" />
  <img src="EarTrumpet/Assets/Welcome/en/4.jpg" width="49%" alt="Volume mixer" />
  <img src="EarTrumpet/Assets/Welcome/en/5.jpg" width="49%" alt="Settings" />
  <img src="EarTrumpet/Assets/Welcome/en/6.jpg" width="49%" alt="Windows 10 style" />
</p>

## Download

1. Open [Releases](../../releases/latest) and download `EarTrumpetNext-<version>-x64.zip` (or `-arm64.zip` for ARM
   computers).
2. Unzip it into any folder and run `EarTrumpet.exe`. Nothing to install: .NET is included.
3. To start it with Windows, turn on **Settings > Community settings > Start EarTrumpet with Windows**.

The files aren't digitally signed, so Windows SmartScreen may say "Windows protected your PC" the first time: click
**More info > Run anyway**.

**Requirements:** Windows 10 version 2004 or later, or Windows 11. Mica, Mica Alt and Acrylic need Windows 11 22H2 or
later; elsewhere the windows get a solid background.

**Using the original EarTrumpet?** Close (or uninstall) it first: only one of the two can run at a time.

## What's new compared to EarTrumpet

**Look**
- Windows 11 style everywhere: the volume window, the mixer, menus, popups and a redesigned settings window. The
  Windows 10 style is still there (**Settings > Appearance > Style**) and is the default on Windows 10.
- One window background for all windows: Mica, Mica Alt, Acrylic or solid.
- Light, dark or system theme; three sizes (Standard, Compact, Very compact).
- A choice of 8 tray icons: Windows 11 speaker (default), filled speaker, headphones with sound, sound wave, colored
  headphones, megaphone and sliders, or the classic EarTrumpet icon. The speakers show the volume and mute.
- Sliders highlight on hover (4 styles), so it's clear which one the mouse wheel moves; muted sliders turn red.

**Features**
- Microphones in the volume window, with their apps, volume, mute and level meters; optionally in a column of their own.
- Hide devices and apps from the volume window with a right-click; show them again on the **Hidden items** page.
- Search in settings finds every setting, not only page names.
- **Start with Windows** for the portable version.
- English and Russian: **Settings > Appearance > Language**, or by default the same as Windows (Russian on a Russian
  Windows, English on any other).
- A Windows 11 welcome window with a gallery of what it can do.

**Fixes**
- Apps no longer go missing after switching devices or waking from sleep.
- No more mouse cursor stutter while a popup is open; the level meters use less CPU.
- Memory leaks fixed (closed windows and app rows stayed in memory).
- Nothing is sent anywhere: the original's error reports are removed. See [PRIVACY.md](PRIVACY.md).

The full list is in the [changelog](CHANGELOG.md).

## Building

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) on Windows. See [COMPILING.md](COMPILING.md).

```powershell
dotnet publish EarTrumpet\EarTrumpet.csproj /p:PublishProfile=x64 /p:Platform=x64
```

The app ends up in `.artifacts\base\x64`.

## License and credits

[MIT](LICENSE), as the original (including its list of excluded entities).

- EarTrumpet: © File-New-Project (Rafael Rivera, David Golden, Dave Amenta) and contributors.
- Modifications: OLD_THE_CAT.
- Icons: [Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons) and
  [Fluent Emoji](https://github.com/microsoft/fluentui-emoji), © Microsoft, MIT. See
  [ThirdPartyNotices.txt](EarTrumpet/ThirdPartyNotices.txt).

---

## Русский

Регулятор громкости для Windows в стиле Windows 11: громкость каждого приложения, микрофоны, Mica и много мелких
исправлений. EarTrumpet Next — неофициальный форк [EarTrumpet](https://github.com/File-New-Project/EarTrumpet) от
File-New-Project, доработка OLD_THE_CAT. Авторы оригинала к нему отношения не имеют.

<p align="center">
  <img src="EarTrumpet/Assets/Welcome/ru/1.jpg" width="49%" alt="Окно громкости" />
  <img src="EarTrumpet/Assets/Welcome/ru/2.jpg" width="49%" alt="Тёмная тема" />
  <img src="EarTrumpet/Assets/Welcome/ru/3.jpg" width="49%" alt="Микрофоны в отдельной колонке" />
  <img src="EarTrumpet/Assets/Welcome/ru/4.jpg" width="49%" alt="Микшер громкости" />
  <img src="EarTrumpet/Assets/Welcome/ru/5.jpg" width="49%" alt="Параметры" />
  <img src="EarTrumpet/Assets/Welcome/ru/6.jpg" width="49%" alt="Стиль Windows 10" />
</p>

## Скачать

1. Откройте [Releases](../../releases/latest) и скачайте `EarTrumpetNext-<версия>-x64.zip` (или `-arm64.zip` для
   компьютеров на ARM).
2. Распакуйте в любую папку и запустите `EarTrumpet.exe`. Устанавливать ничего не нужно: .NET уже внутри.
3. Чтобы программа запускалась вместе с Windows, включите **Параметры > Параметры от сообщества > Запускать EarTrumpet
   вместе с Windows**.

Файлы не подписаны цифровой подписью, поэтому при первом запуске SmartScreen может показать «Система Windows защитила
ваш компьютер»: нажмите **Подробнее > Выполнить в любом случае**.

**Требования:** Windows 10 версии 2004 или новее, либо Windows 11. Для Mica, Mica Alt и акрила нужна Windows 11 22H2
или новее; в остальных случаях фон окон сплошной.

**Пользуетесь оригинальным EarTrumpet?** Сначала закройте (или удалите) его: одновременно может работать только одна
из программ.

## Что нового по сравнению с EarTrumpet

**Внешний вид**
- Стиль Windows 11 везде: окно громкости, микшер, меню, всплывающие окна и новое окно параметров. Стиль Windows 10
  остался (**Параметры > Внешний вид > Стиль оформления**) и включён по умолчанию на Windows 10.
- Один фон для всех окон: Mica, Mica Alt, акрил или сплошной.
- Светлая, тёмная или системная тема; три размера (стандартный, компактный, очень компактный).
- 8 значков в трее на выбор: динамик Windows 11 (по умолчанию), динамик с заливкой, наушники со звуком, звуковая волна,
  цветные наушники, рупор и ползунки или старый значок EarTrumpet. Динамики показывают громкость и выключенный звук.
- Ползунок подсвечивается при наведении (4 варианта), чтобы было видно, какой из них двигает колесо мыши; при
  выключенном звуке ползунок становится красным.

**Возможности**
- Микрофоны в окне громкости: с приложениями, громкостью, выключением звука и индикаторами уровня; по желанию — в
  отдельной колонке.
- Устройства и приложения можно скрыть из окна громкости правым кликом, а вернуть на странице **Скрытые элементы**.
- Поиск в параметрах находит каждую настройку, а не только названия страниц.
- **Запуск вместе с Windows** для портативной версии.
- Английский и русский: **Параметры > Внешний вид > Язык**, а по умолчанию — как в Windows (на русской Windows —
  русский, на любой другой — английский).
- Окно приветствия в стиле Windows 11 с галереей возможностей.

**Исправления**
- Приложения больше не пропадают после смены устройства или выхода из сна.
- Курсор больше не подтормаживает при открытом всплывающем окне; индикаторы уровня меньше грузят процессор.
- Исправлены утечки памяти (закрытые окна и строки приложений оставались в памяти).
- Ничего никуда не отправляется: отчёты об ошибках оригинала убраны. Подробнее в [PRIVACY.md](PRIVACY.md).

Полный список изменений — в [CHANGELOG](CHANGELOG.md) (на английском).

## Сборка

Нужен [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) под Windows. Подробнее в
[COMPILING.md](COMPILING.md).

```powershell
dotnet publish EarTrumpet\EarTrumpet.csproj /p:PublishProfile=x64 /p:Platform=x64
```

Готовая программа появится в `.artifacts\base\x64`.

## Лицензия и авторы

[MIT](LICENSE), как у оригинала (включая его список исключённых компаний).

- EarTrumpet: © File-New-Project (Rafael Rivera, David Golden, Dave Amenta) и участники.
- Доработка: OLD_THE_CAT.
- Значки: [Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons) и
  [Fluent Emoji](https://github.com/microsoft/fluentui-emoji), © Microsoft, MIT. См.
  [ThirdPartyNotices.txt](EarTrumpet/ThirdPartyNotices.txt).
