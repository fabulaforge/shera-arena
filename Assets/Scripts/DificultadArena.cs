using UnityEngine;

/// <summary>Match difficulty chosen at the start. Normal is 0 so older saves stay on Normal.</summary>
public static class DificultadArena
{
    public const int Normal = 0;
    public const int Facil = 1;
    public const int Dificil = 2;

    static readonly int[] FacilVida =
    {
        50, 54, 58, 62, 70, 66, 72, 76, 80, 90,
        86, 92, 96, 100, 112, 106, 114, 120, 126, 150
    };
    static readonly int[] FacilDano =
    {
        3, 3, 3, 4, 4, 4, 4, 4, 5, 5,
        5, 5, 5, 5, 6, 6, 6, 6, 6, 8
    };
    static readonly int[] NormalVida =
    {
        76, 82, 88, 94, 106, 100, 108, 114, 120, 134,
        128, 136, 142, 148, 164, 156, 166, 174, 182, 210
    };
    static readonly int[] NormalDano =
    {
        6, 7, 7, 7, 8, 8, 8, 9, 9, 9,
        10, 10, 10, 10, 11, 11, 11, 11, 11, 13
    };
    static readonly int[] DificilVida =
    {
        86, 92, 98, 104, 118, 112, 120, 126, 132, 148,
        142, 150, 156, 164, 182, 174, 186, 180, 190, 220
    };
    static readonly int[] DificilDano =
    {
        10, 10, 11, 11, 12, 12, 13, 13, 14, 15,
        15, 16, 16, 17, 18, 20, 24, 100, 118, 126
    };

    public static int Clamp(int value)
    {
        return value == Facil || value == Dificil ? value : Normal;
    }

    public static string Nombre(int value)
    {
        switch (Clamp(value))
        {
            case Facil: return "Fácil";
            case Dificil: return "Difícil";
            default: return "Normal";
        }
    }

    public static int Vida(int round, int difficulty)
    {
        round = Mathf.Clamp(round, 1, ArenaRoundManager.TotalRounds);
        switch (Clamp(difficulty))
        {
            case Facil: return FacilVida[round - 1];
            case Dificil: return DificilVida[round - 1];
            default: return NormalVida[round - 1];
        }
    }

    public static int Dano(int round, int difficulty)
    {
        round = Mathf.Clamp(round, 1, ArenaRoundManager.TotalRounds);
        switch (Clamp(difficulty))
        {
            case Facil: return FacilDano[round - 1];
            case Dificil: return DificilDano[round - 1];
            default: return NormalDano[round - 1];
        }
    }
}
