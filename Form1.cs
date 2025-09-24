using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Remoting.Messaging;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;

using RemoteLink.Debug;
using RemoteLink.Events;
using RemoteLink.Network;
using RemoteLink.WinAPI;
using RemoteLink.helpers;
using RemoteLink.ClipboardVirtualFiles;

namespace RemoteLink
{
    public partial class RemoteLinkApp : MaterialForm
    {
        private console consoleForm; // Add a reference to the ConsoleForm
        private SettingsFrom settingsForm;
        private bool isClient;
        public RemoteLinkApp()
        {
            InitializeComponent();
            WindowsAPI.RegisterClipboardListener(this.Handle);

            // Initialize the ConsoleForm
            consoleForm = new console();
            consoleForm.Show(); // Show the console form when the app starts

            // Attach event handlers to detect hover changes
            viewPort.MouseEnter += Viewport_MouseEnter;
            viewPort.MouseLeave += Viewport_MouseLeave;
            viewPort.Enabled = false;
            this.KeyPreview = true;

            // Set the default focus to the form initially
            SetFocusMode(true);

            // Create a MaterialSkinManager instance
            var skinManager = MaterialSkinManager.Instance;

            // Set the theme
            skinManager.AddFormToManage(this); // External
            skinManager.Theme = MaterialSkinManager.Themes.DARK;  // You can change this to LIGHT if you prefer // External API
            skinManager.ColorScheme = new ColorScheme(Primary.Blue800, Primary.Blue900, Primary.Blue500, Accent.LightBlue200, TextShade.WHITE); // External API

            AddSettingsButton(); //External API
        }

        // Method to create and add the settings button
        private void AddSettingsButton()
        {
            Button settingsButton = new Button();
            settingsButton.Size = new Size(30, 30);
            settingsButton.Location = new Point(10, 775); // Adjust position as needed
            settingsButton.FlatStyle = FlatStyle.Flat;
            settingsButton.FlatAppearance.BorderSize = 0; // Remove border
            settingsButton.BackgroundImage = Image.FromFile("Settings_Icon.png"); // Ensure path is correct
            settingsButton.BackgroundImageLayout = ImageLayout.Stretch;
            settingsButton.Click += SettingsButton_Click;

            this.Controls.Add(settingsButton);
        }

        // Click event handler for settings button
        private void SettingsButton_Click(object sender, EventArgs e)
        {
            focusBlockerLabel.Focus();
            settingsForm = new SettingsFrom();
            settingsForm.ShowDialog();
        }

        private void RemoteLink_Load(object sender, EventArgs e)
        {
            /*var files = new VirtualFile[]
            {
                new VirtualFile
                {
                    Name = "Test.txt",
                    Length = 12,
                    LastWriteTime = DateTime.Now,
                    StreamProvider = () => new MemoryStream(Encoding.UTF8.GetBytes("Hello Remote!")),
                    IsDirectory = false
                }
            };

            var dataObject = new VirtualFileDataObject(files);
            
            int result = Ole.OleSetClipboard(dataObject);
            Logger.Log("Result: " + result);*/
        }

        // ========================= SERVER (HOST) CODE ========================= //

        private void disconnect_Click(object sender, EventArgs e)
        {
            focusBlockerLabel.Focus();
            if (RLNetwork.client != null)
            {
                Logger.Log("Disconnected from server"); // Log the disconnection
                EventQueue.Instance.EnqueueInput(new DisconnectEvent(DisconnectReason.ClientInitiated));
                RLNetwork.client.Dispose();
            }

            if (RLNetwork.server != null)
            {
                RLNetwork.server.Dispose();
            }
        }


        private void makeClient_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Starting as Client...");
            Logger.Log("Started as Client");

            focusBlockerLabel.Focus();
            Client client = new Client(hostIP.Text.Trim(), portText.Text.Trim(), viewPort);
            viewPort.Enabled = true;
            isClient = true;
            Task.Run(() => client.Start());
        }
           
        private void makeHost_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Starting as Host...");
            Logger.Log("Started as Host");

