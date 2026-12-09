using System;
using System.Collections.Generic;
using UnityEngine;

// Три языка: en, ru, kk. Выбор сохраняется в SaveData.language.
public static class Localization
{
    public static event Action Changed;
    public static string Current { get; private set; } = "en";

    private static bool loadedFromSave;

    // порядок в массиве: [en, ru, kk]
    private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
    {
        { "play",           new[] { "Play",               "Играть",              "Ойнау" } },
        { "levels",         new[] { "Levels",             "Уровни",              "Деңгейлер" } },
        { "level",          new[] { "Level",              "Уровень",             "Деңгей" } },
        { "options",       new[] { "Options",           "Настройки",           "Баптаулар" } },
        { "save",           new[] { "Save",               "Сохранить",           "Сақтау" } },
        { "reset",          new[] { "Reset ",     "Сбросить",   "жою" } },
        { "sound_effects",  new[] { "Sound effects",      "Звуковые эффекты",    "Дыбыс әсерлері" } },
        { "music",          new[] { "Music",              "Музыка",              "Музыка" } },
        { "sfx",           new[] { "sfx",               "Звук",      "Дыбыс" } },
        { "quit",           new[] { "Quit",               "Выход",               "Шығу" } },
        { "language",       new[] { "Language",           "Язык",                "Тіл" } },
        { "watch_ad_heal",  new[] { "ad",     "Реклама",    "Жарнама" } },
        { "you_died",       new[] { "You lost",           "Вы проиграли",        "Жеңілдіңіз" } },
        { "level_complete", new[] { "Level complete!",    "Уровень пройден!",    "Деңгей өтілді!" } },
    };

    private static int Index(string code)
    {
        if (code == "ru") return 1;
        if (code == "kk") return 2;
        return 0;
    }

    // Берём язык из сохранения (если оно уже загружено), иначе язык телефона
    public static void Init()
    {
        if (loadedFromSave) return;

        SaveData data = SaveManager.Instance != null ? SaveManager.Instance.currentData : null;
        if (data == null)
        {
            Current = FromSystem();
            return;
        }

        loadedFromSave = true;
        Current = string.IsNullOrEmpty(data.language) ? FromSystem() : data.language;
    }

    private static string FromSystem()
    {
        // в Unity нет SystemLanguage.Kazakh, поэтому по умолчанию: русский телефон -> ru, иначе en
        return Application.systemLanguage == SystemLanguage.Russian ? "ru" : "en";
    }

    public static string Get(string key)
    {
        Init();
        if (!Table.TryGetValue(key, out string[] values)) return key;
        return values[Index(Current)];
    }

    public static void SetLanguage(string code)
    {
        if (code != "en" && code != "ru" && code != "kk") return;

        Current = code;
        loadedFromSave = true;

        if (SaveManager.Instance != null && SaveManager.Instance.currentData != null)
        {
            SaveManager.Instance.currentData.language = code;
            SaveManager.Instance.SaveGame();
        }

        Changed?.Invoke();
    }
}