using RemoteLink.Events;
using RemoteLink.Debug;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices.ComTypes;
using System.Security.Policy;
using static System.Runtime.CompilerServices.RuntimeHelpers;


using RemoteLink.WinAPI;
using static RemoteLink.Debug.Logger;
using RemoteLink.helpers;

namespace RemoteLink.Network
{
    public class RLNetwork
    {
        public static Client client { get; set; }
        public static Server server { get; set; }

        public static NetworkStream stream;

        public static void Send(byte[] data)
        {
            client.MouseMoveEventHandler(data);
        }
    }

    public enum PacketType : byte
    {
        ImageData = 0x01,
        EventData = 0x02
    }
    public class Packet
    {
        public PacketType Type { get; private set; }
        public int PayloadLength { get; private set; }
        public byte[] Payload { get; private set; }

        public Packet(PacketType type, byte[] payload)
        {
            Type = type;
            Payload = payload;
            PayloadLength = payload?.Length ?? 0;
        }

        public byte[] ToBytes()
        {
            if (Payload == null)
            {
                return new byte[0]; // Return an empty byte array if Payload is null
            }

            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(ms))
            {
                writer.Write((byte)Type); // 1 byte for the type header
                writer.Write(PayloadLength); // 4 bytes for payload length
                if (Payload != null && Payload.Length > 0)
                {
                    writer.Write(Payload); // Write the actual payload
                }
                return ms.ToArray();
            }
        }

        public static Packet DeserializePacket(NetworkStream stream)
        {
            // Read the packet type (1 byte)
            byte[] packetTypeBuffer = new byte[1];
            int bytesRead = stream.Read(packetTypeBuffer, 0, packetTypeBuffer.Length);
            if (bytesRead == 0) throw new InvalidOperationException("Connection closed");

            byte packetType = packetTypeBuffer[0];

            // Read the packet length (4 bytes)
            byte[] lengthBuffer = new byte[4]; // Correct size for reading packet length
            bytesRead = stream.Read(lengthBuffer, 0, lengthBuffer.Length);
            if (bytesRead == 0) throw new InvalidOperationException("Connection closed");

            int length = BitConverter.ToInt32(lengthBuffer, 0);

            if (length <= 0)
            {
                Logger.LogWarning("Invalid total packet length.");
                throw new InvalidOperationException("Invalid packet length");
            }

            // Read the payload with the exact length specified
            byte[] payload = new byte[length];
            bytesRead = 0; 
            while (bytesRead < length)
            {
                if (stream.DataAvailable)
                {
                    int readNow = stream.Read(payload, bytesRead, length - bytesRead);
                    if (readNow == 0) throw new InvalidOperationException("Connection closed");
                    bytesRead += readNow;
                }
            }

            // Verify if the payload length matches the expected length
            if (bytesRead != length)
            {
                Logger.LogWarning("Payload size mismatch.");
                throw new InvalidOperationException("Payload size mismatch");
            }

            if (payload.Length == 0) throw new InvalidOperationException("Empty payload");

            return new Packet((PacketType)packetType, payload);
        }


