using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using Luna.Gameplay;
using Luna_Network;
using LunaChatServer;
using UnityEngine;
using UnityEngine.UI;

public class ChatManager : MonoBehaviour
{
    public List<string> chatList = new List<string>();
    public Button sendBtn;
    public GameObject chatLog;
    public Text chattingList;
    public GameObject input;
    public GameObject scrollbar;
    [UnityEngine.Serialization.FormerlySerializedAs("connectOnStart")]
    [Tooltip("Enable only when a compatible Luna chat server is available.")]
    public bool bConnectOnStart;
    public string serverAddress = "127.0.0.1";
    public int serverPort = 7979;
    [NonSerialized] public MessageQueue<string> messageQueue = new MessageQueue<string>();
    private readonly object mConnectionGate = new object();
    private RemoteServerPeer mServer;
    private volatile bool mbDisposed;
    private bool mbConnectionStarted;


    public void OnResponse(object value)
    {
        if (value is string text)
        {
            messageQueue.PushData(text);
        }
    }

    private void Start()
    {
        if (sendBtn != null)
        {
            sendBtn.interactable = false;
        }

        if (bConnectOnStart)
        {
            Connect();
        }
    }

    public void Connect()
    {
        if (mbDisposed || mbConnectionStarted)
        {
            return;
        }

        IPAddress address;
        if (!IPAddress.TryParse(serverAddress, out address) || serverPort < 1 || serverPort > 65535)
        {
            Debug.LogWarning("Chat server address or port is invalid.");
            return;
        }
        mbConnectionStarted = true;
        try
        {
            PacketBufferManager.initialize(2000);
            var connector = new Connector(new NetworkService());
            connector.connected_callback += onConnected;
            connector.connect(new IPEndPoint(address, serverPort));
        }
        catch (SocketException exception)
        {
            mbConnectionStarted = false;
            Debug.LogWarning("Chat is unavailable: " + exception.Message);
        }
    }

    private void Update()
    {
        lock (mConnectionGate)
        {
            if (sendBtn != null)
            {
                sendBtn.interactable = mServer != null && mServer.IsConnected;
            }
        }
        // Limit work per frame if a server sends a burst.
        for (int i = 0; i < 32; i++)
        {
            string message = messageQueue.GetData();
            if (message == null)
            {
                break;
            }

            ReceiveMsg(message);
        }
    }

    public void SendButtonOnClicked()
    {
        InputField field = input != null ? input.GetComponent<InputField>() : null;
        if (field == null || string.IsNullOrWhiteSpace(field.text))
        {
            return;
        }

        string text = field.text.Trim();
        // The legacy packet has a fixed buffer; keep UTF-8 messages comfortably within it.
        if (System.Text.Encoding.UTF8.GetByteCount(text) > 512)
        {
            return;
        }

        lock (mConnectionGate)
        {
            if (mbDisposed || mServer == null || !mServer.IsConnected)
            {
                return;
            }

            LunaPacket packet = LunaPacket.create((short)EPROTOCOL.CHAT_MSG_REQ);
            try
            {
                packet.push("User : " + text);
                ((IPeer)mServer).send(packet);
                field.text = string.Empty;
            }
            catch (SocketException exception) { Debug.LogWarning("Chat send failed: " + exception.Message); }
            catch (ObjectDisposedException) { }
            finally { LunaPacket.destroy(packet); }
        }
    }

    private void onConnected(UserToken token)
    {
        lock (mConnectionGate)
        {
            if (mbDisposed)
            {
                token.disconnect();
                return;
            }
            mServer = new RemoteServerPeer(token, messageQueue.PushData);
        }
    }

    private void OnApplicationQuit()
    {
        disconnect();
    }
    private void OnDestroy()
    {
        disconnect();
    }
    private void disconnect()
    {
        lock (mConnectionGate)
        {
            if (mbDisposed)
            {
                return;
            }

            mbDisposed = true;
            if (mServer != null)
            {
                ((IPeer)mServer).disconnect();
            }

            mServer = null;
        }
    }

    public void ReceiveMsg(string message)
    {
        chatList.Add(message);
        if (chatList.Count > 200)
        {
            chatList.RemoveAt(0);
        }

        Text text = chatLog != null ? chatLog.GetComponent<Text>() : chattingList;
        if (text != null)
        {
            text.text = string.Join("\n", chatList);
        }

        Scrollbar scroll = scrollbar != null ? scrollbar.GetComponent<Scrollbar>() : null;
        if (scroll != null)
        {
            scroll.value = 0f;
        }
    }
}
