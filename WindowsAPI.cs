using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RemoteLink.WinAPI
{
    internal class WindowsAPI
    {
        [DllImport("user32.dll", SetLastError = true)]
        static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern bool BlockInput(bool fBlockIt);

        [DllImport("user32.dll")]
        static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool AddClipboardFormatListener(IntPtr hWnd);
        public event Action OnClipboardChanged;

        [DllImport("user32.dll")]
        private static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DEVMODE devMode);

        private const int ENUM_CURRENT_SETTINGS = -1;

        [StructLayout(LayoutKind.Sequential)]
        private struct DEVMODE
        {
            private const int CCHDEVICENAME = 32;
            private const int CCHFORMNAME = 32;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CCHDEVICENAME)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;

            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;

            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CCHFORMNAME)]
            public string dmFormName;

            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
        }

        public static void RegisterClipboardListener(IntPtr hwnd)
        {
            AddClipboardFormatListener(hwnd);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct INPUT
        {
            public int type;
            public InputUnion data;
        }

        [StructLayout(LayoutKind.Explicit)]
        struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
        }

        struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public int mouseData;
            public int dwFlags;
            public int time;
            public IntPtr dwExtraInfo;
        }

        struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public int dwFlags;
            public int time;
            public IntPtr dwExtraInfo;
        }

        private const int INPUT_MOUSE = 0;
        private const int INPUT_KEYBOARD = 1;
        private const int MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const int MOUSEEVENTF_LEFTUP = 0x0004;
        private const int MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const int MOUSEEVENTF_RIGHTUP = 0x0010;
        private const int MOUSEEVENTF_WHEEL = 0x0800;
        private const int KEYEVENTF_KEYDOWN = 0x0000;
        private const int KEYEVENTF_KEYUP = 0x0002;
        public static int WM_CLIPBOARDUPDATE = 0x031D;

        // Function to send mouse button down
        public static void SendMouseButtonDown(int x, int y, bool isRightClick)
        {
            INPUT[] input = new INPUT[1];
            input[0].type = INPUT_MOUSE;
            input[0].data.mi.dx = x;
            input[0].data.mi.dy = y;
            input[0].data.mi.dwFlags = isRightClick ? MOUSEEVENTF_RIGHTDOWN : MOUSEEVENTF_LEFTDOWN;

            SendInput(1, input, Marshal.SizeOf(typeof(INPUT)));
        }

        // Function to send mouse button up
        public static void SendMouseButtonUp(int x, int y, bool isRightClick)
        {
            INPUT[] input = new INPUT[1];
            input[0].type = INPUT_MOUSE;
            input[0].data.mi.dx = x;
            input[0].data.mi.dy = y;
            input[0].data.mi.dwFlags = isRightClick ? MOUSEEVENTF_RIGHTUP : MOUSEEVENTF_LEFTUP;

            SendInput(1, input, Marshal.SizeOf(typeof(INPUT)));
        }


        // Function unction using SendInput for cursor movement

        public static void SetCursorPosition(int x, int y)
        {
            int screenWidth = Screen.PrimaryScreen.Bounds.Width;
            int screenHeight = Screen.PrimaryScreen.Bounds.Height;

            // Ensure x and y are within screen bounds
            x = Math.Max(0, Math.Min(x, screenWidth - 1));
            y = Math.Max(0, Math.Min(y, screenHeight - 1));

            // Move cursor
            SetCursorPos(x, y);
        }

        public static void SendMouseScroll(int scrollAmount)
        {
            INPUT[] inputs = new INPUT[1];

            // Set up the scroll event
            inputs[0].type = INPUT_MOUSE;
            inputs[0].data.mi.dx = 0;  // No movement in the X direction
            inputs[0].data.mi.dy = 0;  // No movement in the Y direction
            inputs[0].data.mi.mouseData = scrollAmount;  // Amount to scroll (120 or -120 for each scroll notch)
            inputs[0].data.mi.dwFlags = MOUSEEVENTF_WHEEL;  // Flag indicating it's a scroll event
            inputs[0].data.mi.time = 0;
            inputs[0].data.mi.dwExtraInfo = IntPtr.Zero;

            // Send the input event to the system
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        // Function to send keyboard event
        public static void SendKeyPress(ushort keyCode)
        {
            INPUT[] inputs = new INPUT[1];

            inputs[0].type = INPUT_KEYBOARD;
            inputs[0].data.ki.wVk = keyCode;
            inputs[0].data.ki.dwFlags = KEYEVENTF_KEYDOWN;

            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void SendKeyRelease(ushort keyCode)
        {
            INPUT[] inputs = new INPUT[1];

            inputs[0].type = INPUT_KEYBOARD;
            inputs[0].data.ki.wVk = keyCode;
            inputs[0].data.ki.dwFlags = KEYEVENTF_KEYUP;

            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        public static int GetScreenWidth()
        {
            DEVMODE devMode = new DEVMODE();
            devMode.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));

            if (EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref devMode))
            {
                return devMode.dmPelsWidth;
            }
            else
            {
                throw new InvalidOperationException("Unable to retrieve display width.");
            }
        }

        public static int GetScreenHeight()
        {
            DEVMODE devMode = new DEVMODE();
            devMode.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));

            if (EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref devMode))
            {
                return devMode.dmPelsHeight;
            }
            else
            {
                throw new InvalidOperationException("Unable to retrieve display height.");
            }
        }
    }
}
