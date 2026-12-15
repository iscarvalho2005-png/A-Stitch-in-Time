using UnityEngine;

// Guarda o volume geral e aplica-o logo ao arrancar o jogo,
// por isso o volume escolhido no menu vale para todas as cenas.
public static class VolumeSettings
{
    private const string Key = "masterVolume";

    public static float Load()
    {
        return PlayerPrefs.GetFloat(Key, 1f);
    }

    public static void Set(float value)
    {
        value = Mathf.Clamp01(value);
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(Key, value);
    }

    // Corre sozinho ao arrancar, sem precisares de o pôr em nenhum objeto
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        AudioListener.volume = Load();
    }
}