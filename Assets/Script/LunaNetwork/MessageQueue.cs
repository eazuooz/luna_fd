using System.Collections.Generic;

// Socket callbacks enqueue while Unity's main thread consumes the queue.
public class MessageQueue<T>
{
    private readonly Queue<T> mMessageQueue = new Queue<T>();
    private readonly object mGate = new object();
    public void PushData(T data)
    {
        lock (mGate)
        {
            mMessageQueue.Enqueue(data);
        }
    }
    public T GetData()
    {
        lock (mGate)
        {
            return mMessageQueue.Count > 0 ? mMessageQueue.Dequeue() : default(T);
        }
    }
}
