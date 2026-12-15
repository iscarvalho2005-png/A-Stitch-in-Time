using System;
using System.Collections.Generic;
using UnityEngine;

public static class StoryFlags
{
    private static readonly HashSet<string> flags = new HashSet<string>();
    public static event Action<string> FlagSet;

    public static bool Has(string flag) => flags.Contains(flag);

    public static void Set(string flag)
    {
        if (flags.Add(flag)) FlagSet?.Invoke(flag);
    }

    // Corre sozinho ao arrancar o jogo, sem precisares de o pôr em nenhum objeto
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        flags.Clear();
        DialogueBox.Closed -= OnDialogueClosed;
        DialogueBox.Closed += OnDialogueClosed;
    }

    private static void OnDialogueClosed(string speaker)
    {
        Set("dialogue:any");
        Set("dialogue:" + speaker);
    }
}