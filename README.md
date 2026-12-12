# Roblox Multi-Utility (`alpha v1.0`)

> **Note on Windows SmartScreen:** Because this open-source app does not use a paid Microsoft EV certificate, Windows SmartScreen may show a warning on first launch. Click **"More info"** ➔ **"Run anyway"**. You can verify the file safety anytime via the [VirusTotal Scan Report](https://www.virustotal.com/gui/file/fef2f1a5c03562bebb85e3dddc3e063d939e6d86760dc2d7a009420a3d1053d1/detection).


###  Quick Start (For Users)

1. Go to the [**Releases**](../../releases) tab on the right.
2. Download the standalone **`RobloxMultiUtility.exe`** (no .NET installation required).
3. Run as **Administrator** so global hotkeys (`F6` / `F7`) and hardware key simulations work inside Roblox.

![Platform](https://shields.io)
![Framework](https://shields.io)
![Version](https://shields.io)
![License](https://shields.io)

**Language / Язык:** [ English](#-english) | [ Русский](#-русский)

---

##  English

**Roblox Multi-Utility Pro** is a multi-threaded C# (WPF) desktop utility for automating actions and tracking progress without memory injection (powered strictly by safe WinAPI `SendInput`, DWM `PrintWindow`, and client log parsing).

###  Key Features

####  Place Hub & UI
* **Mini-HUD (`◰`):** Smoothly collapses into a compact `265×56 px` overlay above the game window displaying the remaining timer, current stat, and guard status.
* **Customization & Animations:** 3 visual themes (*Dark*, *OLED*, *Light*), HSV accent color picker, dynamic **RGB rainbow mode**, window opacity slider, and smooth hardware-accelerated WPF animations (`QuarticEase`).
* **Bilingual UI (EN / RU):** Instant switching between English and Russian across all screens.

####  Super Power Training Simulator (SPTS)
* **Calculator with Live Preview:** Supports suffixes from `K` up to `Dc` (`10^33`), showing estimated farm time, missing stat amount, and expected tokens before starting the timer.
* **Real-Time Progress Tracker:** Calculates farmed stats every second, auto-saves to `Current Stat`, and tracks lifetime totals across all **5 stats** (*Fist*, *Strength/Body*, *Psychic*, *Speed*, *Jump*) and tokens (`500/min`).
* **Background Session Guard:**
  * **Low HP Alert:** Monitors the top-right health bar for critical red/orange HP levels (works even when the Roblox window is covered by a full-screen browser via DWM `PrintWindow`).
  * **Death sensor:** Dual 2D HUD anchor (`MENU` button + bottom-right skull/crystal icons) immune to cursor hover, camera rotation, and day/night lighting changes.
  * **Anti-Disconnect:** Watches `%LOCALAPPDATA%\Roblox\logs` while filtering out background network noise caused by VPNs.
* **Custom Alarm:** Plays a user-selected `.mp3` / `.wav` audio file or a looping system alert at 100% volume upon goal completion, character death, or server disconnect.

####  Symphony Orchestra Simulator
* **Visual Auto-Player (`[F7]`):** High-speed 4-lane (`D`, `F`, `J`, `K`) GDI screen scanner with a `4 ms` polling loop and Hold-note tail support.
* **SOLO Mode:** Instant `0 ms` hit reaction on gold SOLO notes.
* **Adjustable Humanize (`0–45 ms`):** Random hit-jitter slider to simulate natural human timing.
* **Interactive Calibration:** Transparent overlay with draggable lane markers and `Hit Offset Y` adjustment.

####  Universal Anti-AFK (`[F6]`)
* Global `F6` hotkey to prevent Roblox's 20-minute idle disconnect (customizable `5–900s` interval, toggleable between Left Click and `Space` jump).

---

###  Project Architecture

Built following SOLID principles with strict separation (`1 class = 1 file`):

    RobloxMultiUtility/
    ├── Assets/
    │   ├── spts.png                   # Cover art for Super Power Training Simulator
    │   ├── orchestra.png              # Cover art for Symphony Orchestra Simulator
    │   └── architecture.drawio.png    # Thread & service architecture diagram (draw.io)
    ├── IConfigService.cs              # Configuration interface
    ├── JsonConfigService.cs           # JSON persistence in %APPDATA%\SPTS_Pro_Utility
    ├── AppSettings.cs                 # Application settings model
    ├── StatProfile.cs                 # Stat profile & lifetime farm model
    ├── IInputSimulator.cs             # Input simulation interface
    ├── WinApiInputSimulator.cs        # Low-level WinAPI SendInput (Hardware ScanCodes)
    ├── SptsCalculator.cs              # Suffix parser & time/tick calculator
    ├── SessionGuardService.cs         # Background session guard (PrintWindow + Logs)
    ├── OrchestraPlayerService.cs      # Symphony Orchestra visual auto-player
    ├── AntiAfkService.cs              # Background Anti-AFK service
    ├── UiBuilder.cs                   # UI style & place card factory
    ├── UiAnimator.cs                  # Smooth WPF animations (QuarticEase)
    ├── CalibrationOverlayWindow.cs    # Transparent D F J K calibration overlay
    └── MainWindow.xaml.cs             # Main window, Hub, Workspace & Mini-HUD

---

###  For Developers

If you plan to modify the source code, add new Roblox places, or adjust background worker logic:

* **Architecture Diagram:** A complete visual diagram of all threads (`UI Dispatcher`, `SPTS Timer`, `SessionGuard`, `Orchestra Bot`, `Anti-AFK`) and WinAPI interactions is located in the **`Assets/`** folder (`Assets/architecture.drawio.png` / `.drawio` source). Please review it before modifying background tasks to prevent UI thread deadlocks.
* **Building from Source:**
  1. Open `RobloxMultiUtility.sln` in **Visual Studio 2022** (requires **.NET 9.0 SDK**).
  2. To publish a standalone single-file `.exe`, run in terminal:

         dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none

  3. The compiled executable will be generated in `bin\Release\net8.0-windows\win-x64\publish\`.

---

###  Disclaimer
This utility interacts exclusively with the visual window layer and standard Windows input APIs. It does not modify Roblox client files or inject into process memory. Use responsibly.



---



###  Быстрый старт (Для пользователей)

1. Перейдите во вкладку [**Releases**](../../releases) справа.
2. Скачайте автономный файл **`RobloxMultiUtility.exe`** (не требует установки .NET).
3. Запустите от имени **администратора** для корректной работы глобальных клавиш `F6` / `F7` и эмуляции нажатий.

##  Русский

###  Быстрый старт (Для пользователей)

**Roblox Multi-Utility Pro** — многопоточная утилита на C# WPF для автоматизации рутинных действий и расчёта прогресса  без внедрения в память игры (используются только WinAPI `SendInput`, DWM `PrintWindow` и парсинг системных логов).

###  Основные возможности

####  Place Hub и интерфейс
* **Mini-HUD (Мини-виджет `◰`):** плавное сворачивание в компактную плашку поверх окна игры с отображением таймера, текущего стата и статуса защиты.
* **Кастомизация и анимации:** 3 темы (*Dark*, *OLED*, *Light*), HSV-палитра акцента, динамическая **RGB-подсветка**, настройка прозрачности окна и плавные аппаратные WPF-анимации (`QuarticEase`).
* **Двуязычный интерфейс (EN / RU):** мгновенное переключение языка на всех экранах.

####  Super Power Training Simulator (SPTS)
* **калькулятор с предпросмотром:** поддержка суффиксов от `K` до `Dc` (`10^33`), мгновенный предпросмотр времени фарма, недостающего стата и ожидаемых токенов ещё до запуска таймера.
* **Трекер в реальном времени:** автоматический подсчёт нафармленного прогресса каждую секунду, автозапись в `Current Stat` и накопительная статистика по всем **5 статам** (*Fist*, *Strength/Body*, *Psychic*, *Speed*, *Jump*) и токенам (`500/мин`).
* **Session Guard (Охрана сессии в фоне):**
  * **Low HP Alert:** отслеживание красной полоски критически низкого здоровья в углу окна (работает даже когда окно Roblox перекрыто браузером во весь экран через DWM `PrintWindow`).
  * **Датчик смерти:** двойной якорь 2D-интерфейса (кнопка `MENU` + иконка черепа/кристалла) с защитой от наведения курсора, поворотов камеры и смены дня/ночи.
  * **Anti-Disconnect:** мониторинг логов `%LOCALAPPDATA%\Roblox\logs` с фильтрацией фонового шума при включенном VPN.
* **Звуковой будильник:** воспроизведение пользовательского `.mp3` / `.wav` трека или цикличного сигнала на 100% громкости при достижении цели, смерти или кике.

####  Symphony Orchestra Simulator IN DEV. ЕЩЕ НЕ РАЗРАБОТАН ПОЛНОСТЬЮ
* **Визуальный авто-плеер (`[F7]`):**  GDI-захват 4 дорожек (`D`, `F`, `J`, `K`) с циклом опроса `4 мс` и поддержкой зажатия длинных нот.
* **Режим SOLO:** мгновенное срабатывание (`0 мс`).
* **Регулируемый Humanize (`0–45 мс`):** ползунок случайного разброса нажатий для имитации живой игры.
* **Интерактивная калибровка:** полупрозрачный оверлей с перетаскиваемыми маркерами дорожек и регулировкой упреждения (`Hit Offset Y`).

####  Universal Anti-AFK (`[F6]`)
* Глобальная горячая клавиша `F6` для предотвращения отключения за 20 минут бездействия (настраиваемый интервал `5–900 сек`, выбор между кликом ЛКМ и прыжком `Space`).

---

###  Архитектура проекта

Приложение построено по принципам SOLID с разделением (`1 класс = 1 файл`):

    RobloxMultiUtility/
    ├── Assets/
    │   ├── spts.png                   # Обложка Super Power Training Simulator
    │   ├── orchestra.png              # Обложка Symphony Orchestra Simulator
    │   └── architecture.drawio.png    # Архитектурная схема потоков и сервисов (draw.io)
    ├── IConfigService.cs              # Интерфейс конфигурации
    ├── JsonConfigService.cs           # Сериализация настроек в %APPDATA%\SPTS_Pro_Utility
    ├── AppSettings.cs                 # Модель настроек приложения
    ├── StatProfile.cs                 # Модель профиля стата и накопительного фарма
    ├── IInputSimulator.cs             # Интерфейс эмуляции ввода
    ├── WinApiInputSimulator.cs        # Низкоуровневый WinAPI SendInput (ScanCodes)
    ├── SptsCalculator.cs              # Парсер больших чисел и расчёт времени/тиков
    ├── SessionGuardService.cs         # Фоновая охрана сессии (PrintWindow + Logs)
    ├── OrchestraPlayerService.cs      # Бот для Symphony Orchestra Simulator
    ├── AntiAfkService.cs              # Фоновый сервис Анти-АФК
    ├── UiBuilder.cs                   # Фабрика стилей и карточек интерфейса
    ├── UiAnimator.cs                  # Плавные WPF-анимации (QuarticEase)
    ├── CalibrationOverlayWindow.cs    # Прозрачное окно калибровки D F J K
    └── MainWindow.xaml.cs             # Главное окно, Hub, Workspace и Mini-HUD

---

###  Для разработчиков

Если вы планируете дорабатывать утилиту, добавлять новые плейсы или менять логику фоновых сервисов:

* **Схема архитектуры:** визуальная диаграмма всех потоков (`UI Dispatcher`, `SPTS Timer`, `SessionGuard`, `Orchestra Bot`, `Anti-AFK`) и взаимодействий с WinAPI находится в папке **`Assets/`** (файл `Assets/architecture.drawio.png` или исходный `.drawio` файл). Перед внесением изменений в фоновые задачи рекомендуется сверяться с ней, чтобы избежать блокировок UI-потока.
* **Локальная сборка из исходников:**
  1. Откройте `RobloxMultiUtility.sln` в **Visual Studio 2022** (требуется **.NET 9.0 SDK**).
  2. Соберите автономный одиночный `.exe` через терминал:

         dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none

  3. Готовый исполняемый файл появится в `bin\Release\net8.0-windows\win-x64\publish\`.

---

###  Дисклеймер
Утилита взаимодействует исключительно с визуальным слоем окна и стандартным вводом Windows, не модифицирует файлы клиента Roblox и не внедряется в память процесса. Используйте ответственно.
