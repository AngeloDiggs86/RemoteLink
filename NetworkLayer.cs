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
            EventHelpers.MouseMoveEventHandler(data);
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
        public CancellationTokenSource clientCancellationTokenSource;
        public CancellationToken clientToken;
        public TcpClient tcp; // Temporary this may move to the Network class and be set by a setter method.  
                                  // This variable being in in the Network class will allow for
                                  // options to connect to either TCP or UDP.
        public Viewport viewport;

        public string IpAddress { get; set; }
        public int Port { get; set; }

        public int screenWidth;
        public int screenHeight;

        public int serverScrWidth; // TEMPORARY
        public int serverScrHeight; // TEMPORARY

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

            screenWidth = Helpers.GetScreenWidth();
            screenHeight = Helpers.GetScreenHeight();
            
            // Only create the cancellation token source once, and reuse it
            if (clientCancellationTokenSource == null)
            {
                clientCancellationTokenSource = new CancellationTokenSource();
            }
            clientToken = clientCancellationTokenSource.Token;
            
            client = this;
        }

        public void Start()
        {
            isConnected = false;

            Helpers.SendRequest(out isConnected, this);

            if (isConnected)
            {
                Logger.Log("Connected");
                viewport.PictureBox.Invoke((MethodInvoker)(() => viewport.PictureBox.Enabled = true));
                try
                {
                    Task.Run(() => EventHelpers.EventLoop());
                    while (tcp.Connected && !clientToken.IsCancellationRequested)
                    {
                        if (!stream.DataAvailable)
                        {
                            Thread.Sleep(100); // Prevent unnecessary CPU usage
                            continue;
                        }
                        else
                        {
                            Helpers.ReceiveFrame(stream);
                        }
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

        public void Dispose()
        {
            clientCancellationTokenSource?.Cancel();
            clientCancellationTokenSource?.Dispose();

            // Close client connection if it's open
            if (tcp != null && tcp.Connected)
            {
                tcp.Close();
            }

            // Clean up client-related resources
            tcp?.Dispose();

            // Reset client-related variables to prepare for a new connection
            tcp = null;
            clientCancellationTokenSource = null;

            viewport.PictureBox.Image = null;  // This will call the Dispose method of Viewport

        }
    }

    public class Server : RLNetwork
    {
        private TcpListener tcpListener;
        public TcpClient tcp;
        private bool isServerRunning = false; // Track server state
        public IPAddress IpAddress { get; set; }

        public int screenWidth;
        public int screenHeight;
        public int Port { get; set; }
        private CancellationTokenSource serverCancellationTokenSource;
        public CancellationToken serverToken;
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

        public void Start()
        {
            tcpListener = new TcpListener(IpAddress, Port);
            tcpListener.Start(); // Make sure that the host IP is not its own address
            isServerRunning = true;

            _ = Task.Run(async () =>
            {
                try
                {
                    while (isServerRunning && !serverToken.IsCancellationRequested)
                    {
                        Logger.Log("Waiting for client to connect...");
                        tcp = await tcpListener.AcceptTcpClientAsync();
                        if (serverToken.IsCancellationRequested) break;

                        Logger.Log("Client connected.");
                        _ = Task.Run(() => EventHelpers.EventDeserializer());
                        _ = Task.Run(() => Helpers.SendFrame(tcp, serverToken));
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

        public void Dispose()
        {
            if (tcpListener != null && tcpListener.Server.IsBound)
            {
                // Stop the server
                tcpListener.Stop();
                isServerRunning = false;
            }
            serverCancellationTokenSource?.Cancel();
            serverCancellationTokenSource?.Dispose();
        }
    }

}
