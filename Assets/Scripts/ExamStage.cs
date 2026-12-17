using System.Collections.Generic;
using UnityEngine;

internal enum ExamDevice
{
    None,
    SmartGlasses,
    Smartwatch,
    Earbud,
    Smartphone,
    ButtonCamera
}

internal sealed class ExamStage
{
    private const string ToeicUnlockedKey = "AISeeYou.TOEICUnlocked";
    private const string CsatUnlockedKey = "AISeeYou.CSATUnlocked";

    internal static readonly ExamStage Training = new(0, "조작 연습", "조작 연습", "PracticeRoom", 0f,
        ExamDevice.SmartGlasses);

    internal static readonly ExamStage University = new(1, "대학 시험", "대학 시험", "UniversityExam", 90f,
        ExamDevice.SmartGlasses, ExamDevice.SmartGlasses);

    internal static readonly ExamStage Toeic = new(2, "TOEIC 시험", "TOEIC 시험", "ToeicExam", 60f,
        ExamDevice.SmartGlasses, ExamDevice.Smartwatch, ExamDevice.Earbud, ExamDevice.Smartphone);

    internal static readonly ExamStage Csat = new(3, "수능 시험", "수능 시험", "CsatExam", 60f,
        ExamDevice.SmartGlasses, ExamDevice.Smartwatch, ExamDevice.Earbud, ExamDevice.Smartphone);

    internal int Number { get; }
    internal string Name { get; }
    internal string BoardTitle { get; }
    internal string SceneName { get; }
    internal float Duration { get; }
    internal bool IsTraining => this == Training;
    internal (float minWait, float maxWait, float duration, float radius, float hideChance) Behavior =>
        this == Csat ? (15f, 25f, 1.2f, 4f, 0.95f) :
        this == Toeic ? (8f, 15f, 1.8f, 3f, 0.80f) :
        IsTraining ? (2f, 2f, 2.6f, 0f, 0f) :
        (4f, 8f, 2.6f, 2.5f, 0.70f);
    internal bool ShowTargetCount => this != Csat;
    internal bool IsUnlocked => this == University || IsTraining || PlayerPrefs.GetInt(UnlockKey, 0) == 1;

    private string UnlockKey => this == Toeic ? ToeicUnlockedKey : CsatUnlockedKey;
    private readonly ExamDevice[] devices;

    private ExamStage(int number, string name, string boardTitle, string sceneName, float duration, params ExamDevice[] devices)
    {
        Number = number;
        Name = name;
        BoardTitle = boardTitle;
        SceneName = sceneName;
        Duration = duration;
        this.devices = devices;
    }

    internal IReadOnlyList<ExamDevice> CreateDeviceRoster()
    {
        if (this != Csat)
            return devices;

        int count = Random.Range(2, 5);
        var available = new List<ExamDevice>(devices);
        var roster = new ExamDevice[count];
        roster[0] = ExamDevice.ButtonCamera;
        for (int i = 1; i < count; i++)
        {
            int pick = Random.Range(0, available.Count);
            roster[i] = available[pick];
            available.RemoveAt(pick);
        }
        return roster;
    }

    internal ExamStage Next => this == University ? Toeic : this == Toeic ? Csat : null;

    internal ExamStage UnlockNext()
    {
        ExamStage next = Next;
        if (next == null || next.IsUnlocked)
            return null;

        PlayerPrefs.SetInt(next.UnlockKey, 1);
        PlayerPrefs.Save();
        return next;
    }

    internal static ExamStage FromScene(string sceneName)
    {
        if (sceneName == Training.SceneName)
            return Training;
        if (sceneName == Toeic.SceneName)
            return Toeic;
        if (sceneName == Csat.SceneName)
            return Csat;
        return University;
    }
}
