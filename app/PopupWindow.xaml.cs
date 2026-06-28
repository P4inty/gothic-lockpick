using System.Windows;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Threading;
using Lockpick.Core;

namespace Lockpick;

/// <summary>
/// Native execute popup: 3-2-1 countdown, live progress, abort. Reused across
/// runs (hidden, not closed) so it is instant every time.
/// </summary>
public partial class PopupWindow : Window
{
    private List<Move> _solution = new();
    private Action? _onClosed;

    private EscHook? _escHook;
    private volatile bool _abort;
    private int _lastStep;
    private bool _finished;
    private DispatcherTimer? _countdown;

    public PopupWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) =>
            Native.RoundCorners(new WindowInteropHelper(this).Handle);
    }

    public void Run(List<Move> solution, Action onClosed)
    {
        _solution = solution;
        _onClosed = onClosed;
        _finished = false;
        _abort = false;
        _lastStep = 0;

        ExTotal.Text = $"/ {_solution.Count}";
        ShowView(ViewCountdown);
        ShowCentered();
        StartCountdown();
    }

    private void StartCountdown()
    {
        int n = 3;
        CdDigit.Text = n.ToString();
        _countdown = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _countdown.Tick += (_, _) =>
        {
            n--;
            if (n >= 1)
            {
                CdDigit.Text = n.ToString();
            }
            else
            {
                _countdown!.Stop();
                _countdown = null;
                ShowView(ViewExec);
                SetProgress(ExFill, 0);
                ExStep.Text = "0";
                StartExecution();
            }
        };
        _countdown.Start();
    }

    private void StartExecution()
    {
        _abort = false;
        _lastStep = 0;
        _escHook = new EscHook(() => _abort = true);

        var thread = new Thread(() =>
        {
            try
            {
                Automation.ExecuteSolution(
                    _solution,
                    abortFlag: () => _abort,
                    stepCallback: step =>
                    {
                        _lastStep = step;
                        Dispatcher.BeginInvoke(() => PushStep(step));
                    });
            }
            finally
            {
                Dispatcher.BeginInvoke(Finish);
            }
        })
        { IsBackground = true };
        thread.Start();
    }

    private void PushStep(int step)
    {
        ExStep.Text = step.ToString();
        ExTotal.Text = $"/ {_solution.Count}";
        SetProgress(ExFill, _solution.Count == 0 ? 0 : (double)step / _solution.Count);
    }

    private void Finish()
    {
        if (_finished) return;
        _finished = true;

        _escHook?.Dispose();
        _escHook = null;

        if (_abort)
        {
            int total = _solution.Count;
            SetProgress(AbFill, total == 0 ? 0 : (double)_lastStep / total);
            AbHint.Text = $"stopped at step {_lastStep} / {total}";
            ShowView(ViewAborted);

            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
            timer.Tick += (_, _) => { timer.Stop(); HideAndRestore(); };
            timer.Start();
        }
        else
        {
            HideAndRestore();
        }
    }

    private void HideAndRestore()
    {
        Hide();
        _onClosed?.Invoke();
    }

    private void ShowView(UIElement view)
    {
        ViewCountdown.Visibility = view == ViewCountdown ? Visibility.Visible : Visibility.Collapsed;
        ViewExec.Visibility = view == ViewExec ? Visibility.Visible : Visibility.Collapsed;
        ViewAborted.Visibility = view == ViewAborted ? Visibility.Visible : Visibility.Collapsed;
    }

    private static void SetProgress(System.Windows.Controls.Border fill, double fraction)
    {
        // The track has ~292px inner width (340 - 24*2 padding - 2*1 border).
        const double trackWidth = 290;
        fill.Width = Math.Max(0, Math.Min(1, fraction)) * trackWidth;
    }

    private void ShowCentered()
    {
        // Ensure the window has measured so Width/Height are known.
        UpdateLayout();
        Left = (SystemParameters.PrimaryScreenWidth - ActualWidth) / 2;
        Top = (SystemParameters.PrimaryScreenHeight - ActualHeight) / 2;
        Show();
        Activate();
        Topmost = true;
        Left = (SystemParameters.PrimaryScreenWidth - ActualWidth) / 2;
        Top = (SystemParameters.PrimaryScreenHeight - ActualHeight) / 2;
    }
}
