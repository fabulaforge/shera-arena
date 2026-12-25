using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CombatHUD : MonoBehaviour
{
    HealthComponent playerHealth, enemyHealth;
    Image playerFill, enemyFill, guardFill;
    Image playerPulse, enemyPulse;
    RectTransform playerFillRect, enemyFillRect, guardFillRect;
    Text playerLabel, enemyLabel, roundLabel, guardLabel, resultLabel;
    GuardiaDashSchera defense;
    ArenaRoundManager rounds;
    int lastPlayer = -1, lastEnemy = -1;
    float playerPulseUntil, enemyPulseUntil;

    void Awake()
    {
        Canvas canvas = GetComponentInChildren<Canvas>();
        if (!canvas)
        {
            GameObject go = new GameObject("Combat HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
        }
        EstiloUIArena.ApplyCanvas(canvas);
        canvas.sortingOrder = 50;

        Image card = EstiloUIArena.MakeImage("HUD Card", canvas.transform, EstiloUIArena.RoundedSoft, EstiloUIArena.Panel);
        RectTransform cardRect = card.rectTransform;
        cardRect.anchorMin = cardRect.anchorMax = new Vector2(0f, 1f);
        cardRect.pivot = new Vector2(0f, 1f);
        cardRect.anchoredPosition = new Vector2(28f, -24f);
        cardRect.sizeDelta = new Vector2(460f, 196f);

        roundLabel = EstiloUIArena.MakeText("Round", card.transform, 20, TextAnchor.MiddleLeft, EstiloUIArena.Accent);
        PlaceTop(roundLabel.rectTransform, 18f, -14f, 420f, 26f);

        playerLabel = EstiloUIArena.MakeText("Player Health", card.transform, 16, TextAnchor.MiddleLeft, EstiloUIArena.TextPrimary);
        PlaceTop(playerLabel.rectTransform, 18f, -44f, 380f, 22f);
        playerFill = MakeBar(card.transform, "Player Bar", -70f, EstiloUIArena.PlayerFill, out playerFillRect, out playerPulse);

        enemyLabel = EstiloUIArena.MakeText("Enemy Health", card.transform, 16, TextAnchor.MiddleLeft, EstiloUIArena.TextPrimary);
        PlaceTop(enemyLabel.rectTransform, 18f, -100f, 380f, 22f);
        enemyFill = MakeBar(card.transform, "Enemy Bar", -126f, EstiloUIArena.EnemyFill, out enemyFillRect, out enemyPulse);

        guardLabel = EstiloUIArena.MakeText("Guard", card.transform, 15, TextAnchor.MiddleLeft, EstiloUIArena.TextMuted);
        PlaceTop(guardLabel.rectTransform, 18f, -154f, 380f, 20f);
        guardFill = MakeBar(card.transform, "Guard Bar", -176f, EstiloUIArena.GuardFill, out guardFillRect, out _);

        resultLabel = EstiloUIArena.MakeText("Result", canvas.transform, 42, TextAnchor.MiddleCenter, EstiloUIArena.TextPrimary);
        RectTransform resultRect = resultLabel.rectTransform;
        resultRect.anchorMin = resultRect.anchorMax = new Vector2(0.5f, 0.58f);
        resultRect.sizeDelta = new Vector2(520f, 70f);
    }

    static void PlaceTop(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(w, h);
    }

    Image MakeBar(Transform parent, string name, float y, Sprite fillSprite, out RectTransform fillRect, out Image pulse)
    {
        Image track = EstiloUIArena.MakeImage(name + " Background", parent, EstiloUIArena.Rounded, EstiloUIArena.Track);
        PlaceTop(track.rectTransform, 18f, y, 384f, 18f);
        track.gameObject.AddComponent<RectMask2D>();

        Image fill = EstiloUIArena.MakeImage(name + " Fill", track.transform, fillSprite, Color.white);
        fillRect = fill.rectTransform;
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.anchoredPosition = Vector2.zero;
        fillRect.sizeDelta = new Vector2(384f, 0f);

        pulse = EstiloUIArena.MakeImage(name + " Pulse", track.transform, EstiloUIArena.White, new Color(1f, 1f, 1f, 0f));
        EstiloUIArena.Stretch(pulse.rectTransform);
        return fill;
    }

    void Update()
    {
        if (!rounds) rounds = FindAnyObjectByType<ArenaRoundManager>();
        if (rounds && rounds.player)
        {
            HealthComponent found = rounds.player.GetComponent<HealthComponent>();
            if (found != playerHealth)
            {
                if (playerHealth) playerHealth.Changed -= Refresh;
                playerHealth = found;
                if (playerHealth) playerHealth.Changed += Refresh;
                lastPlayer = playerHealth ? playerHealth.Current : -1;
            }
            defense = rounds.player.GetComponent<GuardiaDashSchera>();
        }
        HealthComponent foundEnemy = rounds && rounds.CurrentEnemy ? rounds.CurrentEnemy.GetComponent<HealthComponent>() : null;
        if (foundEnemy != enemyHealth)
        {
            if (enemyHealth) enemyHealth.Changed -= Refresh;
            enemyHealth = foundEnemy;
            if (enemyHealth) enemyHealth.Changed += Refresh;
            lastEnemy = enemyHealth ? enemyHealth.Current : -1;
        }
        Refresh(playerHealth); Refresh(enemyHealth);
        if (playerLabel) playerLabel.text = playerHealth ? $"Shera   {playerHealth.Current}/{playerHealth.Max}" : "Shera   --/--";
        if (enemyLabel) enemyLabel.text = enemyHealth ? $"{enemyHealth.gameObject.name}   {enemyHealth.Current}/{enemyHealth.Max}" : "Criatura   --/--";
        if (roundLabel)
        {
            if (rounds && rounds.State != null)
                roundLabel.text = $"RONDA {Mathf.Min(rounds.State.checkpointRound, ArenaRoundManager.TotalRounds)}  ·  {DificultadArena.Nombre(rounds.State.difficulty)}";
            else
                roundLabel.text = "RONDA --";
        }
        if (guardLabel) guardLabel.text = defense && defense.GuardBreakRemaining > 0f ? $"Guardia rota  {defense.GuardBreakRemaining:0.0}s" : defense ? $"Cargas de guardia  {defense.GuardHitsRemaining}/3" : "Guardia --";
        SetBar(guardFillRect, defense ? Mathf.Clamp01(defense.GuardHitsRemaining / 3f) : 0f);
        if (resultLabel) resultLabel.text = rounds && rounds.Defeated ? "DERROTA" : rounds && rounds.Victorious ? "VICTORIA" : "";
        FadePulse(playerPulse, playerPulseUntil);
        FadePulse(enemyPulse, enemyPulseUntil);
    }

    void Refresh(HealthComponent health)
    {
        if (health == playerHealth && playerFill)
        {
            float amount = health && health.Max > 0 ? (float)health.Current / health.Max : 0f;
            SetBar(playerFillRect, amount);
            if (health && lastPlayer >= 0 && health.Current < lastPlayer) playerPulseUntil = Time.unscaledTime + 0.28f;
            if (health) lastPlayer = health.Current;
        }
        if (health == enemyHealth && enemyFill)
        {
            float amount = health && health.Max > 0 ? (float)health.Current / health.Max : 0f;
            SetBar(enemyFillRect, amount);
            if (health && lastEnemy >= 0 && health.Current < lastEnemy) enemyPulseUntil = Time.unscaledTime + 0.28f;
            if (health) lastEnemy = health.Current;
        }
    }

    static void SetBar(RectTransform fill, float amount)
    {
        if (!fill) return;
        fill.sizeDelta = new Vector2(384f * Mathf.Clamp01(amount), 0f);
    }

    static void FadePulse(Image pulse, float until)
    {
        if (!pulse) return;
        float remain = until - Time.unscaledTime;
        float alpha = remain > 0f ? Mathf.Clamp01(remain / 0.28f) * 0.55f : 0f;
        pulse.color = new Color(1f, 1f, 1f, alpha);
    }

    void OnDestroy()
    {
        if (playerHealth) playerHealth.Changed -= Refresh;
        if (enemyHealth) enemyHealth.Changed -= Refresh;
    }
}
