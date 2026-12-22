using Mirror;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ChatUI : MonoBehaviour
{
    [Header("Панель чата")]
    [SerializeField] private GameObject chatPanel;
    [SerializeField] private TMP_Text chatHistory;
    [SerializeField] private TMP_InputField chatInput;
    [SerializeField] private TMP_Text lastMessageText;

    private PlayerChat localPlayerChat;
    private readonly List<string> messages = new List<string>();

    private bool isChatOpen = false;

    public static bool IsChatOpen { get; private set; }

    private void Start()
    {
        chatPanel.SetActive(false);
        ChatPlayerSetup();
    }

    private void OnEnable()
    {
        PlayerChat.MessageReceived += OnMessageReceived;
    }

    private void OnDisable()
    {
        PlayerChat.MessageReceived -= OnMessageReceived;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            ToggleChat();
        }

        if (isChatOpen && Input.GetKeyDown(KeyCode.Return))
        {
            SendMessage();
        }
    }

    private void ChatPlayerSetup()
    {
        if (NetworkClient.localPlayer == null)
            return;

        localPlayerChat = NetworkClient.localPlayer.GetComponent<PlayerChat>();
    }

    private void ToggleChat()
    {
        isChatOpen = !isChatOpen;
        IsChatOpen = isChatOpen;

        chatPanel.SetActive(isChatOpen);

        if (isChatOpen)
        {
            ChatPlayerSetup();
            chatInput.ActivateInputField();
        }
    }

    public void SendMessage()
    {
        if (localPlayerChat == null)
            ChatPlayerSetup();

        if (localPlayerChat == null)
            return;

        string message = chatInput.text.Trim();

        if (string.IsNullOrWhiteSpace(message))
            return;

        localPlayerChat.CmdSendMessage(message);

        chatInput.text = "";
        chatInput.ActivateInputField();
    }

    private void OnMessageReceived(string message)
    {
        messages.Add(message);

        // Оставляем последние 20 сообщений
        if (messages.Count > 13)
        {
            messages.RemoveAt(0);
        }

        // Обновляем историю
        chatHistory.text = string.Join("\n", messages);


        // Обновляем последнее сообщение
        lastMessageText.text = message;
    }
}
