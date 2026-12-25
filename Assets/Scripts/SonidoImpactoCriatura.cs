using UnityEngine;

/// <summary>Plays a creature-specific hit sound when that creature loses health.</summary>
[DisallowMultipleComponent]
public sealed class SonidoImpactoCriatura : MonoBehaviour
{
    public static int Reproducciones { get; private set; }
    public static string UltimoClip { get; private set; }

    static readonly string[] ClipByRound =
    {
        "01_Goblin", "02_Kobold", "03_Lobo", "04_Esqueleto", "05_Orco",
        "06_GoblinExplorador", "07_Jabali", "08_KoboldOscuro", "09_Bandido", "10_Troll",
        "11_Lagarto", "12_Hiena", "13_Hobgoblin", "14_Escorpion", "15_Ogro",
        "16_Caballero", "17_JabaliAcorazado", "18_Minotauro", "19_TrollBerserker", "20_SenorOrco"
    };

    AudioSource fuente;
    AudioClip clip;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Reproducciones = 0;
        UltimoClip = null;
    }

    public void Preparar(int round)
    {
        if (!fuente)
        {
            fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.spatialBlend = 0.78f;
            fuente.dopplerLevel = 0f;
            fuente.volume = 0.88f;
            fuente.rolloffMode = AudioRolloffMode.Linear;
            fuente.minDistance = 1.4f;
            fuente.maxDistance = 18f;
        }

        round = Mathf.Clamp(round, 1, ClipByRound.Length);
        clip = Resources.Load<AudioClip>("SheraAudio/Criaturas/" + ClipByRound[round - 1]);
        if (!clip) Debug.LogWarning("SonidoImpactoCriatura: falta el clip de la ronda " + round, this);
    }

    public void Reproducir()
    {
        if (!clip || !fuente) return;
        fuente.PlayOneShot(clip);
        Reproducciones++;
        UltimoClip = clip.name;
    }
}