        public void SendPacket()
        {
            if (RLNetwork.stream != null && PayloadLength != 0)
            {
                byte[] data = ToBytes();
                RLNetwork.stream.Write(data, 0, data.Length);
            }
        }
    }

    public class Client : RLNetwork
    {
        private CancellationTokenSource clientCancellationTokenSource;
        private CancellationToken clientToken;
        private TcpClient _client; // Temporary this may move to the Network class and be set by a setter method.  
                                       // This variable being in in the Network class will allow for
                                       // options to connect to either TCP or UDP.
        public Viewport viewport;

        public string IpAddress { get; set; }
        public int Port { get; set; }

        private int screenWidth;
        private int screenHeight;
        public static bool isConnected = false;

        public Client(string ipAddress, string portstr, PictureBox pictureBox)
        {
            if (string.IsNullOrEmpty(ipAddress))
            {
                MessageBox.Show("Please enter the host's IP address.");
                return;
            }

            int port;
            if (!int.TryParse(portstr, out port) || port < 0 || port > 65535)
            {
                MessageBox.Show("Invalid port number.");
                return;
            }

            IpAddress = ipAddress;
            Port = port;
            viewport = new Viewport(pictureBox);
            viewport.PictureBox.SizeMode = PictureBoxSizeMode.StretchImage;
            viewport.PictureBox.BorderStyle = BorderStyle.None;

            // Only create the cancellation token source once, and reuse it
            if (clientCancellationTokenSource == null)
            {
                clientCancellationTokenSource = new CancellationTokenSource();
            }
            clientToken = clientCancellationTokenSource.Token;

            client = this;
        }

        public async Task EventLoop()
        {  
            try
            {
                while (_client != null && _client.Connected && !clientToken.IsCancellationRequested)
                {
                    var eventData = EventProcessor.Instance.EventScheduler();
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

        
        public void Start()
        {
            isConnected = false;
            SendRequest(out isConnected);
            
            if (isConnected)
            {
                Logger.Log("Connected");
                viewport.PictureBox.Invoke((MethodInvoker)(() => viewport.PictureBox.Enabled = true));
                try
                {
                    Task.Run(() => EventLoop());
                    while (_client.Connected && !clientToken.IsCancellationRequested)
                    {
                        if (!stream.DataAvailable)
                        {
                            Thread.Sleep(100); // Prevent unnecessary CPU usage
                            continue;
                        }
                        ReceiveFrame(stream);
                    }
                }
                catch (Exception ex)
                {
                    Logger.Log($"Connection Error: {ex.Message}");
                   
                }
            }
            else if(!isConnected)
            {
                Logger.Log("Connection was not successful!");
                Dispose();
            }
        }

        private void SendRequest(out bool connect)
        {
            int maxRetries = 5; // Number of retries before giving up
            int retryDelay = 2000; // Delay between retries (in milliseconds)
            int retryCount = 0;
            Logger.Log("Connecting...");
            connect = false; // Ensure connect is false initially

            while (retryCount < maxRetries)
            {
                // Check if the cancellation token has been triggered (i.e., form is closing)
                if (clientToken.IsCancellationRequested)
                {
                    MessageBox.Show("Connection attempt canceled by user.");
                    Logger.Log("Connection attempt canceled by user.");
                    break; // Exit retry loop and stop connection attempt
                }

                try
                {
                    // Attempt to connect with a timeout
                    _client = new TcpClient();
                    var connectTask = _client.ConnectAsync(IpAddress, Port);
                    bool connected = connectTask.Wait(TimeSpan.FromMilliseconds(5000)); // 5-second timeout

                    if (!connected)
                    {
                        throw new TimeoutException("Connection attempt timed out.");
                    }

                    // If the connection is successful, proceed to get the stream
                    stream = _client.GetStream();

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
            Dispose();
        }

        public void SendEvent(byte[] eventData)
        {
            Packet packet = new Packet(PacketType.EventData, eventData);
            packet.SendPacket();
        }
       
        public void MouseMoveEventHandler(byte[] eventData) //This implementation seems to be accurate with coordination.
        {
            if (eventData.Length > 0 && eventData[0] == 1) // Mouse Move Event
            {
                uint originalX = BitConverter.ToUInt32(eventData, 1);
                uint originalY = BitConverter.ToUInt32(eventData, 5);

                // Scale mouse coordinates from client resolution to host resolution
                int scaledX = ((int)originalX * screenWidth) / viewport.PictureBox.Size.Width;
                int scaledY = ((int)originalY * screenHeight) / viewport.PictureBox.Size.Height;

                // Update eventData with scaled values
                Array.Copy(BitConverter.GetBytes(scaledX), 0, eventData, 1, 2);
                Array.Copy(BitConverter.GetBytes(scaledY), 0, eventData, 5, 2);
            }
            Packet packet = new Packet(PacketType.EventData, eventData);
            packet.SendPacket();
        }

        public void ReceiveFrame(NetworkStream stream)
        {
            // Receive the screen resolution (width and height) first
            byte[] resolutionInfo = new byte[8]; // 4 bytes for width and 4 bytes for height
            int bytesRead = stream.Read(resolutionInfo, 0, resolutionInfo.Length);
            if (bytesRead == 0) throw new Exception("Server closed the connection.");

            screenWidth = BitConverter.ToInt32(resolutionInfo, 0);
            screenHeight = BitConverter.ToInt32(resolutionInfo, 4);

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
                    viewport.SetImage(receivedImage);
                }
            }
        }

        public void Dispose()
        {
            clientCancellationTokenSource?.Cancel();
            clientCancellationTokenSource?.Dispose();

            // Close client connection if it's open
            if (_client != null && _client.Connected)
            {
                _client.Close();
            }

            // Clean up client-related resources
            _client?.Dispose();

            // Reset client-related variables to prepare for a new connection
            _client = null;
            clientCancellationTokenSource = null;

            viewport.PictureBox.Image = null;  // This will call the Dispose method of Viewport

        }
    }

    public class Server : RLNetwork
    {
        private TcpListener _server;
        private TcpClient client;
        private bool isServerRunning = false; // Track server state
        public IPAddress IpAddress { get; set; }
        public int Port { get; set; }
        private CancellationTokenSource serverCancellationTokenSource;
        CancellationToken serverToken;
        public Server(string ipstr, string portStr)
        {
            int port;
            IPAddress ipAddress;
            // Validate IP Address
            if (!IPAddress.TryParse(ipstr, out ipAddress))
            {
                MessageBox.Show("Invalid IP address. Please enter a valid IPv4 or IPv6 address.");
                return;
            }

            // Validate Port Number
            if (!int.TryParse(portStr, out port) || port < 0 || port > 65535)
            {
                MessageBox.Show("Invalid port number. Please enter a value between 0 and 65535.");
                return;
            }

            IpAddress = ipAddress;
            Port = port;
            if (serverCancellationTokenSource == null)
            {
                serverCancellationTokenSource = new CancellationTokenSource(); // Should be moved to constructor
            }
            serverToken = serverCancellationTokenSource.Token;

            server = this;
        }

        public void EventLoop()
        { 
           ProcessClientEvent();
        }

        public void Start()
        {
            _server = new TcpListener(IpAddress, Port);
            _server.Start(); // Make sure that the host IP is not its own address
            isServerRunning = true;

            _ = Task.Run(async () =>
            {
                try
                {
                    while (isServerRunning && !serverToken.IsCancellationRequested)
                    {
                        Logger.Log("Waiting for client to connect...");
                        client = await _server.AcceptTcpClientAsync();
                        if (serverToken.IsCancellationRequested) break;

                        Logger.Log("Client connected.");
                        _ = Task.Run(() => EventLoop());
                        _ = Task.Run(() => HandleClient(client, serverToken));
                    }
                }
                catch (SocketException ex)
                {
                    Logger.LogError($"SocketException: {ex.Message}");
                }
                catch (Exception ex)
                {
                    Logger.LogError($"Server error: {ex.Message}");
                }
                finally
                {
                    Dispose();
                }
            }, serverToken);
        }

        private void HandleClient(TcpClient _client, CancellationToken token) // External API
        {
            try
            {
                stream = _client.GetStream();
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
                    stream.Write(resolutionInfo, 0, resolutionInfo.Length);

                    // Send image size first
                    byte[] sizeInfo = BitConverter.GetBytes(imageData.Length);
                    stream.Write(sizeInfo, 0, sizeInfo.Length);

                    // Send image data
                    stream.Write(imageData, 0, imageData.Length);
                    stream.Flush();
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

        // Capture screen as a bitmap
        private Bitmap CaptureScreen() // External API temporary will be in RemoteLink.Services namespace
        {
            Bitmap bmp = new Bitmap(Screen.PrimaryScreen.Bounds.Width, Screen.PrimaryScreen.Bounds.Height);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(0, 0, 0, 0, bmp.Size);
            }
            return bmp;
        }

        // Convert Bitmap to byte array
        private byte[] ImageToByteArray(Bitmap bmp) // External API
        {
            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Jpeg); // Use JPEG for compression
                return ms.ToArray();
            }
        }
        public void ProcessClientEvent()
        {
            try
            {
                stream = client.GetStream(); // Use existing stream

                while (client.Connected && !serverToken.IsCancellationRequested)
                {
                    try
                    {
                        Packet packet = Packet.DeserializePacket(stream);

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
                                Logger.Log($"Client {client} disconnected.");
                                client?.Close();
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

        public void SendEvent(byte[] eventData)
        {
            Packet packet = new Packet(PacketType.EventData, eventData);
            packet.SendPacket();
        }

        public void Dispose()
        {
            if (_server != null && _server.Server.IsBound)
            {
                // Stop the server
                _server.Stop();
                isServerRunning = false;
            }
            serverCancellationTokenSource?.Cancel();
            serverCancellationTokenSource?.Dispose();
        }
    }

}
