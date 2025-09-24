using RemoteLink.Debug;

namespace RemoteLink
{
    partial class RemoteLinkApp
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code
        
        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.materialRaisedButton1 = new MaterialSkin.Controls.MaterialRaisedButton();
            this.hostIP = new System.Windows.Forms.RichTextBox();
            this.materialLabel1 = new MaterialSkin.Controls.MaterialLabel();
            this.materialLabel2 = new MaterialSkin.Controls.MaterialLabel();
            this.richTextBox2 = new System.Windows.Forms.RichTextBox();
            this.richTextBox3 = new System.Windows.Forms.RichTextBox();
            this.portText = new System.Windows.Forms.RichTextBox();
            this.materialLabel3 = new MaterialSkin.Controls.MaterialLabel();
            this.materialLabel4 = new MaterialSkin.Controls.MaterialLabel();
            this.materialLabel5 = new MaterialSkin.Controls.MaterialLabel();
            this.ClientIP = new System.Windows.Forms.RichTextBox();
            this.viewPort = new System.Windows.Forms.PictureBox();
            this.makeClient = new MaterialSkin.Controls.MaterialFlatButton();
            this.makeHost = new MaterialSkin.Controls.MaterialFlatButton();
            this.materialRaisedButton2 = new MaterialSkin.Controls.MaterialRaisedButton();
            this.focusBlockerLabel = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.viewPort)).BeginInit();
            this.SuspendLayout();
            // 
            // materialRaisedButton1
            // 
            this.materialRaisedButton1.Depth = 0;
            this.materialRaisedButton1.Location = new System.Drawing.Point(12, 349);
            this.materialRaisedButton1.MouseState = MaterialSkin.MouseState.HOVER;
            this.materialRaisedButton1.Name = "materialRaisedButton1";
            this.materialRaisedButton1.Primary = true;
            this.materialRaisedButton1.Size = new System.Drawing.Size(118, 23);
            this.materialRaisedButton1.TabIndex = 0;
            this.materialRaisedButton1.Text = "Disconnect";
            this.materialRaisedButton1.UseVisualStyleBackColor = true;
            this.materialRaisedButton1.Click += new System.EventHandler(this.disconnect_Click);
            // 
            // hostIP
            // 
            this.hostIP.Location = new System.Drawing.Point(12, 97);
            this.hostIP.Name = "hostIP";
            this.hostIP.Size = new System.Drawing.Size(148, 25);
            this.hostIP.TabIndex = 1;
            this.hostIP.Text = "";
            // 
            // materialLabel1
            // 
            this.materialLabel1.AutoSize = true;
            this.materialLabel1.Depth = 0;
            this.materialLabel1.Font = new System.Drawing.Font("Roboto", 11F);
            this.materialLabel1.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(222)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))));
            this.materialLabel1.Location = new System.Drawing.Point(12, 70);
            this.materialLabel1.MouseState = MaterialSkin.MouseState.HOVER;
            this.materialLabel1.Name = "materialLabel1";
            this.materialLabel1.Size = new System.Drawing.Size(148, 24);
            this.materialLabel1.TabIndex = 2;
            this.materialLabel1.Text = "Host IP Address";
            // 
            // materialLabel2
            // 
            this.materialLabel2.AutoSize = true;
            this.materialLabel2.Depth = 0;
            this.materialLabel2.Font = new System.Drawing.Font("Roboto", 11F);
            this.materialLabel2.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(222)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))));
            this.materialLabel2.Location = new System.Drawing.Point(12, 125);
            this.materialLabel2.MouseState = MaterialSkin.MouseState.HOVER;
            this.materialLabel2.Name = "materialLabel2";
            this.materialLabel2.Size = new System.Drawing.Size(104, 24);
            this.materialLabel2.TabIndex = 3;
            this.materialLabel2.Text = "UserName:";
            // 
            // richTextBox2
            // 
            this.richTextBox2.Location = new System.Drawing.Point(12, 152);
            this.richTextBox2.Name = "richTextBox2";
            this.richTextBox2.Size = new System.Drawing.Size(118, 28);
            this.richTextBox2.TabIndex = 4;
            this.richTextBox2.Text = "";
            // 
            // richTextBox3
            // 
            this.richTextBox3.Location = new System.Drawing.Point(12, 212);
            this.richTextBox3.Name = "richTextBox3";
            this.richTextBox3.Size = new System.Drawing.Size(118, 30);
            this.richTextBox3.TabIndex = 5;
            this.richTextBox3.Text = "";
            // 
            // portText
            // 
            this.portText.Location = new System.Drawing.Point(12, 273);
            this.portText.Name = "portText";
            this.portText.Size = new System.Drawing.Size(118, 27);
            this.portText.TabIndex = 6;
            this.portText.Text = "";
            // 
            // materialLabel3
            // 
            this.materialLabel3.AutoSize = true;
            this.materialLabel3.Depth = 0;
            this.materialLabel3.Font = new System.Drawing.Font("Roboto", 11F);
            this.materialLabel3.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(222)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))));
            this.materialLabel3.Location = new System.Drawing.Point(12, 183);
            this.materialLabel3.MouseState = MaterialSkin.MouseState.HOVER;
            this.materialLabel3.Name = "materialLabel3";
            this.materialLabel3.Size = new System.Drawing.Size(94, 24);
            this.materialLabel3.TabIndex = 7;
            this.materialLabel3.Text = "Password";
            // 
            // materialLabel4
            // 
            this.materialLabel4.AutoSize = true;
            this.materialLabel4.Depth = 0;
            this.materialLabel4.Font = new System.Drawing.Font("Roboto", 11F);
            this.materialLabel4.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(222)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))));
            this.materialLabel4.Location = new System.Drawing.Point(12, 246);
            this.materialLabel4.MouseState = MaterialSkin.MouseState.HOVER;
            this.materialLabel4.Name = "materialLabel4";
            this.materialLabel4.Size = new System.Drawing.Size(45, 24);
            this.materialLabel4.TabIndex = 8;
            this.materialLabel4.Text = "Port";
            // 
            // materialLabel5
            // 
            this.materialLabel5.AutoSize = true;
            this.materialLabel5.Depth = 0;
            this.materialLabel5.Font = new System.Drawing.Font("Roboto", 11F);
            this.materialLabel5.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(222)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))));
            this.materialLabel5.Location = new System.Drawing.Point(179, 70);
            this.materialLabel5.MouseState = MaterialSkin.MouseState.HOVER;
            this.materialLabel5.Name = "materialLabel5";
            this.materialLabel5.Size = new System.Drawing.Size(155, 24);
            this.materialLabel5.TabIndex = 9;
            this.materialLabel5.Text = "Client IP Address";
            // 
            // ClientIP
            // 
            this.ClientIP.Location = new System.Drawing.Point(183, 97);
            this.ClientIP.Name = "ClientIP";
            this.ClientIP.Size = new System.Drawing.Size(151, 25);
            this.ClientIP.TabIndex = 10;
            this.ClientIP.Text = "";
            // 
            // viewPort
            // 
            this.viewPort.Location = new System.Drawing.Point(183, 128);
            this.viewPort.Margin = new System.Windows.Forms.Padding(0);
            this.viewPort.Name = "viewPort";
            this.viewPort.Size = new System.Drawing.Size(1700, 900);
            this.viewPort.TabIndex = 11;
            this.viewPort.TabStop = false;
            this.viewPort.KeyUp += new System.Windows.Forms.KeyEventHandler(this.Viewport_KeyUp);
            this.viewPort.KeyDown += new System.Windows.Forms.KeyEventHandler(this.Viewport_KeyDown);
            this.viewPort.MouseDown += new System.Windows.Forms.MouseEventHandler(this.Viewport_MouseDown);
            this.viewPort.MouseEnter += new System.EventHandler(this.Viewport_MouseEnter);
            this.viewPort.MouseLeave += new System.EventHandler(this.Viewport_MouseLeave);
            this.viewPort.MouseMove += new System.Windows.Forms.MouseEventHandler(this.Viewport_MouseMove);
            this.viewPort.MouseUp += new System.Windows.Forms.MouseEventHandler(this.Viewport_MouseUp);
            this.viewPort.MouseWheel += new System.Windows.Forms.MouseEventHandler(this.Viewport_MouseWheel);
            // 
            // makeClient
            // 
            this.makeClient.AutoSize = true;
            this.makeClient.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.makeClient.Depth = 0;
            this.makeClient.Location = new System.Drawing.Point(341, 83);
            this.makeClient.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
            this.makeClient.MouseState = MaterialSkin.MouseState.HOVER;
            this.makeClient.Name = "makeClient";
            this.makeClient.Primary = false;
            this.makeClient.Size = new System.Drawing.Size(122, 36);
            this.makeClient.TabIndex = 12;
            this.makeClient.Text = "Make Client";
            this.makeClient.UseVisualStyleBackColor = true;
            this.makeClient.Click += new System.EventHandler(this.makeClient_Click);
            // 
            // makeHost
            // 
            this.makeHost.AutoSize = true;
            this.makeHost.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.makeHost.Depth = 0;
            this.makeHost.Location = new System.Drawing.Point(471, 83);
            this.makeHost.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
            this.makeHost.MouseState = MaterialSkin.MouseState.HOVER;
            this.makeHost.Name = "makeHost";
            this.makeHost.Primary = false;
            this.makeHost.Size = new System.Drawing.Size(109, 36);
            this.makeHost.TabIndex = 13;
            this.makeHost.Text = "Make Host";
            this.makeHost.UseVisualStyleBackColor = true;
            this.makeHost.Click += new System.EventHandler(this.makeHost_Click);
            // 
            // materialRaisedButton2
            // 
            this.materialRaisedButton2.Depth = 0;
            this.materialRaisedButton2.Location = new System.Drawing.Point(12, 559);
            this.materialRaisedButton2.MouseState = MaterialSkin.MouseState.HOVER;
            this.materialRaisedButton2.Name = "materialRaisedButton2";
            this.materialRaisedButton2.Primary = true;
            this.materialRaisedButton2.Size = new System.Drawing.Size(104, 23);
            this.materialRaisedButton2.TabIndex = 14;
            this.materialRaisedButton2.Text = "Console";
            this.materialRaisedButton2.UseVisualStyleBackColor = true;
            this.materialRaisedButton2.Click += new System.EventHandler(this.ConsoleButton_Click);
            // 
            // focusBlockerLabel
            // 
            this.focusBlockerLabel.AutoSize = true;
            this.focusBlockerLabel.Location = new System.Drawing.Point(116, 103);
            this.focusBlockerLabel.Name = "focusBlockerLabel";
            this.focusBlockerLabel.Size = new System.Drawing.Size(44, 16);
            this.focusBlockerLabel.TabIndex = 15;
            this.focusBlockerLabel.Text = "label1";
            // 
            // RemoteLinkApp
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Control;
            this.ClientSize = new System.Drawing.Size(1920, 1080);
            this.Controls.Add(this.materialRaisedButton2);
            this.Controls.Add(this.makeHost);
            this.Controls.Add(this.makeClient);
            this.Controls.Add(this.viewPort);
            this.Controls.Add(this.ClientIP);
            this.Controls.Add(this.materialLabel5);
            this.Controls.Add(this.materialLabel4);
            this.Controls.Add(this.materialLabel3);
            this.Controls.Add(this.portText);
            this.Controls.Add(this.richTextBox3);
            this.Controls.Add(this.richTextBox2);
            this.Controls.Add(this.materialLabel2);
            this.Controls.Add(this.materialLabel1);
            this.Controls.Add(this.hostIP);
            this.Controls.Add(this.materialRaisedButton1);
            this.Controls.Add(this.focusBlockerLabel);
            this.ForeColor = System.Drawing.SystemColors.ActiveCaptionText;
            this.Name = "RemoteLinkApp";
            this.Text = "RemoteLink";
            this.WindowState = System.Windows.Forms.FormWindowState.Minimized;
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.FormClosingEvent);
            this.Load += new System.EventHandler(this.RemoteLink_Load);
            ((System.ComponentModel.ISupportInitialize)(this.viewPort)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private MaterialSkin.Controls.MaterialRaisedButton materialRaisedButton1;
        private System.Windows.Forms.RichTextBox hostIP;
        private MaterialSkin.Controls.MaterialLabel materialLabel1;
        private MaterialSkin.Controls.MaterialLabel materialLabel2;
        private System.Windows.Forms.RichTextBox richTextBox2;
        private System.Windows.Forms.RichTextBox richTextBox3;
        private System.Windows.Forms.RichTextBox portText;
        private MaterialSkin.Controls.MaterialLabel materialLabel3;
        private MaterialSkin.Controls.MaterialLabel materialLabel4;
        private MaterialSkin.Controls.MaterialLabel materialLabel5;
        private System.Windows.Forms.RichTextBox ClientIP;
        private System.Windows.Forms.PictureBox viewPort;
        private MaterialSkin.Controls.MaterialFlatButton makeClient;
        private MaterialSkin.Controls.MaterialFlatButton makeHost;
        private MaterialSkin.Controls.MaterialRaisedButton materialRaisedButton2;
        private System.Windows.Forms.Label focusBlockerLabel;
    }
}

