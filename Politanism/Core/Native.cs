using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Politanism.Core
{
    internal static class Native
    {
        public const int WM_SETREDRAW = 0x000B;
        public const int WM_NCLBUTTONDOWN = 0x00A1;
        public const int WM_NCHITTEST = 0x0084;
        public const int HTCAPTION = 0x0002;
        public const int EM_GETFIRSTVISIBLELINE = 0x00CE;
        public const int WM_USER = 0x0400;
        public const int EM_GETSCROLLPOS = WM_USER + 221;
        public const int EM_SETSCROLLPOS = WM_USER + 222;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;

            public POINT(int x, int y)
            {
                X = x;
                Y = y;
            }
        }

        [DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessagePtr(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessagePoint(IntPtr hWnd, int msg, IntPtr wParam, ref POINT lParam);

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        public static void Suspend(Control control)
        {
            if (control == null || !control.IsHandleCreated) return;
            SendMessagePtr(control.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
        }

        public static void Resume(Control control)
        {
            if (control == null || !control.IsHandleCreated) return;
            SendMessagePtr(control.Handle, WM_SETREDRAW, new IntPtr(1), IntPtr.Zero);
            control.Invalidate();
        }

        public static int FirstVisibleLine(Control control)
        {
            if (control == null || !control.IsHandleCreated) return 0;
            return (int)SendMessagePtr(control.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero);
        }

        public static POINT GetScrollPos(Control control)
        {
            POINT point = new POINT();
            if (control != null && control.IsHandleCreated)
            {
                SendMessagePoint(control.Handle, EM_GETSCROLLPOS, IntPtr.Zero, ref point);
            }
            return point;
        }

        public static void SetScrollPos(Control control, POINT point)
        {
            if (control == null || !control.IsHandleCreated) return;
            SendMessagePoint(control.Handle, EM_SETSCROLLPOS, IntPtr.Zero, ref point);
        }

        public static void DragWindow(IntPtr handle)
        {
            ReleaseCapture();
            SendMessagePtr(handle, WM_NCLBUTTONDOWN, new IntPtr(HTCAPTION), IntPtr.Zero);
        }
    }
}
