# Карта проекта

## Структура файлов
- `GEMINI.md` — системные правила проекта (Часть I и Часть II)
- `PROJECT_MAP.md` — карта проекта и текущий статус
- `.gitignore` — исключения Git (bin/obj/output/медиа)
- `src/TremorGuard.slnx` — решение проекта
- `src/TremorGuard/TremorGuard.csproj` — WPF-проект на `net472` (без NuGet)
- `src/TremorGuard/App.xaml` / `App.xaml.cs` — точка входа, single-instance Mutex, `--minimized`
- `src/TremorGuard/MainWindow.xaml` / `MainWindow.xaml.cs` — адаптивное окно настроек и координация фильтров
- `src/TremorGuard/CalibrationWindow.xaml` / `CalibrationWindow.xaml.cs` — мастер 8-секундной автонастройки под руку
- `src/TremorGuard/Hooks/` — `NativeMethods`, `MouseHook`, `KeyboardHook`, `HotkeyManager`
- `src/TremorGuard/Filters/` — `OneEuroFilter`, `MouseSmoother`, `InputDebouncer`, `UiTargetAssist`
- `src/TremorGuard/Models/AppSettings.cs` — модель настроек
- `src/TremorGuard/Services/` — `SettingsService`, `StartupService`, `TrayService`, `ProfileService`, `ClickAssistService`, `SlowKeysService`, `DwellIndicatorWindow`, `HandCalibrationService`, `LocalizationService`, `LocalizationData.Core`, `LocalizationData.Extra`, `UiScaleHelper`, `StatusToastWindow`, `WindowThemeHelper`
- `src/TremorGuard/Assets/app.ico` — минимальная 3-размерная иконка приложения (7.8 КБ)

## Ключевые элементы и связи
- `MouseHook` (`WH_MOUSE_LL`) -> `UiTargetAssist` + `MouseSmoother` (накопление дельты + One Euro Filter + ограничитель рывков) + `InputDebouncer` (debounce + защита от клика при рывке)
- `KeyboardHook` (`WH_KEYBOARD_LL`) -> `InputDebouncer` (отсечение повторных нажатий с сохранением парности Down/Up)
- `HotkeyManager` -> глобальная клавиша `Ctrl+Alt+P` для мгновенной паузы/включения

## Правила проекта
- Целевая ОС: Windows 10+ на встроенном `.NET Framework 4.7.2` (`net472`), без сторонних зависимостей
- Язык кода: C# (имена на английском), интерфейс и общение на русском
- Модульность: файлы до 300–400 строк, обязательный `dotnet build`

## Текущий статус
- Разделены настройки на главный экран и сворачиваемую панель «Дополнительные опции»
- Добавлен фильтр случайной прокрутки колёсика (`ScrollFilterEnabled` в `MouseHook`/`InputDebouncer`)
- Добавлены звуковой сигнал и всплывающее уведомление (`StatusToastWindow`) при переключении паузы (`Ctrl+Alt+P`)
- Добавлены быстрые профили (`ProfileService`: Мягкий, Сбалансированный, Сильный тремор, Минимум задержек) в главное окно и меню трея
- Добавлены кольцо прогресса для Dwell Click (`DwellIndicatorWindow`), фильтр случайного касания клавиш (`SlowKeysService`) и блокировка средней/боковых кнопок мыши (`BlockExtraMouseButtons`)
- Собрано без ошибок (`TremorGuard.exe`, 0 предупреждений)

## Тупики и запрещённые подходы
- Не вызывать UI Automation синхронно внутри `WH_MOUSE_LL` (риск таймаута хука Windows)
- Не полагаться на `DwmSetWindowAttribute` (`DWMWA_USE_IMMERSIVE_DARK_MODE` / `DWMWA_CAPTION_COLOR`) в Windows 10: фон шапки остаётся белым, а системные кнопки становятся невидимыми (белыми на белом) — использовать `WindowChrome`