            focusBlockerLabel.Focus();
            Server server = new Server(hostIP.Text.Trim(), portText.Text.Trim());
            isClient = false;
            Task.Run(() => server.Start());
        }

        private void FormClosingEvent(object sender, FormClosingEventArgs e)
        {
            // Dispose of the Client object
            if (RLNetwork.client != null)
            {
                EventQueue.Instance.EnqueueInput(new DisconnectEvent(DisconnectReason.ClientInitiated));
                RLNetwork.client.Dispose();
            }

            // Dispose of the Server object (Make sure it stops running properly)
            if (RLNetwork.server != null)
            {
                EventQueue.Instance.EnqueueInput(new DisconnectEvent(DisconnectReason.ServerShutdown));
                RLNetwork.server.Dispose();
            }
        }

        private void ConsoleButton_Click(object sender, EventArgs e)
        {
            
        }

        // ========================= AUTO-FOCUS HANDLING ========================= //

        private void Viewport_MouseEnter(object sender, EventArgs e)
        {
   
            SetFocusMode(false); // Focus on viewport
        }

        private void Viewport_MouseLeave(object sender, EventArgs e)
        {
           
            SetFocusMode(true); // Focus on form
        }

        private void SetFocusMode(bool formMode)
        {
            if (formMode)
            {
                // Remove viewport event handlers
                MouseMove -= Viewport_MouseMove;
                KeyDown -= Viewport_KeyDown;
                this.KeyDown -= Viewport_KeyDown;
                this.KeyUp -= Viewport_KeyUp;
                KeyUp -= Viewport_KeyUp;
                this.MouseMove -= Viewport_MouseMove;
            }
            else
            {
                // Capture input only from the viewport
                MouseMove += Viewport_MouseMove;
                this.MouseMove -= Viewport_MouseMove;
                this.KeyDown -= Viewport_KeyDown;
                KeyDown += Viewport_KeyDown;
                this.KeyUp -= Viewport_KeyUp;
                KeyUp += Viewport_KeyUp;
            }
        }


        // ========================= EVENT HANDLING ========================= //
        private void Viewport_MouseMove(object sender, MouseEventArgs e)
        {
            byte[] mouseMoveData = EventProcessor.Instance.EventSerializer(new MouseMovedEvent(e.Location));
            RLNetwork.Send(mouseMoveData);
        }

        private void Viewport_MouseDown(object sender, MouseEventArgs e)
        {
            // Determine which button was clicked
            MouseButtonType buttonType = MouseButtonType.Left; // Default to left click
          
            switch (e.Button)
            {
                case MouseButtons.Left:
                    buttonType = MouseButtonType.Left;
                    break;
                case MouseButtons.Right:
                    buttonType = MouseButtonType.Right;
                    break;
                case MouseButtons.Middle:
                    buttonType = MouseButtonType.Middle;
                    break;
            }

            // Serialize the event with the correct button type
            EventQueue.Instance.EnqueueInput(new MouseButtonPressedEvent(e.Location, buttonType));
        }
        private void Viewport_MouseUp(object sender, MouseEventArgs e)
        {
            // Determine which button was released
            MouseButtonType buttonType = MouseButtonType.Left; // Default to left click

            switch (e.Button)
            {
                case MouseButtons.Left:
                    buttonType = MouseButtonType.Left;
                    break;
                case MouseButtons.Right:
                    buttonType = MouseButtonType.Right;
                    break;
                case MouseButtons.Middle:
                    buttonType = MouseButtonType.Middle;
                    break;
            }

            // Serialize the event with the correct button type for mouse button release
            EventQueue.Instance.EnqueueInput(new MouseButtonReleasedEvent(e.Location, buttonType));
        }

        private void Viewport_MouseWheel(object sender, MouseEventArgs e)
        {
            EventQueue.Instance.EnqueueInput(new MouseScrolledEvent(e.Delta));
        }

        private void Viewport_KeyDown(object sender, KeyEventArgs e)
        {
            EventQueue.Instance.EnqueueInput(new KeyPressedEvent(e.KeyCode));
        }

        private void Viewport_KeyUp(object sender, KeyEventArgs e)
        {
            EventQueue.Instance.EnqueueInput(new KeyReleasedEvent(e.KeyCode));
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WindowsAPI.WM_CLIPBOARDUPDATE && isClient)
            {
                if (ClipboardMonitor.ContainsText())
                {
                    string clipboardText = ClipboardMonitor.GetText();
                    EventQueue.Instance.EnqueueInput(new ClipboardEvent(clipboardText));
                }
                else if (ClipboardMonitor.ContainsImage()) 
                {
                    Image clipboardImage = ClipboardMonitor.GetImage();
                    EventQueue.Instance.EnqueueInput(new ClipboardEvent(clipboardImage)); 
                }
                else if (ClipboardMonitor.ContainsFileDropList()) // Fails when large file structures are copied
                {
                    List<string> clipboardFileDropList = ClipboardMonitor.GetFileDropList();
                    FileHandler.FileStreamRoutine(new ClipboardEvent(clipboardFileDropList));
                    //EventQueue.Instance.EnqueueInput(new ClipboardEvent(clipboardFileDropList));
                }
            }
            base.WndProc(ref m);
        }
    }
}
