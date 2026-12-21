namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// Physical key layout of the AK820 Pro (82 keys, 15 columns x 6 rows).
/// </summary>
public static class AjazzAk820Layout
{
    public const int Columns = 15;
    public const int Rows = 6;

    /// <summary>
    /// Key positions (column, row) in hardware order, matching the LED order
    /// used by the community SignalRGB driver.
    /// </summary>
    public static IEnumerable<(int x, int y)> KeyPositions()
    {
        // Row 0: Esc, F1-F12, Del
        for (int x = 0; x < 14; x++)
            yield return (x, 0);

        // Row 1: `, 1-0, -, =, Backspace, Home
        for (int x = 0; x < 15; x++)
            yield return (x, 1);

        // Row 2: Tab, Q-P, [, ], \, PgUp
        for (int x = 0; x < 15; x++)
            yield return (x, 2);

        // Row 3: CapsLock, A-L, ;, ', Enter, PgDn
        for (int x = 0; x < 12; x++)
            yield return (x, 3);
        yield return (13, 3);
        yield return (14, 3);

        // Row 4: Left Shift, Z-M, ,, ., /, Right Shift, Up, End
        yield return (0, 4);
        for (int x = 2; x <= 12; x++)
            yield return (x, 4);
        yield return (13, 4);
        yield return (14, 4);

        // Row 5: Left Ctrl, Win, Alt, Space, Right Alt, Fn, Right Ctrl, Left, Down, Right
        foreach (int x in new[] { 0, 1, 2, 6, 9, 10, 11, 12, 13, 14 })
            yield return (x, 5);
    }
}
