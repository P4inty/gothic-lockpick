using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Lockpick.Core;

namespace Lockpick;

public partial class MainWindow : Window
{
    private static readonly string[] Roman =
        { "I", "II", "III", "IV", "V", "VI", "VII", "VIII" };

    private int _nPlates = 5;
    private int[] _pins = new int[5];
    private List<Move>? _lastSolution;

    private PopupWindow? _popup;

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) =>
            Native.UseDarkTitleBar(new WindowInteropHelper(this).Handle);
        Loaded += (_, _) =>
        {
            ResetPins();
            BuildPlates();
            BuildPinGrid();
            ShowReady();
            SetExecuteEnabled(false);
            SolveBtn.MouseLeftButtonUp += (_, _) => Solve();
            ExecuteBtn.MouseLeftButtonUp += (_, _) => Execute();

            // Hover feedback.
            SolveBtn.MouseEnter += (_, _) => SolveBtn.Effect = SolveShadow(14, 0.5);
            SolveBtn.MouseLeave += (_, _) => SolveBtn.Effect = SolveShadow(10, 0.3);
            HoverSwap(ExecuteBtn, ExecHoverBg, ExecHoverBorder);

            // Pre-warm the execute popup so the first Execute is instant.
            _popup = new PopupWindow();
        };
    }

    private T Res<T>(string key) => (T)FindResource(key);

    private void ResetPins()
    {
        _pins = new int[_nPlates];
        for (int i = 0; i < _nPlates; i++) _pins[i] = 4;
    }

    // ---- Plates -----------------------------------------------------------
    private void BuildPlates()
    {
        PlatesHost.Children.Clear();
        for (int n = 3; n <= 8; n++)
        {
            int value = n;
            bool active = n == _nPlates;

            var text = new TextBlock
            {
                Text = n.ToString(),
                FontFamily = Res<FontFamily>("FontMono"),
                FontSize = 13,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 7, 0, 7),
                Foreground = active ? Res<Brush>("OnInk") : Res<Brush>("Faint"),
            };
            var cell = new Border
            {
                CornerRadius = new CornerRadius(5),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                Margin = new Thickness(n == 3 ? 0 : 2.5, 0, n == 8 ? 0 : 2.5, 0),
                Background = active ? Res<Brush>("Garnet") : Res<Brush>("PlateInactive"),
                BorderBrush = active ? Res<Brush>("AccentBorder") : Res<Brush>("PlateBorder"),
                Child = text,
            };
            if (active)
                cell.Effect = Glow("#d8564a", 11, 0.4);
            else
                HoverSwap(cell, PlateHoverBg, PlateHoverBorder);

            cell.MouseLeftButtonUp += (_, _) => SetPlates(value);
            PlatesHost.Children.Add(cell);
        }
    }

    private void SetPlates(int n)
    {
        _nPlates = n;
        ResetPins();
        _lastSolution = null;
        SetExecuteEnabled(false);
        BuildPlates();
        BuildPinGrid();
        ShowReady();
    }

    // ---- Pin grid ---------------------------------------------------------
    private void BuildPinGrid()
    {
        PinHost.Children.Clear();
        for (int plate = _nPlates - 1; plate >= 0; plate--)
        {
            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 7),
            };

            row.Children.Add(new TextBlock
            {
                Text = Roman[plate],
                Width = 24,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0),
                FontFamily = Res<FontFamily>("FontImFell"),
                FontStyle = FontStyles.Italic,
                FontSize = 15,
                Foreground = Res<Brush>("Muted"),
                VerticalAlignment = VerticalAlignment.Center,
            });

            for (int pos = 1; pos <= 7; pos++)
            {
                int p = plate, v = pos;
                row.Children.Add(MakeDot(plate, pos, () => SetPin(p, v)));
            }
            PinHost.Children.Add(row);
        }
    }

    private Border MakeDot(int plate, int pos, Action onClick)
    {
        bool on = _pins[plate] == pos;
        bool target = !on && pos == 4;

        var num = new TextBlock
        {
            Text = pos.ToString(),
            FontFamily = Res<FontFamily>("FontMono"),
            FontSize = 11,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = on ? Res<Brush>("DotInk")
                       : target ? new SolidColorBrush(Color.FromRgb(0x9a, 0x7a, 0x78))
                       : Res<Brush>("OffNum"),
        };
        var dot = new Border
        {
            Width = 26,
            Height = 26,
            CornerRadius = new CornerRadius(13),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 7, 0),
            Cursor = Cursors.Hand,
            Child = num,
            Background = on ? Res<Brush>("DotOn")
                       : target ? Res<Brush>("TargetDotBg")
                       : Res<Brush>("OffDotBg"),
            BorderBrush = on ? Res<Brush>("AccentBorder")
                        : target ? Res<Brush>("TargetDotBorder")
                        : Res<Brush>("OffDotBorder"),
        };
        if (on) dot.Effect = Glow("#d8564a", 12, 0.55);
        else HoverSwap(dot, DotHoverBg, DotHoverBorder);

        dot.MouseLeftButtonUp += (_, _) => onClick();
        return dot;
    }

    private void SetPin(int plate, int value)
    {
        _pins[plate] = value;
        BuildPinGrid();
    }

    // ---- Actions ----------------------------------------------------------
    private async void Solve()
    {
        ShowSolving();
        SetExecuteEnabled(false);
        _lastSolution = null;

        SolveResult result = await Pipeline.SolveFromPinsAsync((int[])_pins.Clone());

        if (result.Solution is { Count: > 0 })
        {
            _lastSolution = result.Solution;
            ShowSolved(result);
            SetExecuteEnabled(true);
        }
        else
        {
            ShowError();
        }
    }

    private void Execute()
    {
        if (_lastSolution is not { Count: > 0 }) return;

        _popup ??= new PopupWindow();
        Hide();
        _popup.Run(_lastSolution, () =>
        {
            Show();
            Activate();
            Topmost = true;
        });
    }

    private void SetExecuteEnabled(bool on)
    {
        ExecuteBtn.Opacity = on ? 1.0 : 0.5;
        ExecuteBtn.IsHitTestVisible = on;
    }

    // ---- Panel states -----------------------------------------------------
    private void ShowReady()
    {
        var box = IconBox("⚷", Res<Brush>("IconBoxBorder"), 17, new SolidColorBrush(Color.FromRgb(0x5e, 0x50, 0x52)));
        PanelContent.Content = CenteredState(box,
            Heading("Match the in-game pins", Res<Brush>("Secondary")),
            Sub("then press Solve"));
    }

    private void ShowSolving()
    {
        PanelContent.Content = CenteredState(Spinner(),
            Heading("Querying UnlockMyLoot…", Res<Brush>("Secondary")),
            Sub("searching 32 curated locks · BFS standby"));
    }

    private void ShowError()
    {
        var box = IconBox("!", new SolidColorBrush(Color.FromArgb(0x66, 0xd6, 0xa2, 0x4e)), 18, Res<Brush>("Amber"));
        PanelContent.Content = CenteredState(box,
            Heading("No solution found", Res<Brush>("AmberHead")),
            Sub("Not in DB · BFS exhausted.\nRe-check the pin positions.", lineHeight: true));
    }

    private void ShowSolved(SolveResult result)
    {
        var root = new StackPanel();

        // Chips
        var chips = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
        chips.Children.Add(Chip(result.FoundInDb ? "✓ DB MATCH" : "✓ SOLVED", db: true));
        int moves = result.Solution!.Count;
        chips.Children.Add(Chip($"{moves} MOVE{(moves == 1 ? "" : "S")}", db: false));
        chips.Children.Add(Chip($"{Math.Round(result.SolveMs)} ms", db: false));
        root.Children.Add(chips);

        root.Children.Add(new TextBlock
        {
            Text = "Move sequence",
            FontFamily = Res<FontFamily>("FontImFellSC"),
            FontSize = 13,
            Foreground = Res<Brush>("Faint"),
            Margin = new Thickness(0, 0, 0, 10),
        });

        foreach (var g in GroupMoves(result.Solution!))
            root.Children.Add(GroupRow(g.plate, g.keys));

        PanelContent.Content = root;
    }

    private static List<(int plate, List<char> keys)> GroupMoves(List<Move> sol)
    {
        var groups = new List<(int plate, List<char> keys)>();
        foreach (var m in sol)
        {
            char key = m.Dir == 'L' ? 'A' : 'D';
            if (groups.Count > 0 && groups[^1].plate == m.Disk)
                groups[^1].keys.Add(key);
            else
                groups.Add((m.Disk, new List<char> { key }));
        }
        return groups;
    }

    private FrameworkElement GroupRow(int plate, List<char> keys)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 9) };

        var badge = new StackPanel { Width = 34, HorizontalAlignment = HorizontalAlignment.Center };
        badge.Children.Add(new TextBlock
        {
            Text = "PLATE",
            FontFamily = Res<FontFamily>("FontMono"),
            FontSize = 8,
            Foreground = Res<Brush>("Faint2"),
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        badge.Children.Add(new TextBlock
        {
            Text = Roman[plate],
            FontFamily = Res<FontFamily>("FontImFell"),
            FontStyle = FontStyles.Italic,
            FontSize = 18,
            Foreground = Res<Brush>("Secondary"),
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        row.Children.Add(badge);

        row.Children.Add(new Border
        {
            Width = 1,
            Background = Res<Brush>("PanelBorder"),
            Margin = new Thickness(11, 0, 11, 0),
        });

        var keysPanel = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        foreach (char k in keys) keysPanel.Children.Add(Keycap(k));
        row.Children.Add(keysPanel);

        return row;
    }

    private Border Keycap(char key)
    {
        var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(new TextBlock
        {
            Text = key == 'A' ? "◄" : "►",
            FontSize = 13,
            Foreground = Res<Brush>("AccentBright"),
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        stack.Children.Add(new TextBlock
        {
            Text = key.ToString(),
            FontFamily = Res<FontFamily>("FontMono"),
            FontSize = 9,
            Foreground = Res<Brush>("ChipInk"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 1, 0, 0),
        });
        return new Border
        {
            Width = 30,
            Height = 34,
            Margin = new Thickness(0, 0, 5, 5),
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            Background = Res<Brush>("Keycap"),
            BorderBrush = Res<Brush>("KeycapBorder"),
            Child = stack,
        };
    }

    private Border Chip(string text, bool db)
    {
        return new Border
        {
            CornerRadius = new CornerRadius(5),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(8, 4, 8, 4),
            Margin = new Thickness(0, 0, 6, 0),
            Background = db ? new SolidColorBrush(Color.FromArgb(0x1a, 0xd8, 0x56, 0x4a)) : Res<Brush>("ChipBg"),
            BorderBrush = db ? new SolidColorBrush(Color.FromArgb(0x59, 0xd8, 0x56, 0x4a)) : Res<Brush>("ChipBorder"),
            Child = new TextBlock
            {
                Text = text,
                FontFamily = Res<FontFamily>("FontMono"),
                FontSize = 10,
                Foreground = db ? Res<Brush>("AccentBright") : Res<Brush>("ChipInk"),
            },
        };
    }

    // ---- Small visual helpers --------------------------------------------
    private Border IconBox(string glyph, Brush border, double size, Brush fg)
    {
        return new Border
        {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            BorderBrush = border,
            Margin = new Thickness(0, 0, 0, 11),
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = new TextBlock
            {
                Text = glyph,
                FontFamily = new FontFamily("Segoe UI Symbol"),
                FontSize = size,
                Foreground = fg,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };
    }

    private TextBlock Heading(string text, Brush fg) => new()
    {
        Text = text,
        FontFamily = Res<FontFamily>("FontImFell"),
        FontSize = 17,
        Foreground = fg,
        HorizontalAlignment = HorizontalAlignment.Center,
        TextAlignment = TextAlignment.Center,
    };

    private TextBlock Sub(string text, bool lineHeight = false) => new()
    {
        Text = text,
        FontFamily = Res<FontFamily>("FontMono"),
        FontSize = 11,
        Foreground = Res<Brush>("Faint2"),
        Margin = new Thickness(0, lineHeight ? 6 : 5, 0, 0),
        HorizontalAlignment = HorizontalAlignment.Center,
        TextAlignment = TextAlignment.Center,
        LineHeight = lineHeight ? 18 : double.NaN,
    };

    private static FrameworkElement CenteredState(UIElement icon, UIElement heading, UIElement sub)
    {
        var stack = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MinHeight = 122,
        };
        stack.Children.Add(icon);
        stack.Children.Add(heading);
        stack.Children.Add(sub);
        return stack;
    }

    private FrameworkElement Spinner()
    {
        var ring = new Ellipse
        {
            Width = 26,
            Height = 26,
            StrokeThickness = 2,
            Stroke = Res<Brush>("PanelBorder"),
        };
        var arc = new Ellipse
        {
            Width = 26,
            Height = 26,
            StrokeThickness = 2,
            Stroke = Res<Brush>("AccentMid"),
            StrokeDashArray = new DoubleCollection { 5, 100 },
            StrokeDashCap = PenLineCap.Round,
            RenderTransformOrigin = new Point(0.5, 0.5),
        };
        var rot = new RotateTransform();
        arc.RenderTransform = rot;
        rot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360,
            new Duration(TimeSpan.FromSeconds(0.8))) { RepeatBehavior = RepeatBehavior.Forever });

        var grid = new Grid { Width = 26, Height = 26, Margin = new Thickness(0, 0, 0, 13), HorizontalAlignment = HorizontalAlignment.Center };
        grid.Children.Add(ring);
        grid.Children.Add(arc);
        return grid;
    }

    private static DropShadowEffect Glow(string hex, double blur, double opacity) => new()
    {
        Color = (Color)ColorConverter.ConvertFromString(hex),
        BlurRadius = blur,
        ShadowDepth = 0,
        Opacity = opacity,
    };

    // ---- Hover ------------------------------------------------------------
    private static SolidColorBrush B(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }

    private static readonly Brush PlateHoverBg = B("#211b1c");
    private static readonly Brush PlateHoverBorder = B("#5a3c3b");
    private static readonly Brush DotHoverBg = B("#2a2123");
    private static readonly Brush DotHoverBorder = B("#6b403c");
    private static readonly Brush ExecHoverBg = B("#241f20");
    private static readonly Brush ExecHoverBorder = B("#5a4a4c");

    private static void HoverSwap(Border b, Brush hoverBg, Brush hoverBorder)
    {
        Brush bg = b.Background, bd = b.BorderBrush;
        b.MouseEnter += (_, _) => { b.Background = hoverBg; b.BorderBrush = hoverBorder; };
        b.MouseLeave += (_, _) => { b.Background = bg; b.BorderBrush = bd; };
    }

    private static DropShadowEffect SolveShadow(double blur, double opacity) => new()
    {
        Color = (Color)ColorConverter.ConvertFromString("#d8564a"),
        BlurRadius = blur,
        ShadowDepth = 3,
        Direction = 270,
        Opacity = opacity,
    };
}
