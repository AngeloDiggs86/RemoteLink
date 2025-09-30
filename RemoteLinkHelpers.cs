using RemoteLink.Debug;
using RemoteLink.Events;
using RemoteLink.Network;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Net;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static RemoteLink.Debug.Logger;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ProgressBar;
using System.Drawing.Imaging;
using RemoteLink.WinAPI;

namespace RemoteLink.helpers
{
    public class FilePackage // Might be temporary
    {
        public string FileName { get; set; }
        public byte[] Content { get; set; }
    }
    public static class ClipboardMonitor
    {
        // Helper method to execute clipboard operations on the STA thread
        private static void ExecuteOnSTAThread(Action action)
        {
            // Check if the current thread is the UI thread (STA)
            if (Control.FromHandle(Process.GetCurrentProcess().MainWindowHandle).InvokeRequired)
            {
                // Marshal the operation to the UI thread
                Control.FromHandle(Process.GetCurrentProcess().MainWindowHandle).Invoke(action);
            }
            else
            {
                // If already on STA thread, run the action directly
                action.Invoke();
            }
        }

        public static void SetClipboard(byte[] clipboardData)
        {
            int format = clipboardData[0];

            switch (format)
            {
                case 0:
                    SetText(clipboardData);
                    break;
                case 1:
                    SetImage(clipboardData);
                    break;
                case 2:

                    break;
            }
        }

        // Get clipboard text
        public static string GetText()
        {
            string clipboardText = string.Empty;
            ExecuteOnSTAThread(() =>
            {
                if (Clipboard.ContainsText())
                {
                    clipboardText = Clipboard.GetText(TextDataFormat.Text);
                    Logger.Log(clipboardText);
                }
            });
            return clipboardText;
        }

        // Set clipboard text
        private static void SetText(byte[] clipboardText)
        {
            string text = Encoding.UTF8.GetString(clipboardText, 1, clipboardText.Length - 1);
            ExecuteOnSTAThread(() =>
            {
                try
                {
                    Clipboard.SetText(text);
                }
                catch (Exception ex)
                {
                    Logger.LogError($"Error setting clipboard text: {ex.Message}");
                }
            });
        }

        // Get clipboard image
        public static Image GetImage()
        {
            Image clipboardImage = null;
            ExecuteOnSTAThread(() =>
            {
                if (Clipboard.ContainsImage())
                {
                    clipboardImage = Clipboard.GetImage();
                }
            });
            return clipboardImage;
        }

        // Set clipboard image
        private static void SetImage(byte[] clipboardImage)
        {
            ExecuteOnSTAThread(() =>
            {
                try
                {
                    // Skip the first byte (or bytes) that represent the unwanted header or character
                    byte[] trimmedImageData = clipboardImage.Skip(1).ToArray(); // Skips the first byte
                    // Load the image from the trimmed byte array
                    using (MemoryStream ms = new MemoryStream(trimmedImageData))
                    {
                        Image image = Image.FromStream(ms);
                        Bitmap bitmap = new Bitmap(image);  // Temporary
                        Clipboard.SetImage(bitmap);
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError($"Error setting clipboard image: {ex.Message}");
                }
            });
        }

        // Check if clipboard contains text
        public static bool ContainsText()
        {
            bool containsText = false;
            ExecuteOnSTAThread(() =>
            {
                containsText = Clipboard.ContainsText();
            });
            return containsText;
        }

        public static bool ContainsImage()
        {
            bool containsImage = false;
            ExecuteOnSTAThread(() =>
            {
                containsImage = Clipboard.ContainsImage();
            });
            return containsImage;
        }

        public static bool ContainsFileDropList()
        {
            bool containsFileDropList = false;
            ExecuteOnSTAThread(() =>
            {
                containsFileDropList = Clipboard.ContainsFileDropList();
            });
            return containsFileDropList;
        }
    }

    public static class RLPClient // Maybe used once multiple protocals are implemented
    {
        public static void UseFTP()
        {

        }

