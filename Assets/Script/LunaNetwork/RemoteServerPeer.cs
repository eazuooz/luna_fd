using System;
using Luna_Network;
using LunaChatServer;

// Network callbacks must never read Unity objects or scene singletons.
public class RemoteServerPeer : IPeer
{
    public UserToken token
    {
        get; private set;
    }
    private readonly Action<string> mReceive;
    private volatile bool mbRemoved;
    public bool IsConnected => !mbRemoved && token.socket != null && token.socket.Connected;

    public RemoteServerPeer(UserToken token, Action<string> receive)
    {
        this.token = token;
        this.mReceive = receive;
        token.set_peer(this);
    }

    void IPeer.on_message(Const<byte[]> buffer)
    {
        var message = new LunaPacket(buffer.Value, this);
        if ((EPROTOCOL)message.pop_protocol_id() == EPROTOCOL.CHAT_MSG_ACK)
        {
            mReceive?.Invoke(message.pop_string());
        }
    }
    void IPeer.on_removed()
    {
        mbRemoved = true;
    }
    void IPeer.send(LunaPacket message)
    {
        if (IsConnected)
        {
            token.send(message);
        }
    }
    void IPeer.disconnect()
    {
        mbRemoved = true;
        token.disconnect();
    }
    void IPeer.process_user_operation(LunaPacket message)
    {
    }
}
