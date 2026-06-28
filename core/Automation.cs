using System.Runtime.InteropServices;

namespace Lockpick.Core;

/// <summary>
/// Keyboard automation for Gothic Remake lockpicking via Win32 SendInput.
///
/// Game controls:  W/S navigate plates (up/down), A/D rotate selected plate.
/// Keys are sent as hardware scan codes (like the Python `keyboard` lib) so
/// the game's DirectInput layer picks them up reliably.
///
/// Port of src/automation.py (execute_solution_threaded).
/// </summary>
public static class Automation
{
    // Hardware scan codes (set 1).
    private const ushort ScanW = 0x11;
    private const ushort ScanS = 0x1F;
    private const ushort ScanA = 0x1E;
    private const ushort ScanD = 0x20;

    private const int PressDelayMs = 30;  // 0.03
    private const int MoveDelayMs = 80;   // 0.08
    private const int NavDelayMs = 40;    // 0.04
    private const int InitialDelayMs = 800;

    /// <summary>
    /// Execute moves. Honors <paramref name="abortFlag"/> and reports progress
    /// through <paramref name="stepCallback"/> (1-based step index).
    /// Intended to run on a background thread.
    /// </summary>
    public static void ExecuteSolution(
        IReadOnlyList<Move> moves,
        Func<bool> abortFlag,
        Action<int> stepCallback,
        int startPlate = 0)
    {
        if (moves.Count == 0)
            return;

        Thread.Sleep(InitialDelayMs);

        int current = startPlate;

        for (int i = 0; i < moves.Count; i++)
        {
            if (abortFlag())
                break;

            var (disk, direction) = (moves[i].Disk, moves[i].Dir);

            // L → A (rotate right / +1), R → D (rotate left / -1)
            ushort dirScan = direction == 'L' ? ScanA : ScanD;

            // Navigate — NEVER wrap, just go up or down.
            if (disk > current)
            {
                for (int k = 0; k < disk - current; k++)
                    TapNav(ScanW);
            }
            else if (disk < current)
            {
                for (int k = 0; k < current - disk; k++)
                    TapNav(ScanS);
            }
            current = disk;

            // Rotate
            Press(dirScan);
            Thread.Sleep(PressDelayMs);
            Release(dirScan);
            Thread.Sleep(MoveDelayMs);

            stepCallback(i + 1);
        }
    }

    private static void TapNav(ushort scan)
    {
        Press(scan);
        Thread.Sleep(PressDelayMs);
        Release(scan);
        Thread.Sleep(NavDelayMs);
    }

    // ---- Win32 SendInput ------------------------------------------------

    private static void Press(ushort scan) => SendScan(scan, keyUp: false);
    private static void Release(ushort scan) => SendScan(scan, keyUp: true);

    private static void SendScan(ushort scan, bool keyUp)
    {
        uint flags = KEYEVENTF_SCANCODE | (keyUp ? KEYEVENTF_KEYUP : 0u);
        var input = new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wVk = 0,
                    wScan = scan,
                    dwFlags = flags,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero,
                }
            }
        };

        // cbSize must equal the full INPUT size (its union is sized by the
        // largest member, MOUSEINPUT). If it doesn't, SendInput fails silently
        // and no key is sent.
        SendInput(1, new[] { input }, Marshal.SizeOf<INPUT>());
    }

    private const int INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_SCANCODE = 0x0008;

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public int type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public HARDWAREINPUT hi;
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

    // Declared so the INPUT union has its true (largest-member) size.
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

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    /// <summary>
    /// Exposed for tests: the marshalled INPUT size SendInput receives as
    /// cbSize. Must be 40 on x64 / 28 on x86, or SendInput silently no-ops.
    /// </summary>
    internal static int InputStructSize => Marshal.SizeOf<INPUT>();
}
