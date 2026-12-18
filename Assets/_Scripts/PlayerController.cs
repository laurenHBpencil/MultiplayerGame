using UnityEngine;
using Unity.Netcode;
using TMPro;

public class PlayerController : NetworkBehaviour
{
    [SerializeField] private float speed = 5f;

    private NetworkVariable<int> score = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    private TextMeshProUGUI scoreText;
    private Rigidbody2D playerBody;
    private Camera mainCamera;
    private bool announcedWin;

    public int BiscuitCount => score.Value;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        playerBody = GetComponent<Rigidbody2D>();
        if (playerBody != null)
        {
            playerBody.bodyType = RigidbodyType2D.Kinematic;
            playerBody.gravityScale = 0f;
            playerBody.velocity = Vector2.zero;
            playerBody.angularVelocity = 0f;
        }

        ApplyPlayerColor();
        score.OnValueChanged += OnScoreChanged;

        if (!IsOwner)
            return;

        mainCamera = Camera.main;
        GameObject scoreTextObject = GameObject.Find("ScoreText");
        if (scoreTextObject != null)
        {
            scoreText = scoreTextObject.GetComponent<TextMeshProUGUI>();
            RectTransform rect = scoreTextObject.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(40f, -20f);
                rect.sizeDelta = new Vector2(260f, 60f);
            }
        }

        OnScoreChanged(0, score.Value);
    }

    public override void OnNetworkDespawn()
    {
        score.OnValueChanged -= OnScoreChanged;
        base.OnNetworkDespawn();
    }

    private void Update()
    {
        if (!IsOwner || !IsSpawned || announcedWin)
            return;

        if (FoodSpawner.Instance != null && FoodSpawner.Instance.GameOver.Value)
            return;

        Vector3 move = Vector3.zero;

        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");
        Vector3 keyboardMove = new Vector3(x, y, 0f);
        if (keyboardMove.sqrMagnitude > 0f)
        {
            move = keyboardMove.normalized;
        }
        else if (mainCamera != null)
        {
            Vector3 mouseWorld = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            mouseWorld.z = 0f;
            Vector3 toMouse = mouseWorld - transform.position;
            if (toMouse.sqrMagnitude > 0.01f)
                move = toMouse.normalized;
        }

        if (move.sqrMagnitude == 0f)
            return;

        Vector3 nextPosition = transform.position + move * speed * Time.deltaTime;
        transform.position = nextPosition;
        transform.up = move;

        if (playerBody != null)
            playerBody.position = nextPosition;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsSpawned || !IsOwner || announcedWin || !other.CompareTag("Food"))
            return;

        if (FoodSpawner.Instance != null && FoodSpawner.Instance.GameOver.Value)
            return;

        if (other.TryGetComponent<NetworkObject>(out NetworkObject food) && food.IsSpawned)
            CollectFoodServerRpc(food.NetworkObjectId);
    }

    [ServerRpc]
    private void CollectFoodServerRpc(ulong foodId)
    {
        if (FoodSpawner.Instance != null && FoodSpawner.Instance.GameOver.Value)
            return;

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(foodId, out NetworkObject food)
            || !food.CompareTag("Food"))
            return;

        food.Despawn();
        score.Value++;
        FoodSpawner.Instance?.SpawnFood();
    }

    public void ShowTimedResult(ulong winnerClientId, bool isTie)
    {
        announcedWin = true;

        if (IsOwner)
        {
            if (scoreText == null)
            {
                GameObject scoreTextObject = GameObject.Find("ScoreText");
                if (scoreTextObject != null)
                    scoreText = scoreTextObject.GetComponent<TextMeshProUGUI>();
            }

            if (scoreText != null)
            {
                if (isTie)
                    scoreText.text = "Draw";
                else
                    scoreText.text = OwnerClientId == winnerClientId ? "You win" : "Opponent wins";
            }
        }

        if (StartNetwork.Instance != null)
            StartNetwork.Instance.ShowRestart();
    }

    private void OnScoreChanged(int previous, int current)
    {
        if (!IsOwner || scoreText == null || announcedWin)
            return;

        if (FoodSpawner.Instance != null && FoodSpawner.Instance.GameOver.Value)
            return;

        scoreText.text = $"Biscuits: {current}";
    }

    private void ApplyPlayerColor()
    {
        Color color = OwnerClientId % 2 == 0
            ? new Color(0.2f, 0.55f, 1f, 1f)
            : new Color(1f, 0.45f, 0.1f, 1f);

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        foreach (SpriteRenderer spriteRenderer in renderers)
        {
            Color current = spriteRenderer.color;
            spriteRenderer.color = new Color(color.r, color.g, color.b, current.a);
        }
    }
}