        public static void UseTCP()
        {

        }

        public static void UseUDP()
        {

        }
    }

    public static class FileHandler // Maybe Depricated
    {
        public enum TransferStatus
        {
            Idle,
            InProgress,
            Completed,
            Failed
        }

        public static TransferStatus Status { get; private set; }
    }

    public static class EventHelpers // Should be put into the RemoteLinkHelpers
    {
        // This method gets called when a new frame arrives.
        public static byte[] EventScheduler() // This function might need to be optimized since it is looping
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

        public static void EventDeserializer()
        {
            try
            {
                RLNetwork.stream = RLNetwork.server.tcp.GetStream(); // Use existing stream

                while (RLNetwork.server.tcp.Connected && !RLNetwork.server.serverToken.IsCancellationRequested)
                {
                    try
                    {
                        Packet packet = Packet.DeserializePacket(RLNetwork.stream);

                        byte[] payload = packet.Payload; // Temporary

                        byte eventType = payload[0]; // Extract event type from payload
                        int x = 0;
                        int y = 0;
                        int scrollAmount = 0;
                        int keyCode = 0;
                        int button = 0; // Needs to be changed to an array
                        bool isRightClick;
                        // Handle the event based on the event type
                        switch (eventType)
                        {
                            case 0:
                                Logger.Log($"Client {RLNetwork.server.tcp} disconnected.");
                                RLNetwork.server.tcp?.Close();
                                break;
                            case 1: // Mouse Move
                                x = BitConverter.ToUInt16(payload, 1); // Read X from payload
                                y = BitConverter.ToUInt16(payload, 5); // Read Y from payload 
                                WindowsAPI.SetCursorPosition(x, y);
                                break;

                            case 2: // Mouse Down
                                button = payload[1]; // Read button byte
                                x = BitConverter.ToUInt16(payload, 1); // Read X from payload
                                y = BitConverter.ToUInt16(payload, 5); // Read Y from payload 
                                isRightClick = (button == 1);

                                WindowsAPI.SendMouseButtonDown(x, y, isRightClick); // This function is being replaced with Mouse Button Down and Up event handlers 
                                break;
                            case 3: // Mouse Up
                                button = payload[1]; // Read button byte
                                x = BitConverter.ToUInt16(payload, 1); // Read X from payload
                                y = BitConverter.ToUInt16(payload, 5); // Read Y from payload 
                                isRightClick = (button == 1);

                                WindowsAPI.SendMouseButtonUp(x, y, isRightClick);
                                break;
                            case 4: // Mouse scroll
                                scrollAmount = BitConverter.ToInt16(payload, 1); // Read scroll amount from payload (16-bit value) 
                                WindowsAPI.SendMouseScroll(scrollAmount); // Call method to simulate scroll
                                break;
                            case 5: // Key Press
                                keyCode = BitConverter.ToInt32(payload, 1); // Extract the key code from the payload
                                WindowsAPI.SendKeyPress((ushort)keyCode); // Send the key event
                                break;
                            case 6: // Key Released
                                keyCode = BitConverter.ToInt32(payload, 1); // Extract the key code from the payload
                                WindowsAPI.SendKeyRelease((ushort)keyCode); // Send the release event
                                break;
                            case 7:
                                // Get the clipboard data from the packet payload
                                //int format = BitConverter.ToUInt16(payload, 1);
                                byte[] clipboardData = new byte[payload.Length - 1];
                                Array.Copy(payload, 1, clipboardData, 0, clipboardData.Length);
                                ClipboardMonitor.SetClipboard(clipboardData);
                                break;

                                // Add other cases for additional events here
                        }
                    }
                    catch (IOException ex)
                    {
                        Logger.LogError($"Error reading event data: {ex.Message}");
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error processing event: {ex.Message}");
            }
        }

        public static byte[] EventSerializer(IEvent inputEvent)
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
                        // To be replaced with the FileTranferP2P Repo
                        break;
                }

                return ms.ToArray();
            }
        }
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

