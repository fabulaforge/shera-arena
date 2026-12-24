using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CombatHUD : MonoBehaviour
{
    HealthComponent playerHealth, enemyHealth;
    Image playerFill, enemyFill, guardFill;
    Text playerLabel, enemyLabel, roundLabel, guardLabel, resultLabel;
    GuardiaDashSchera defense;
    ArenaRoundManager rounds;

    void Awake()
    {
        Canvas canvas = GetComponentInChildren<Canvas>();
        if (!canvas)
        {
            GameObject go = new GameObject("Combat HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }
        playerLabel = MakeText(canvas.transform, "Player Health", new Vector2(.02f, .98f), new Vector2(260, 24));
        playerFill = MakeBar(canvas.transform, "Player Bar", new Vector2(.02f, .94f), Color.green);
        roundLabel = MakeText(canvas.transform, "Round", new Vector2(.02f, .90f), new Vector2(260, 24));
        enemyLabel = MakeText(canvas.transform, "Enemy Health", new Vector2(.02f, .86f), new Vector2(260, 24));
        enemyFill = MakeBar(canvas.transform, "Enemy Bar", new Vector2(.02f, .82f), Color.red);
        guardLabel = MakeText(canvas.transform, "Guard", new Vector2(.02f, .78f), new Vector2(300, 24));
        guardFill = MakeBar(canvas.transform, "Guard Bar", new Vector2(.02f, .74f), Color.cyan);
        resultLabel = MakeText(canvas.transform, "Result", new Vector2(.5f, .58f), new Vector2(520, 70));
        resultLabel.alignment = TextAnchor.MiddleCenter;
        resultLabel.fontSize = 32;
    }

    Text MakeText(Transform parent, string name, Vector2 anchor, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.color = Color.white;
        text.fontSize = 16;
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = anchor;
        text.rectTransform.pivot = new Vector2(0, 1);
        text.rectTransform.sizeDelta = size;
        return text;
    }

    Image MakeBar(Transform parent, string name, Vector2 anchor, Color color)
    {
        GameObject bg = new GameObject(name + " Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(parent, false);
        RectTransform rect = bg.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0, 1);
        rect.sizeDelta = new Vector2(220, 16);
        bg.GetComponent<Image>().color = Color.black;
        GameObject fill = new GameObject(name + " Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(bg.transform, false);
        RectTransform fr = fill.GetComponent<RectTransform>();
        fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;
        Image image = fill.GetComponent<Image>();
        image.color = color; image.type = Image.Type.Filled; image.fillMethod = Image.FillMethod.Horizontal;
        return image;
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
            }
            defense = rounds.player.GetComponent<GuardiaDashSchera>();
        }
        HealthComponent foundEnemy = rounds && rounds.CurrentEnemy ? rounds.CurrentEnemy.GetComponent<HealthComponent>() : null;
        if (foundEnemy != enemyHealth)
        {
            if (enemyHealth) enemyHealth.Changed -= Refresh;
            enemyHealth = foundEnemy;
            if (enemyHealth) enemyHealth.Changed += Refresh;
        }
        Refresh(playerHealth); Refresh(enemyHealth);
        if (playerLabel) playerLabel.text = playerHealth ? $"Shera  {playerHealth.Current}/{playerHealth.Max}" : "Shera  --/--";
        if (enemyLabel) enemyLabel.text = enemyHealth ? $"{enemyHealth.gameObject.name}  {enemyHealth.Current}/{enemyHealth.Max}" : "Criatura  --/--";
        if (roundLabel) roundLabel.text = rounds ? $"Ronda {Mathf.Min(rounds.State != null ? rounds.State.checkpointRound : 1, ArenaRoundManager.TotalRounds)}" : "Ronda --";
        if (guardLabel) guardLabel.text = defense && defense.GuardBreakRemaining > 0f ? $"Guardia rota  {defense.GuardBreakRemaining:0.0}s" : defense ? $"Cargas de guardia  {defense.GuardHitsRemaining}/3" : "Guardia --";
        if (guardFill) guardFill.fillAmount = defense ? Mathf.Clamp01(defense.GuardHitsRemaining / 3f) : 0f;
        if (resultLabel) resultLabel.text = rounds && rounds.Defeated ? "DERROTA" : rounds && rounds.Victorious ? "VICTORIA" : "";
    }

    void Refresh(HealthComponent health)
    {
        if (health == playerHealth && playerFill) playerFill.fillAmount = health && health.Max > 0 ? (float)health.Current / health.Max : 0f;
        if (health == enemyHealth && enemyFill) enemyFill.fillAmount = health && health.Max > 0 ? (float)health.Current / health.Max : 0f;
    }

    void OnDestroy()
    {
        if (playerHealth) playerHealth.Changed -= Refresh;
        if (enemyHealth) enemyHealth.Changed -= Refresh;
    }
}
