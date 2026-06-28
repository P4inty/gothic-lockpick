using Lockpick.Core;
using Xunit;

namespace Lockpick.Tests;

public class AutomationTests
{
    [Fact]
    public void InputStructSize_MatchesWin32()
    {
        // SendInput requires cbSize == sizeof(INPUT) exactly, where the union
        // is sized by its largest member (MOUSEINPUT). A too-small struct makes
        // SendInput fail silently — no keystrokes reach the game.
        int expected = Environment.Is64BitProcess ? 40 : 28;
        Assert.Equal(expected, Automation.InputStructSize);
    }
}
