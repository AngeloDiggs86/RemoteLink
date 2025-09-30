using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using RemoteLink.Debug;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.IO;
using System.Drawing.Imaging;
using RemoteLink.helpers;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ProgressBar;
using RemoteLink.Network;

namespace RemoteLink.Events
{
    
    public interface IEvent
    {
        DateTime Timestamp { get; }

    }

    public abstract class EventBase : IEvent
    {
        public DateTime Timestamp { get; private set; }

        protected EventBase()
        {
            Timestamp = DateTime.UtcNow;
        }
    }
    public enum DisconnectReason : byte
    {
        ClientInitiated = 0,  // Normal client exit
        NetworkTimeout = 1,   // Lost connection
        ServerShutdown = 2,   // Server is shutting down
        KickedByServer = 3    // Client was forcefully removed
    }
    public class DisconnectEvent : EventBase
    {
        public DisconnectReason Reason { get; private set; }

        public DisconnectEvent(DisconnectReason reason)
        {
            Reason = reason;
        }
    }


    public enum MouseButtonType
    {
        Left = 0,
        Right = 1,
        Middle = 2
    }
    public class MouseButtonPressedEvent : EventBase 
    {
        public Point Coordinates { get; private set; }
        public MouseButtonType Button { get; private set; }
        public MouseButtonPressedEvent(Point coordinates, MouseButtonType button)
        {
            Coordinates = coordinates;
            Button = button;
        }
    }

    public class MouseButtonReleasedEvent : EventBase 
    {
        public Point Coordinates { get; private set; }
        public MouseButtonType Button { get; private set; }
        public MouseButtonReleasedEvent(Point coordinates, MouseButtonType button)
        {
            Coordinates = coordinates;
            Button = button;
        }

    }

    public class MouseScrolledEvent : EventBase
    {
        public int ScrollAmount { get; private set; }

        public MouseScrolledEvent(int scrollAmount)
        {
            ScrollAmount = scrollAmount;
        }
    }

    public class MouseMovedEvent : EventBase
    {
        public Point Coordinates { get; private set; }

        public MouseMovedEvent(Point coordinates)
        {
            Coordinates = coordinates;
        }
    }

    public class KeyPressedEvent : EventBase
    {
        public Keys Key { get; private set; }

        public KeyPressedEvent(Keys key)
        {
            Key = key;
        }
    }

    public class KeyReleasedEvent : EventBase
    {
        public Keys Key { get; private set; }

        public KeyReleasedEvent(Keys key)
        {
            Key = key;
        }
    }

    public enum ClipboardFormats
    {
        Text     = 0,
        Image    = 1,
        FileDropList = 2
    }
    public class ClipboardEvent : EventBase
    {
        public string Text { get; set; }
        public Image ClipboardImage { get; set; }
        public List<String> FilePaths { get; set; }

        public ClipboardFormats Formats;

        // Constructor for text
        public ClipboardEvent(string text)
        {
            Text = text;
            ClipboardImage = null;
            FilePaths = null;
            Formats = ClipboardFormats.Text;
        }

        // Constructor for image
        public ClipboardEvent(Image image)
        {
            Text = null;
            ClipboardImage = image;
            FilePaths = null;
            Formats = ClipboardFormats.Image;
        }

        // Constructor for file(s)
        public ClipboardEvent(List<string> filePaths)
        {
            Text = null;
            ClipboardImage = null;
            FilePaths = filePaths;
            Formats = ClipboardFormats.FileDropList;
        }
    }
    public class EventQueue
    {
        private static readonly EventQueue _instance = new EventQueue(); // Singleton instance
        private ConcurrentQueue<IEvent> eventQueue = new ConcurrentQueue<IEvent>();
        private static readonly int MAX_QUEUE_SIZE = 1000;
        private static readonly TimeSpan EVENT_EXPIRATION_TIME = TimeSpan.FromMinutes(5);
        private EventQueue() { }

        public static EventQueue Instance => _instance;

        public void EnqueueInput(IEvent inputEvent)
        {
            // Remove expired events
            RemoveExpiredEvents();

            // If queue is full, remove the oldest event
            if (eventQueue.Count >= MAX_QUEUE_SIZE)
            {
                eventQueue.TryDequeue(out _); // Remove the oldest event to make space
            }
             
            eventQueue.Enqueue(inputEvent);
        }

        public IEvent DequeueNextEvent()
        {
            eventQueue.TryDequeue(out IEvent dequeuedEvent);
            return dequeuedEvent;
        }

        public int QueueSize() => eventQueue.Count;

        private void RemoveExpiredEvents()
        {
            var currentTime = DateTime.UtcNow;
            var filteredEvents = eventQueue.Where(e => (currentTime - e.Timestamp) < EVENT_EXPIRATION_TIME).ToList();

            eventQueue = new ConcurrentQueue<IEvent>(filteredEvents);
        }
    }

}