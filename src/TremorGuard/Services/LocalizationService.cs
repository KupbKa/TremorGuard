using System;
using System.Collections.Generic;

namespace TremorGuard.Services
{
    public static class LocalizationService
    {
        public static string CurrentLanguage { get; set; } = "en";

        public static bool IsRussian =>
            string.Equals(CurrentLanguage, "ru", StringComparison.OrdinalIgnoreCase);

        private static readonly Dictionary<string, (string En, string Ru)> Strings =
            new Dictionary<string, (string En, string Ru)>
            {
                ["AppTitle"] = ("TremorGuard — Input Accessibility", "TremorGuard — Адаптация ввода"),
                ["AlreadyRunning"] = (
                    "TremorGuard is already running. Check the system tray icon near the clock.",
                    "TremorGuard уже запущен. Иконка находится в системном трее (возле часов)."),

                ["StatusActive"] = ("▶ FILTERS ACTIVE", "▶ ФИЛЬТРЫ АКТИВНЫ"),
                ["StatusPaused"] = ("⏸ FILTERS PAUSED", "⏸ ФИЛЬТРЫ НА ПАУЗЕ"),
                ["BtnPause"] = ("⏸ Pause Filters", "⏸ Поставить на паузу"),
                ["BtnResume"] = ("▶ Enable Filters", "▶ Включить фильтры"),
                ["StatsFormat"] = (
                    "Filtered: {0} clicks, {1} key presses · Pause: Ctrl+Alt+P",
                    "Отфильтровано: {0} кликов, {1} нажатий клавиш · Пауза: Ctrl+Alt+P"),

                ["ThemeDark"] = ("Theme: Dark", "Тема: Тёмная"),
                ["ThemeLight"] = ("Theme: Light", "Тема: Светлая"),
                ["ThemeContrast"] = ("Theme: Contrast", "Тема: Контраст"),

                ["CalCardTitle"] = ("Not sure which values to choose?", "Не знаете, какие значения выбрать?"),
                ["CalCardDesc"] = (
                    "Take an 8-second test: just hold the mouse steady in one place and the program will measure tremor and accidental clicks automatically.",
                    "Пройдите 8-секундный тест: просто держите мышку на одном месте, а программа сама замерит дрожь и случайные клики."),
                ["BtnCalibrate"] = ("🎯 Auto-Tune for Hand", "🎯 Автонастройка под руку"),

                ["ChkMouseSmooth"] = ("Smooth mouse cursor tremor", "Сглаживание тремора курсора мыши"),
                ["LblSmoothStrength"] = ("Smoothing strength:", "Сила сглаживания:"),
                ["LblDeadzone"] = ("Hold-still deadzone:", "Зона нечувствительности:"),
                ["ChkJerkFilter"] = ("Suppress sudden spastic cursor jerks", "Подавлять резкие спастические рывки курсора"),
                ["LblJerkSpeed"] = ("Jerk speed threshold:", "Порог рывка (скорость):"),

                ["ChkUiAssist"] = ("Slow down cursor over small buttons and links", "Замедлять курсор над мелкими кнопками и ссылками"),
                ["LblButtonSpeed"] = ("Speed on buttons:", "Скорость на кнопке:"),

                ["ChkClickFilter"] = ("Block accidental double mouse clicks", "Отсекать случайные двойные клики мыши"),
                ["LblBlockRepeat"] = ("Block repeat within:", "Блокировать повтор до:"),
                ["ChkClickOnSpike"] = ("Block accidental click during sudden mouse jerk", "Блокировать случайный клик во время резкого рывка мыши"),
                ["ChkClickFreeze"] = ("Freeze cursor in place on click (anti-slip)", "Фиксировать курсор на месте в момент клика (анти-срыв)"),
                ["LblClickHold"] = ("Hold click position:", "Удерживать точку клика:"),

                ["ChkKeyFilter"] = ("Block accidental double key presses", "Отсекать случайные двойные нажатия клавиш"),
                ["ChkStartup"] = ("Start with Windows (minimized to tray)", "Запускать вместе с Windows (свёрнутым в трей)"),

                ["BtnReset"] = ("↺ Reset to Defaults", "↺ Сбросить по умолчанию"),
                ["BtnHideTray"] = ("▼ Minimize to Tray", "▼ Свернуть в трей"),
                ["BtnExit"] = ("✕ Exit", "✕ Выход"),

                ["UnitPxPerSec"] = ("{0} px/s", "{0} px/с"),
                ["UnitMs"] = ("{0} ms", "{0} мс"),

                ["TrayOpen"] = ("Open Settings", "Открыть настройки"),
                ["TrayPause"] = ("Pause Filters (Ctrl+Alt+P)", "Пауза фильтров (Ctrl+Alt+P)"),
                ["TrayResume"] = ("Enable Filters (Ctrl+Alt+P)", "Включить фильтры (Ctrl+Alt+P)"),
                ["TrayExit"] = ("Exit", "Выход"),
                ["TrayTooltipActive"] = ("TremorGuard — filters active", "TremorGuard — фильтры активны"),
                ["TrayTooltipPaused"] = ("TremorGuard — paused", "TremorGuard — на паузе"),

                ["CalTitle"] = ("Hand Auto-Calibration", "Автонастройка под руку"),
                ["CalHeader"] = ("Auto-tune filters for your hand", "Автонастройка фильтров под вашу руку"),
                ["CalIntro"] = (
                    "Hold the mouse as you normally do, press \"Start Test\" and try to keep the cursor in one spot for 8 seconds.\n\nIf your hand shakes or your fingers accidentally press buttons — do not hold back, the program will record everything and configure itself for you.",
                    "Возьмите мышку так, как обычно работаете, нажмите «Начать тест» и просто постарайтесь 8 секунд держать курсор на одном месте.\n\nЕсли рука дёргается или пальцы случайно нажимают кнопки — не сдерживайте их, программа всё запишет и сама подберёт нужные настройки."),
                ["CalPrepare"] = (
                    "Get ready: place your hand on the mouse and do not press buttons...",
                    "Приготовьтесь: положите руку на мышку и не нажимайте кнопки..."),
                ["CalRecording"] = (
                    "Hold the mouse steady in one place.\nIf your hand shakes or fingers accidentally click — that is normal, the program is recording.",
                    "Держите мышку на одном месте.\nЕсли рука дёргается или пальцы случайно нажимают кнопки — это нормально, программа всё записывает."),
                ["CalStartIn"] = ("Starts in {0:F1} sec", "Старт через {0:F1} сек"),
                ["CalSecLeft"] = ("{0:F1} sec", "{0:F1} сек"),
                ["CalLiveStats"] = (
                    "Max deviation: {0:F0} px · Accidental clicks: {1}",
                    "Макс. отклонение: {0:F0} px · Случайных кликов: {1}"),
                ["CalFinished"] = ("Test complete! Recommended settings:", "Тест завершён! Рекомендуемые настройки:"),
                ["CalBtnCancel"] = ("✕ Cancel", "✕ Отмена"),
                ["CalBtnRetry"] = ("↺ Retry", "↺ Повторить"),
                ["CalBtnStart"] = ("▶ Start Test (8 sec)", "▶ Начать тест (8 сек)"),
                ["CalBtnApply"] = ("✓ Apply Settings", "✓ Применить настройки"),

                ["CalSummary"] = (
                    "• Hand tremor (90%): {0:F1} px (peak speed: {1:F0} px/s)\n" +
                    "• Accidental clicks during test: {2}\n\n" +
                    "Recommended values:\n" +
                    "— Smoothing: {3}%, deadzone: {4} px\n" +
                    "— Jerk threshold: {5} px/s, button speed: {6}%\n" +
                    "— Click debounce: {7} ms, click freeze: {8} ms",

                    "• Зафиксировано колебаний руки (90%): {0:F1} px (пик скорости: {1:F0} px/с)\n" +
                    "• Случайных кликов за тест: {2}\n\n" +
                    "Подобраны параметры:\n" +
                    "— Сглаживание: {3}%, зона удержания: {4} px\n" +
                    "— Порог рывка: {5} px/с, скорость на кнопках: {6}%\n" +
                    "— Анти-дребезг кликов: {7} мс, удержание клика: {8} мс")
            };

        public static string T(string key)
        {
            if (Strings.TryGetValue(key, out var pair))
            {
                return IsRussian ? pair.Ru : pair.En;
            }
            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }
    }
}
