using UnityEngine;
using Unity.Netcode;
using TMPro;

public class FoodSpawner : NetworkBehaviour
{
    public static FoodSpawner Instance { get; private set; }

    public GameObject foodPrefab;
    public int foodCount = 20;
    public Vector2 spawnArea = new Vector2(8f, 4.5f);
    public int roundSeconds = 60;

    public NetworkVariable<bool> GameOver = new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    public NetworkVariable<int> TimeLeft = new NetworkVariable<int>(
        60,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    private TextMeshProUGUI timerText;
    private float secondTimer;

    public override void OnNetworkSpawn()
    {
        Instance = this;
        SetupTimerUi();
        TimeLeft.OnValueChanged += OnTimeLeftChanged;

        if (!IsServer)
            return;

        TimeLeft.Value = roundSeconds;
        secondTimer = 0f;

        for (int i = 0; i < foodCount; i++)
            SpawnFood();
    }

    public override void OnNetworkDespawn()
    {
        TimeLeft.OnValueChanged -= OnTimeLeftChanged;

        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (!IsServer || !IsSpawned || GameOver.Value)
            return;

        secondTimer += Time.deltaTime;
        if (secondTimer < 1f)
            return;

        secondTimer = 0f;

        if (TimeLeft.Value > 0)
            TimeLeft.Value--;

        if (TimeLeft.Value <= 0)
            EndRound();
    }

    public void SpawnFood()
    {
        if (!IsServer || foodPrefab == null)
            return;

        Vector3 position = new Vector3(
            Random.Range(-spawnArea.x, spawnArea.x),
            Random.Range(-spawnArea.y, spawnArea.y),
            0f);

        GameObject food = Instantiate(foodPrefab, position, Quaternion.identity);
        food.GetComponent<NetworkObject>().Spawn();
    }

    private void EndRound()
    {
        if (GameOver.Value)
            return;

        GameOver.Value = true;

        PlayerController[] players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        int bestScore = -1;
        ulong winnerId = 0;
        int winners = 0;

        foreach (PlayerController player in players)
        {
            if (player.BiscuitCount > bestScore)
            {
                bestScore = player.BiscuitCount;
                winnerId = player.OwnerClientId;
                winners = 1;
            }
            else if (player.BiscuitCount == bestScore)
            {
                winners++;
            }
        }

        bool isTie = winners != 1;
        EndRoundClientRpc(winnerId, isTie);
    }

    [ClientRpc]
    private void EndRoundClientRpc(ulong winnerClientId, bool isTie)
    {
        PlayerController[] players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (PlayerController player in players)
            player.ShowTimedResult(winnerClientId, isTie);
    }

    private void SetupTimerUi()
    {
        GameObject scoreTextObject = GameObject.Find("ScoreText");
        if (scoreTextObject == null)
            return;

        GameObject timerObject = Instantiate(scoreTextObject, scoreTextObject.transform.parent);
        timerObject.name = "TimerText";

        RectTransform rect = timerObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-40f, -20f);
        rect.sizeDelta = new Vector2(220f, 60f);

        timerText = timerObject.GetComponent<TextMeshProUGUI>();
        if (timerText != null)
        {
            timerText.raycastTarget = false;
            timerText.alignment = TextAlignmentOptions.TopRight;
            timerText.horizontalAlignment = HorizontalAlignmentOptions.Right;
            timerText.verticalAlignment = VerticalAlignmentOptions.Top;
        }

        UpdateTimerLabel(TimeLeft.Value);
    }

    private void OnTimeLeftChanged(int previous, int current)
    {
        UpdateTimerLabel(current);
    }

    private void UpdateTimerLabel(int seconds)
    {
        if (timerText == null)
            return;

        timerText.text = $"Time: {seconds}";
    }
}
