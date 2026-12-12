using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace LTMessages.Chat
{
    /// <summary>
    /// Key presses sent the way versions up to 1.0.1 sent them: virtual key and scan code together,
    /// with the keys that go down together in one SendInput call. Proven in game, so change with care.
    /// </summary>
    internal static class NativeKeyboard
    {
        public const ushort Return = 0x0D;
        public const ushort Shift = 0x10;
        public const ushort Control = 0x11;
        public const ushort V = 0x56;

        private const uint InputKeyboard = 1;
        private const uint KeyUp = 0x0002;
        private const int ModifierHoldMs = 50;

        public static void Stroke(ushort key) => Send(Input(key, false), Input(key, true));

        public static void Stroke(ushort modifier, ushort key)
        {
            try
            {
                Send(Input(modifier, false), Input(key, false), Input(key, true));
                // The game has to see the modifier still held when it handles the key.
                Thread.Sleep(ModifierHoldMs);
            }
            finally
            {
                Send(Input(modifier, true));
            }
        }

        private static void Send(params INPUT[] inputs)
        {
            if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT))) != inputs.Length)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows rejected the key press");
            }
        }

        private static INPUT Input(ushort key, bool up) => new INPUT
        {
            type = InputKeyboard,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wVk = key,
                    wScan = (ushort)MapVirtualKey(key, 0),
                    dwFlags = up ? KeyUp : 0
                }
            }
        };

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint count, INPUT[] inputs, int size);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint code, uint mapType);

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion U;
        }

        // MOUSEINPUT is the largest member and gives the union the size Windows expects.
        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }
    }
}
