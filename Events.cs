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

        // Constructor for file paths
        public ClipboardEvent(List<String> filePaths)
        {
            Text = null;
            ClipboardImage = null;
            FilePaths = filePaths;
            Formats = ClipboardFormats.FileDropList;
        }

        // Extracts data into a byte array based on the format
        public byte[] ExtractFormat(ClipboardFormats format)
        {
            switch (format)
            {
                case ClipboardFormats.Text:
                    if (!string.IsNullOrEmpty(Text))
                    {
                        return Encoding.UTF8.GetBytes(Text);
                    }
                    throw new InvalidOperationException("No text to extract.");

                case ClipboardFormats.Image:
                    if (ClipboardImage != null)
                    {
                        using (MemoryStream ms = new MemoryStream())
                        {
                            // Try to detect the image format
                            ImageFormat imageFormat = ImageFormat.Png; // Default format

                            if (ClipboardImage.RawFormat.Equals(ImageFormat.Jpeg))
                            {
                                imageFormat = ImageFormat.Jpeg;
                            }
                            else if (ClipboardImage.RawFormat.Equals(ImageFormat.Gif))
                            {
                                imageFormat = ImageFormat.Gif;
                            }
                            else if (ClipboardImage.RawFormat.Equals(ImageFormat.Tiff))
                            {
                                imageFormat = ImageFormat.Tiff;
                            }

                            // Save image to memory stream in the detected format
                            ClipboardImage.Save(ms, imageFormat);
                            return ms.ToArray();
                        }
                    }
                    throw new InvalidOperationException("No image to extract.");

                default:
                    throw new ArgumentOutOfRangeException($"Unsupported format: {format}");
            }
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

    public class EventProcessor
    {
        private static readonly EventProcessor _instance = new EventProcessor();
        public static EventProcessor Instance => _instance;

        // This method gets called when a new frame arrives.
        public byte[] EventScheduler() // This function might need to be optimized since it is looping
        {
            List<byte> eventDataList = new List<byte>(); // Collect all events
            // Process all input events for this frame
            while (EventQueue.Instance.QueueSize() > 0)
            {
                IEvent _event = EventQueue.Instance.DequeueNextEvent();
               
                if (_event != null)
                {
                    byte[] serializedEvent = EventSerializer(_event);
                    eventDataList.AddRange(serializedEvent); // Store each event
                    return eventDataList.ToArray(); // Convert list to array
                }
            }
            return eventDataList.ToArray(); // Should change to eventDataList.ToArray();
        }
    
        public byte[] EventSerializer(IEvent inputEvent)
        {
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(ms))
            {
                // Event Type (1 byte)
                byte eventType = GetEventType(inputEvent);
                writer.Write(eventType);
                
                switch (inputEvent)
                {
                    case DisconnectEvent disconnectEvent:
                        writer.Write((byte)disconnectEvent.Reason);
                        break;

                    case MouseMovedEvent mouseMoveEvent:
                        writer.Write(mouseMoveEvent.Coordinates.X); 
                        writer.Write(mouseMoveEvent.Coordinates.Y);
                        break;

                    case MouseButtonPressedEvent mousePressedEvent:
                        writer.Write((byte)mousePressedEvent.Button);
                        writer.Write(mousePressedEvent.Coordinates.X); 
                        writer.Write(mousePressedEvent.Coordinates.Y);
                        break;
                    case MouseButtonReleasedEvent mouseReleasedEvent:
                        writer.Write((byte)mouseReleasedEvent.Button);
                        writer.Write(mouseReleasedEvent.Coordinates.X);
                        writer.Write(mouseReleasedEvent.Coordinates.Y);
                        break;

                    case MouseScrolledEvent mouseScrollEvent:
                        writer.Write(mouseScrollEvent.ScrollAmount);
                        break;

                    case KeyPressedEvent keyEvent:
                        writer.Write((int)keyEvent.Key);
                        break;

                    case KeyReleasedEvent keyReleasedEvent:
                        writer.Write((int)keyReleasedEvent.Key);
                        break;
                    case ClipboardEvent clipboardEvent:
                        writer.Write((byte)clipboardEvent.Formats);
                        if (clipboardEvent.Formats != ClipboardFormats.FileDropList)
                        {
                            writer.Write(clipboardEvent.ExtractFormat(clipboardEvent.Formats));
                        }
                        break;
                }

                return ms.ToArray();
            }
        }

        /*
         
           foreach (var chunk in chunks) // For debugging 
                                {
                                    Logger.LogHex(chunk, $"Chunk #{count}\n\n");
                                    count++;
                                }
         
         */

        public enum EventType : byte
        {
            Disconnect = 0,
            MouseMove = 1,
            MouseButtonPressed = 2,
            MouseButtonReleased = 3,
            MouseScrolled = 4,
            KeyPressed = 5,
            KeyReleased = 6,
            Clipboard = 7
        }

        private byte GetEventType(IEvent inputEvent)
        {
            switch (inputEvent)
            {
                case DisconnectEvent disconnectEvent:
                    return (byte)EventType.Disconnect;
                case MouseMovedEvent mouseMovedEvent:
                    return (byte)EventType.MouseMove;
                case MouseButtonPressedEvent mouseButtonPressedEvent:
                    return (byte)EventType.MouseButtonPressed;
                case MouseButtonReleasedEvent mouseButtonReleasedEvent:
                    return (byte)EventType.MouseButtonReleased;
                case MouseScrolledEvent mouseScrolledEvent:
                    return (byte)EventType.MouseScrolled;
                case KeyPressedEvent keyEvent:
                    return (byte)EventType.KeyPressed;
                case KeyReleasedEvent keyReleasedEvent:
                    return (byte)EventType.KeyReleased;
                case ClipboardEvent clipboardEvent:
                    return (byte)EventType.Clipboard;
                default: return 0;
            }
        }
    }
}