        private static byte GetEventType(IEvent inputEvent)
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
        public static void MouseMoveEventHandler(byte[] eventData) //This algorithm does not work for different resolutions
        {
            if (eventData.Length > 0 && eventData[0] == 1) // Mouse Move Event
            {
                uint originalX = BitConverter.ToUInt32(eventData, 1);
                uint originalY = BitConverter.ToUInt32(eventData, 5);

                // Scale mouse coordinates from client resolution to host resolution
                int scaledX = ((int)originalX * RLNetwork.client.serverScrWidth) / RLNetwork.client.screenWidth;
                int scaledY = ((int)originalY * RLNetwork.client.serverScrHeight) / RLNetwork.client.screenHeight;

                // Update eventData with scaled values
                Array.Copy(BitConverter.GetBytes(scaledX), 0, eventData, 1, 2);
                Array.Copy(BitConverter.GetBytes(scaledY), 0, eventData, 5, 2);
            }
            Packet packet = new Packet(PacketType.EventData, eventData);
            packet.SendPacket();
        }

        public static async Task EventLoop()
        {
            try
            {
                while (RLNetwork.client != null && RLNetwork.client.tcp.Connected && !RLNetwork.client.clientToken.IsCancellationRequested)
                {
                    var eventData = EventScheduler();
                    SendEvent(eventData);
                    await Task.Delay(10); // Reduce CPU usage
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"EventLoop Error: {ex.Message}");
            }
            Logger.Log("Event Loop stopped.");
        }

        public static void SendEvent(byte[] eventData)
        {
            Packet packet = new Packet(PacketType.EventData, eventData);
            packet.SendPacket();

        }
    }

    public static class Helpers
    {
        public static void SendRequest(out bool connect, Client client)
        {
            int maxRetries = 5; // Number of retries before giving up
            int retryDelay = 2000; // Delay between retries (in milliseconds)
            int retryCount = 0;
            Logger.Log("Connecting...");
            connect = false; // Ensure connect is false initially

            while (retryCount < maxRetries)
            {
                // Check if the cancellation token has been triggered (i.e., form is closing)
                if (client.clientToken.IsCancellationRequested)
                {
                    MessageBox.Show("Connection attempt canceled by user.");
                    Logger.Log("Connection attempt canceled by user.");
                    break; // Exit retry loop and stop connection attempt
                }

                try
                {
                    // Attempt to connect with a timeout
                    client.tcp = new TcpClient();

                    var connectTask = client.tcp.ConnectAsync(client.IpAddress, client.Port);
                    bool connected = connectTask.Wait(TimeSpan.FromMilliseconds(5000)); // 5-second timeout

                    if (!connected)
                    {
                        throw new TimeoutException("Connection attempt timed out.");
                    }

                    // If the connection is successful, proceed to get the stream
                    RLNetwork.stream = client.tcp.GetStream();

                    // You may want to add additional checks to ensure the connection is stable
                    connect = true;
                    Logger.Log("Connected successfully.");
                    return; // Successfully connected, exit retry loop
                }
                catch (TimeoutException ex)
                {
                    retryCount++;
                    Logger.LogWarning($"Timeout: {ex.Message}. Retrying in {retryDelay / 1000} seconds...");
                    MessageBox.Show($"Connection attempt timed out. Retrying in {retryDelay / 1000} seconds...");
                    Task.Delay(retryDelay).Wait(); // Wait asynchronously for the retry delay
                }
                catch (SocketException ex)
                {
                    retryCount++;
                    Logger.LogWarning($"SocketException: {ex.Message}. Retrying in {retryDelay / 1000} seconds...");
                    MessageBox.Show($"Client Connection Failed: {ex.Message}. Retrying in {retryDelay / 1000} seconds...");
                    Task.Delay(retryDelay).Wait(); // Wait asynchronously for the retry delay
                }
                catch (Exception ex)
                {
                    // Log any other errors
                    retryCount++;
                    Logger.LogError($"Client Error: {ex.Message}. Retrying in {retryDelay / 1000} seconds...");
                    MessageBox.Show($"Client Error: {ex.Message}. Retrying in {retryDelay / 1000} seconds...");
                    Task.Delay(retryDelay).Wait(); // Wait asynchronously for the retry delay
                }
            }

            // Cleanup in case of failure
            if (retryCount >= maxRetries)
            {
                Logger.LogError("Max retries reached. Connection failed.");
            }
            client.Dispose();
        }

