using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RapidKeySwitch
{
    public partial class Main : Form
    {
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private ToolStripMenuItem autoStartItem;
        private ToolStripMenuItem enableDisableItem;

        private static IntPtr hookId = IntPtr.Zero;
        private static LowLevelKeyboardProc proc = HookCallback;

        private static bool aHeld, dHeld, wHeld, sHeld;
        private static Keys currentKey = Keys.None;
        private static bool isEnabled = true;

        public Main()
        {
            InitializeComponent();
            SetupTray();
            SetAutoStart(true);
            HookKeyboard();
        }

        private void SetupTray()
        {
            trayMenu = new ContextMenuStrip();

            enableDisableItem = new ToolStripMenuItem("Disable");
            enableDisableItem.Click += ToggleEnableDisable;

            autoStartItem = new ToolStripMenuItem("Auto Start (On)");
            autoStartItem.Click += ToggleAutoStart;

            trayMenu.Items.Add(enableDisableItem);
            trayMenu.Items.Add(autoStartItem);
            trayMenu.Items.Add("Exit", null, OnExit);

            trayIcon = new NotifyIcon();
            trayIcon.Text = "RapidKeySwitch - Enabled";
            trayIcon.Icon = Properties.Resources.RapidKeySwitch;
            trayIcon.ContextMenuStrip = trayMenu;
            trayIcon.Visible = true;
        }

        private void ToggleEnableDisable(object sender, EventArgs e)
        {
            isEnabled = !isEnabled;
            
            if (isEnabled)
            {
                enableDisableItem.Text = "Disable";
                trayIcon.Text = "RapidKeySwitch - Enabled";
            }
            else
            {
                enableDisableItem.Text = "Enable";
                trayIcon.Text = "RapidKeySwitch - Disabled";
            }
        }

        private void ToggleAutoStart(object sender, EventArgs e)
        {
            bool enabled = IsAutoStartEnabled();

            if (enabled)
            {
                SetAutoStart(false);
                autoStartItem.Text = "Auto Start (Off)";
            }
            else
            {
                SetAutoStart(true);
                autoStartItem.Text = "Auto Start (On)";
            }
        }

        private void OnExit(object sender, EventArgs e)
        {
            trayIcon.Visible = false;
            UnhookKeyboard();
            Application.Exit();
        }

        private void SetAutoStart(bool enable)
        {
            string runKey = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run";
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(runKey, true))
            {
                if (enable)
                    key.SetValue("RapidKeySwitch", Application.ExecutablePath);
                else
                    key.DeleteValue("RapidKeySwitch", false);
            }
        }

        private bool IsAutoStartEnabled()
        {
            string runKey = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run";
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(runKey, false))
            {
                return key.GetValue("RapidKeySwitch") != null;
            }
        }

        private void Main_Load(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Minimized;
            this.ShowInTaskbar = false;
            this.Visible = false;
        }

        // ---------------------------
        // Low Level Keyboard Hook
        // ---------------------------
        private void HookKeyboard()
        {
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                hookId = SetWindowsHookEx(WH_KEYBOARD_LL, proc,
                    GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private void UnhookKeyboard()
        {
            if (hookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(hookId);
                hookId = IntPtr.Zero;
            }
        }

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (!isEnabled || nCode < 0)
                return CallNextHookEx(hookId, nCode, wParam, lParam);

            int vkCode = Marshal.ReadInt32(lParam);
            Keys key = (Keys)vkCode;

            bool keyDown = wParam == (IntPtr)WM_KEYDOWN;
            bool keyUp = wParam == (IntPtr)WM_KEYUP;

            if (key == Keys.A || key == Keys.D || key == Keys.W || key == Keys.S)
            {
                if (keyDown)
                {
                    if (key == Keys.A)
                    {
                        if (dHeld)
                        {
 
                            SimulateKeyUp(Keys.D);
                            dHeld = false;
                        }
                        aHeld = true;
                        currentKey = Keys.A;
                    }
                    else if (key == Keys.D)
                    {
                        if (aHeld)
                        {
     
                            SimulateKeyUp(Keys.A);
                            aHeld = false;
                        }
                        dHeld = true;
                        currentKey = Keys.D;
                    }
                    else if (key == Keys.W)
                    {
                        if (sHeld)
                        {
   
                            SimulateKeyUp(Keys.S);
                            sHeld = false;
                        }
                        wHeld = true;
                        currentKey = Keys.W;
                    }
                    else if (key == Keys.S)
                    {
                        if (wHeld)
                        {
                            SimulateKeyUp(Keys.W);
                            wHeld = false;
                        }
                        sHeld = true;
                        currentKey = Keys.S;
                    }
                }
                else if (keyUp)
                {
                    if (key == Keys.A) aHeld = false;
                    if (key == Keys.D) dHeld = false;
                    if (key == Keys.W) wHeld = false;
                    if (key == Keys.S) sHeld = false;

                    if (!aHeld && !dHeld && !wHeld && !sHeld)
                    {
                        currentKey = Keys.None;
                    }
                }
            }
            
            return CallNextHookEx(hookId, nCode, wParam, lParam);
        }

        private static void SimulateKeyUp(Keys key)
        {
            uint scanCode = MapVirtualKey((uint)key, 0);
            keybd_event((byte)key, (byte)scanCode, KEYEVENTF_KEYUP, 0);
        }

        // ---------------------------
        // WinAPI
        // ---------------------------
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int KEYEVENTF_KEYUP = 0x0002;

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook,
            LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode,
            IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, int dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint uCode, uint uMapType);

       
    }
}


//Made by tenzo