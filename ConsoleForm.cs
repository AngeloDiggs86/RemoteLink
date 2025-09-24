using MaterialSkin.Controls;
using RemoteLink.Debug;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RemoteLink
{
    public partial class console : MaterialForm
    {
        public console()
        {
            InitializeComponent();

            // Ensure the consoleDisp (RichTextBox) is properly configured
            consoleDisp.Dock = DockStyle.Fill;
            consoleDisp.ReadOnly = true; // Prevent user editing
            consoleDisp.BackColor = Color.Black; // Dark mode style
            consoleDisp.ForeColor = Color.White; // Default text color
            consoleDisp.Font = new Font("Consolas", 10); // Make it look like a console

            // Allow window to be movable and minimizable
            this.FormBorderStyle = FormBorderStyle.Sizable;  // Allow resizing (if needed)
            this.MaximizeBox = true;  // Enable maximizing
            this.MinimizeBox = true;  // Enable minimizing
            this.ControlBox = true;   // Enable both minimize and maximize buttons
        }

        // UpdateConsole method correctly handling Invoke
        public void UpdateConsole(string message, Logger.LogLevel level)
        {
            if (consoleDisp.InvokeRequired)
            {
                consoleDisp.Invoke(new Action(() => UpdateConsole(message, level))); // Use lambda for parameter passing
            }
            else
            {
                // Set color based on log level
                switch (level)
                {
                    case Logger.LogLevel.INFO:
                        consoleDisp.SelectionColor = Color.White;
                        break;
                    case Logger.LogLevel.WARNING:
                        consoleDisp.SelectionColor = Color.Orange;
                        break;
                    case Logger.LogLevel.ERROR:
                        consoleDisp.SelectionColor = Color.Red;
                        break;
                    case Logger.LogLevel.DEBUG:
                        consoleDisp.SelectionColor = Color.Green;
                        break;
                }

                // Append message properly
                consoleDisp.AppendText(message + Environment.NewLine);
                consoleDisp.SelectionColor = consoleDisp.ForeColor; // Reset to default color
            }
        }

        private void ConsoleForm_Load(object sender, EventArgs e)
        {
            Logger.OnLogMessage += UpdateConsole; // Subscribe to logger
        }

        private void ConsoleForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            Logger.OnLogMessage -= UpdateConsole; // Unsubscribe to avoid memory leaks
        }
    }
}
