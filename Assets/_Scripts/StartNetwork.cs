using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.Netcode;
using TMPro;

public class StartNetwork : MonoBehaviour
{
    public static StartNetwork Instance { get; private set; }

    private GameObject hostButton;
    private GameObject clientButton;
    private GameObject serverButton;
    private GameObject restartButton;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        hostButton = GameObject.Find("StartHost");
        clientButton = GameObject.Find("StartClient");
        serverButton = GameObject.Find("StartServer");

        if (hostButton == null)
            return;

        restartButton = Instantiate(hostButton, hostButton.transform.parent);
        restartButton.name = "Restart";
        restartButton.SetActive(false);

        TextMeshProUGUI label = restartButton.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null)
            label.text = "Restart";

        Button button = restartButton.GetComponent<Button>();
        if (button != null)
        {
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(Restart);
        }
    }

    public void StartServer()
    {
        NetworkManager.Singleton.StartServer();
        HideMenu();
    }

    public void StartClient()
    {
        NetworkManager.Singleton.StartClient();
        HideMenu();
    }

    public void StartHost()
    {
        NetworkManager.Singleton.StartHost();
        HideMenu();
    }

    public void ShowRestart()
    {
        SetActive(restartButton, true);
    }

    public void Restart()
    {
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.Shutdown();

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void HideMenu()
    {
        SetActive(hostButton, false);
        SetActive(clientButton, false);
        SetActive(serverButton, false);
        SetActive(restartButton, false);
    }

    private static void SetActive(GameObject obj, bool active)
    {
        if (obj != null)
            obj.SetActive(active);
    }
}
