using System;
using System.Runtime.InteropServices;

namespace RobloxMultiUtility
{
    public class WinApiInputSimulator : IInputSimulator
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Input
        {
            public int Type;
            public InputUnion Union;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MouseInput Mouse;
            [FieldOffset(0)] public KeyboardInput Keyboard;
            [FieldOffset(0)] public HardwareInput Hardware;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MouseInput
        {
            public int Dx;
            public int Dy;
            public uint MouseData;
            public uint DwFlags;
            public uint Time;
            public IntPtr DwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KeyboardInput
        {
            public ushort WVk;
            public ushort WScan;
            public uint DwFlags;
            public uint Time;
            public IntPtr DwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HardwareInput
        {
            public uint UMsg;
            public ushort WParamL;
            public ushort WParamH;
        }

        private const int InputMouse = 0;
        private const int InputKeyboard = 1;
        private const uint MouseEventLeftDown = 0x0002;
        private const uint MouseEventLeftUp = 0x0004;
        private const uint KeyEventKeyUp = 0x0002;
        private const uint KeyEventScanCode = 0x0008;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, Input[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKeyA(uint uCode, uint uMapType);

        public void SendMouseClick()
        {
            Input[] inputs = new Input[2];
            inputs[0].Type = InputMouse;
            inputs[0].Union.Mouse.DwFlags = MouseEventLeftDown;

            inputs[1].Type = InputMouse;
            inputs[1].Union.Mouse.DwFlags = MouseEventLeftUp;

            SendInput(2, inputs, Marshal.SizeOf(typeof(Input)));
        }

        public void SendSpaceJump()
        {
            SendKey(0x20, false);
            SendKey(0x20, true);
        }

        public void KeyDown(char keyChar)
        {
            ushort vk = GetVkCode(keyChar);
            if (vk != 0) SendKey(vk, false);
        }

        public void KeyUp(char keyChar)
        {
            ushort vk = GetVkCode(keyChar);
            if (vk != 0) SendKey(vk, true);
        }

        private ushort GetVkCode(char keyChar)
        {
            return char.ToLowerInvariant(keyChar) switch
            {
                'd' => 0x44,
                'f' => 0x46,
                'j' => 0x4A,
                'k' => 0x4B,
                _ => 0
            };
        }

        private void SendKey(ushort vkCode, bool keyUp)
        {
            ushort scanCode = (ushort)MapVirtualKeyA(vkCode, 0);
            Input[] inputs = new Input[1];
            inputs[0].Type = InputKeyboard;
            inputs[0].Union.Keyboard.WVk = vkCode;
            inputs[0].Union.Keyboard.WScan = scanCode;
            inputs[0].Union.Keyboard.DwFlags = keyUp ? (KeyEventScanCode | KeyEventKeyUp) : KeyEventScanCode;

            SendInput(1, inputs, Marshal.SizeOf(typeof(Input)));
        }
    }
}