        public static void ReceiveFrame(NetworkStream stream)
        {
            // Receive the screen resolution (width and height) first
            byte[] resolutionInfo = new byte[8]; // 4 bytes for width and 4 bytes for height
            int bytesRead = stream.Read(resolutionInfo, 0, resolutionInfo.Length);
            if (bytesRead == 0) throw new Exception("Server closed the connection.");

            RLNetwork.client.serverScrWidth = BitConverter.ToInt32(resolutionInfo, 0);
            RLNetwork.client.serverScrHeight = BitConverter.ToInt32(resolutionInfo, 4);

            // Receive image size
            byte[] sizeInfo = new byte[4];
            bytesRead = stream.Read(sizeInfo, 0, sizeInfo.Length);
            int dataSize = BitConverter.ToInt32(sizeInfo, 0);

            // Receive image data
            byte[] imageData = new byte[dataSize];
            bytesRead = 0;
            while (bytesRead < dataSize)
            {
                int read = stream.Read(imageData, bytesRead, dataSize - bytesRead);
                if (read == 0) throw new Exception("Connection lost while receiving data.");
                bytesRead += read;
            }

            if (bytesRead == dataSize)
            {
                using (MemoryStream ms = new MemoryStream(imageData))
                {
                    Bitmap receivedImage = new Bitmap(ms);
                    // Set the received image on the viewport
                    RLNetwork.client.viewport.SetImage(receivedImage);
                }
            }
        }

        public static void SendFrame(TcpClient _client, CancellationToken token) // External API
        {
            try
            {
                RLNetwork.stream = _client.GetStream();
                while (_client.Connected && !token.IsCancellationRequested)
                {
                    Bitmap screenshot = CaptureScreen();
                    byte[] imageData = ImageToByteArray(screenshot);

                    // Send the screen resolution (width and height) first
                    int screenWidth = screenshot.Width;
                    int screenHeight = screenshot.Height;
                    byte[] resolutionInfo = new byte[8]; // 4 bytes for width and 4 bytes for height
                    BitConverter.GetBytes(screenWidth).CopyTo(resolutionInfo, 0);
                    BitConverter.GetBytes(screenHeight).CopyTo(resolutionInfo, 4);
                    RLNetwork.stream.Write(resolutionInfo, 0, resolutionInfo.Length);

                    // Send image size first
                    byte[] sizeInfo = BitConverter.GetBytes(imageData.Length);
                    RLNetwork.stream.Write(sizeInfo, 0, sizeInfo.Length);

                    // Send image data
                    RLNetwork.stream.Write(imageData, 0, imageData.Length);
                    RLNetwork.stream.Flush();
                    Thread.Sleep(100); // Reduce server load
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
            finally
            {
                _client.Close();
            }
        }

        public static int GetScreenWidth()
        {
            return WindowsAPI.GetScreenWidth();
        } // May switch to private

        public static int GetScreenHeight() {
            return WindowsAPI.GetScreenHeight();
        } // May switch to private

        private static Bitmap CaptureScreen() // External API temporary will be in RemoteLink.Services namespace
        {
            Bitmap bmp = new Bitmap(GetScreenWidth(), GetScreenHeight());
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(0, 0, 0, 0, bmp.Size);
            }
            return bmp;
        }
       

        // Convert Bitmap to byte array
        private static byte[] ImageToByteArray(Bitmap bmp) // External API
        {
            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Jpeg); // Use JPEG for compression
                return ms.ToArray();
            }
        }

    }
}

