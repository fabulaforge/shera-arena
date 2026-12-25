using UnityEngine;

[System.Serializable]
public sealed class RoundDefinition
{
    public int round;
    public string name;
    public int enemyHealth;
    public int enemyDamage;
}

[System.Serializable]
public sealed class RoundState
{
    public int schemaVersion = 2;
    public int checkpointRound = 1;
    public int clearedRounds;

    // Upgrade ranks introduced after the original v1 save format.
    public int damageRanks = 0;
    public int armorRanks = 0;
    public int dashRanks = 0;

    public int savedPlayerHealth = 100;

    // 0 Normal, 1 Fácil, 2 Difícil. Missing JSON stays Normal.
    public int difficulty = 0;

    // Retained so existing code and legacy v1 JSON remain compatible.
    public float healthMultiplier = 1f;
    public float damageMultiplier = 1f;

    public static int MaxHealth(int round)
    {
        round = Mathf.Clamp(round, 1, ArenaRoundManager.TotalRounds);
        return 100 + 8 * (round - 1);
    }
}

public interface ICheckpointStore
{
    RoundState Load();
    void Save(RoundState state);
}

public sealed class PlayerPrefsCheckpointStore : ICheckpointStore
{
    const string CurrentKey = "Arena.RoundState.v2";
    const string LegacyKey = "Arena.RoundState.v1";
    static int MaxRound => ArenaRoundManager.TotalRounds + 1;
    const int MaxRank = 100;

    public void Clear()
    {
        PlayerPrefs.DeleteKey(CurrentKey);
        PlayerPrefs.DeleteKey(LegacyKey);
        PlayerPrefs.Save();
    }

    public RoundState Load()
    {
        if (PlayerPrefs.HasKey(CurrentKey))
        {
            RoundState current = TryRead(PlayerPrefs.GetString(CurrentKey));
            if (current != null && current.schemaVersion >= 2 && Valid(current, false))
            {
                Normalize(current, false);
                return current;
            }
        }

        if (PlayerPrefs.HasKey(LegacyKey))
        {
            RoundState legacy = TryRead(PlayerPrefs.GetString(LegacyKey));
            if (legacy != null && Valid(legacy, true))
            {
                MigrateLegacy(legacy);
                Normalize(legacy, false);
                return legacy;
            }
        }

        return new RoundState();
    }

    public void Save(RoundState state)
    {
        if (state == null) return;
        Normalize(state, false);
        state.schemaVersion = 2;
        PlayerPrefs.SetString(CurrentKey, JsonUtility.ToJson(state));
        PlayerPrefs.Save();
    }

    static RoundState TryRead(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            return JsonUtility.FromJson<RoundState>(json);
        }
        catch
        {
            return null;
        }
    }

    static bool Valid(RoundState state, bool legacy)
    {
        if (state == null || state.checkpointRound < 1 || state.checkpointRound > MaxRound ||
            state.clearedRounds < 0 || state.clearedRounds > ArenaRoundManager.TotalRounds || state.savedPlayerHealth < 0 ||
            !Finite(state.healthMultiplier) || !Finite(state.damageMultiplier))
            return false;

        if (legacy)
        {
            return state.healthMultiplier >= .01f && state.healthMultiplier <= 100f &&
                   state.damageMultiplier >= .01f && state.damageMultiplier <= 100f;
        }

        return state.schemaVersion >= 2 && state.savedPlayerHealth <= RoundState.MaxHealth(state.checkpointRound) &&
               state.damageRanks >= 0 && state.damageRanks <= MaxRank &&
               state.armorRanks >= 0 && state.armorRanks <= MaxRank &&
               state.dashRanks >= 0 && state.dashRanks <= MaxRank;
    }

    static void MigrateLegacy(RoundState state)
    {
        // v1 had no rank fields. Convert its damage multiplier to the nearest
        // equivalent rank; healthMultiplier represented enemy scaling, not armor.
        state.damageRanks = Mathf.Clamp(Mathf.RoundToInt((state.damageMultiplier - 1f) / .05f), 0, MaxRank);
        state.armorRanks = 0;
        state.dashRanks = 0;
        state.difficulty = DificultadArena.Normal;
        state.savedPlayerHealth = Mathf.Clamp(state.savedPlayerHealth, 0, 100);
        state.schemaVersion = 2;
    }

    static void Normalize(RoundState state, bool legacy)
    {
        state.checkpointRound = Mathf.Clamp(state.checkpointRound, 1, MaxRound);
        state.clearedRounds = Mathf.Clamp(state.clearedRounds, 0, ArenaRoundManager.TotalRounds);
        state.damageRanks = Mathf.Clamp(state.damageRanks, 0, MaxRank);
        state.armorRanks = Mathf.Clamp(state.armorRanks, 0, MaxRank);
        state.dashRanks = Mathf.Clamp(state.dashRanks, 0, MaxRank);
        state.difficulty = DificultadArena.Clamp(state.difficulty);
        state.savedPlayerHealth = Mathf.Clamp(state.savedPlayerHealth, 0, RoundState.MaxHealth(state.checkpointRound));
        if (!Finite(state.healthMultiplier)) state.healthMultiplier = 1f;
        if (!Finite(state.damageMultiplier)) state.damageMultiplier = 1f;
        state.healthMultiplier = Mathf.Clamp(state.healthMultiplier, .01f, 100f);
        state.damageMultiplier = Mathf.Clamp(state.damageMultiplier, .01f, 100f);
        state.schemaVersion = 2;
    }

    static bool Finite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

}