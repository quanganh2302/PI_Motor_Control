using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PI_Control
{
    public class MotorViewModel : INotifyPropertyChanged, IDisposable
    {
        private readonly Motion.AcsMotorService _motor;

        // Choose your axis mapping (same as your WinForms: Y=0, X=2)
        private const int AxisY = 0;
        private const int AxisX = 1;

        private double _jogSpeed = 10.0; // units per second
        public double JogSpeed
        {
            get => _jogSpeed;
            set { if (_jogSpeed != value) { _jogSpeed = value; OnPropertyChanged(); } }
        }
        public double MinJogSpeed { get; } = 0.0;  // allow 0 to stop
        public double MaxJogSpeed { get; } = 200;  // set your machine’s safe max
        public double JogTick { get; } = 1.0;  // slider tick step

        private CancellationTokenSource _runCts; // for sequence cancel

        private bool _lastArrivedOk;
        public bool LastArrivedOk { get => _lastArrivedOk; set { _lastArrivedOk = value; OnPropertyChanged(); } }

        private string _lastArrivedNote;
        public string LastArrivedNote { get => _lastArrivedNote; set { _lastArrivedNote = value; OnPropertyChanged(); } }

        // UI fields for the new panel
        private string _sequencePointsText = "200,100\r\n200,-100\r\n0,0";
        public string SequencePointsText { get => _sequencePointsText; set { _sequencePointsText = value; OnPropertyChanged(); } }

        private int _perStepTimeoutMs = 5000;
        public int PerStepTimeoutMs { get => _perStepTimeoutMs; set { _perStepTimeoutMs = value; OnPropertyChanged(); } }


        // Commands
        public ICommand JogXCWCommand { get; }
        public ICommand JogXCCWCommand { get; }
        public ICommand StopJogXCommand { get; }

        public ICommand JogYCWCommand { get; }
        public ICommand JogYCCWCommand { get; }
        public ICommand StopJogYCommand { get; }
        public ICommand GoToOnceCommand { get; }
        public ICommand RunSequenceCommand { get; }
        public ICommand CancelSequenceCommand { get; }

        // Bindable properties
        private string _xRPos = "0.0000";
        public string XRPos { get => _xRPos; set { _xRPos = value; OnPropertyChanged(); } }

        private string _xFPos = "0.0000";
        public string XFPos { get => _xFPos; set { _xFPos = value; OnPropertyChanged(); } }

        private string _xPE = "0.0000";
        public string XPE { get => _xPE; set { _xPE = value; OnPropertyChanged(); } }

        private string _xFVel = "0.0000";
        public string XFVel { get => _xFVel; set { _xFVel = value; OnPropertyChanged(); } }

        private string _yRPos = "0.0000";
        public string YRPos { get => _yRPos; set { _yRPos = value; OnPropertyChanged(); } }

        private string _yFPos = "0.0000";
        public string YFPos { get => _yFPos; set { _yFPos = value; OnPropertyChanged(); } }

        private string _yPE = "0.0000";
        public string YPE { get => _yPE; set { _yPE = value; OnPropertyChanged(); } }

        private string _yFVel = "0.0000";
        public string YFVel { get => _yFVel; set { _yFVel = value; OnPropertyChanged(); } }

        private bool _isConnected;
        public bool IsConnected { get => _isConnected; set { _isConnected = value; OnPropertyChanged(); } }

        // Inputs/outputs (optional)
        private int _inputs;
        public int Inputs { get => _inputs; set { _inputs = value; OnPropertyChanged(); } }

        private int _outputs;
        public int Outputs { get => _outputs; set { _outputs = value; OnPropertyChanged(); } }

        // Bindable editor fields
        public double TargetX { get; set; }
        public double TargetY { get; set; }

        // Commands
        public ICommand ConnectCommand { get; }
        public ICommand StartMonitorCommand { get; }
        public ICommand EnableAxesCommand { get; }
        public ICommand DisableAllCommand { get; }
        public ICommand SetZeroXCommand { get; }
        public ICommand SetZeroYCommand { get; }
        public ICommand MoveAbsXCommand { get; }
        public ICommand MoveAbsYCommand { get; }
        public ICommand HaltAllCommand { get; }
        public ICommand CommuitedCommand { get; }
        public IMotionAction MotionAction { get; set; }
        // Bindable flags
        private bool _xEnabled; public bool XEnabled { get => _xEnabled; set { _xEnabled = value; OnPropertyChanged(); } }
        private bool _yEnabled; public bool YEnabled { get => _yEnabled; set { _yEnabled = value; OnPropertyChanged(); } }
        public MotorViewModel()
        {
            // Make sure ctor runs on UI thread so SynchronizationContext.Current is the Dispatcher context
            _motor = new Motion.AcsMotorService(SynchronizationContext.Current, monitorIntervalMs: 50);
            _motor.StatusUpdated += OnStatusUpdated;
            _motor.ProgramEnded += (_, idx) => { /* optional: handle */ };
            _motor.PhysicalMotionEnded += (_, idx) => { /* optional: handle */ };

            // Jog X
            JogXCWCommand = new RelayCommand(_ => _motor.Jog(AxisX, +JogSpeed));
            JogXCCWCommand = new RelayCommand(_ => _motor.Jog(AxisX, -JogSpeed));
            StopJogXCommand = new RelayCommand(_ => _motor.StopJog(AxisX));

            // Jog Y
            JogYCWCommand = new RelayCommand(_ => _motor.Jog(AxisY, +JogSpeed));
            JogYCCWCommand = new RelayCommand(_ => _motor.Jog(AxisY, -JogSpeed));
            StopJogYCommand = new RelayCommand(_ => _motor.StopJog(AxisY));

            ConnectCommand = new RelayCommand(_ => Connect());
            StartMonitorCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.StartMonitoring(); });
            EnableAxesCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.Enable(AxisY, AxisX); });
            DisableAllCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.DisableAll(); });
            SetZeroXCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.SetZero(AxisX); });
            SetZeroYCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.SetZero(AxisY); });
            MoveAbsXCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.MoveAbsolute(AxisX, TargetX); });
            MoveAbsYCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.MoveAbsolute(AxisY, TargetY); });
            HaltAllCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.Halt(AxisY, AxisX); });
            CommuitedCommand = new RelayCommand(_ => { if (_motor.IsConnected) _motor.Commuited(); });

            _motor.XYArrived += (_, data) =>
            {
                LastArrivedOk = true;
                LastArrivedNote = $"Arrived XY ({data.x:0.###}, {data.y:0.###})";
            };

            GoToOnceCommand = new RelayCommand(async _ =>
            {
                await GoToAsync(
                    TargetX, TargetY,
                    onArrived: async ct =>
                    {
                        if (MotionAction != null)
                            await MotionAction.OnArrivedAsync(TargetX, TargetY, ct);
                    },
                    timeoutMs: PerStepTimeoutMs);
            });


            RunSequenceCommand = new RelayCommand(async _ =>
            {
                if (_runCts != null) return;
                _runCts = new CancellationTokenSource();

                var pts = ParseSequencePoints(SequencePointsText);
                if (pts.Count == 0) { LastArrivedNote = "No valid points."; _runCts.Dispose(); _runCts = null; return; }

                try
                {
                    await RunSequenceAsync(
                        pts,
                        perPointAction: async (index, ct) =>
                        {
                            if (MotionAction != null)
                                await MotionAction.OnStepAsync(index, pts.Count, pts[index].x, pts[index].y, ct);
                        },
                        perStepTimeoutMs: PerStepTimeoutMs,
                        externalCt: _runCts.Token);
                }
                finally
                {
                    _runCts.Dispose(); _runCts = null;
                }
            });


            CancelSequenceCommand = new RelayCommand(_ =>
            {
                _runCts?.Cancel();
            });


        }

        private void Connect()
        {
            try
            {
                // Your controller IP/port
                _motor.Connect("10.0.0.100", 701);
                IsConnected = true;

                // Optionally commutate and enable on connect
                //_motor.Commutate(AxisY, AxisX);
                //_motor.Enable(AxisY, AxisX);

                _motor.StartMonitoring();
            }
            catch (Exception ex)
            {
                // TODO: surface to UI as needed
                IsConnected = false;
                System.Diagnostics.Debug.WriteLine(ex);
            }
        }

        private void OnStatusUpdated(object s, Motion.AcsMotorService.StatusSnapshotEventArgs e)
        {
            var axX = Array.Find(e.Snapshot.Axis, a => a.AxisNo == AxisX); // AxisX = 1
            var axY = Array.Find(e.Snapshot.Axis, a => a.AxisNo == AxisY); // AxisY = 0


            if (axX != null)
            {
                XEnabled = axX.IsEnabled;
                XRPos = axX.RPos.ToString("0.0000");
                XFPos = axX.FPos.ToString("0.0000");
                XFVel = axX.FVel.ToString("0.0000");
                XPE = axX.FollowingError.ToString("0.0000");
            }
            if (axY != null)
            {
                YEnabled = axY.IsEnabled;
                YRPos = axY.RPos.ToString("0.0000");
                YFPos = axY.FPos.ToString("0.0000");
                YFVel = axY.FVel.ToString("0.0000");
                YPE = axY.FollowingError.ToString("0.0000");
            }
        }

        public void StartJog(int axis, double signedSpeed)
        {
            if (_motor?.IsConnected == true)
                _motor.Jog(axis, signedSpeed);
        }

        public void StopJog(int axis)
        {
            if (_motor?.IsConnected == true)
                _motor.StopJog(axis);
        }

        public void Dispose()
        {
            _motor?.Dispose();
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public async Task<bool> GoToAsync(
            double x, double y,
            Func<CancellationToken, Task> onArrived = null,
            int timeoutMs = 5000,
            double? vX = null, double? vY = null,
            CancellationToken externalCt = default(CancellationToken))
        {
            if (_motor == null || !_motor.IsConnected) return false;

            var cts = CancellationTokenSource.CreateLinkedTokenSource(externalCt);
            try
            {
                LastArrivedOk = false;
                LastArrivedNote = string.Format(CultureInfo.InvariantCulture, "Moving to ({0:0.###}, {1:0.###})…", x, y);

                bool ok = await _motor.MoveToXYAndWaitAsync(
                    AxisX, x, AxisY, y,
                    vX, vY,
                    posTol: 0.005, velTol: 0.01,
                    settleMs: 150, timeoutMs: timeoutMs,
                    ct: cts.Token);

                LastArrivedOk = ok;
                LastArrivedNote = ok
                    ? string.Format(CultureInfo.InvariantCulture, "Arrived ({0:0.###}, {1:0.###})", x, y)
                    : string.Format(CultureInfo.InvariantCulture, "Timeout moving to ({0:0.###}, {1:0.###})", x, y);

                if (ok && onArrived != null)
                    await onArrived(cts.Token);

                return ok;
            }
            catch (OperationCanceledException)
            {
                LastArrivedOk = false;
                LastArrivedNote = "Move canceled.";
                return false;
            }
            catch (Exception ex)
            {
                LastArrivedOk = false;
                LastArrivedNote = "Error: " + ex.Message;
                return false;
            }
            finally
            {
                cts.Dispose();
            }
        }

        public async Task<bool> RunSequenceAsync(
            IReadOnlyList<(double x, double y)> positions,
            Func<int, CancellationToken, Task> perPointAction,
            int perStepTimeoutMs = 5000,
            CancellationToken externalCt = default(CancellationToken))
        {
            if (positions == null || positions.Count == 0) return true;

            var cts = CancellationTokenSource.CreateLinkedTokenSource(externalCt);
            try
            {
                for (int i = 0; i < positions.Count; i++)
                {
                    var p = positions[i];

                    // 1) Move & wait (with timeout)
                    bool reached = await GoToAsync(p.x, p.y, null, perStepTimeoutMs, externalCt: cts.Token);
                    if (!reached)
                    {
                        LastArrivedOk = false;
                        LastArrivedNote = string.Format(
                            CultureInfo.InvariantCulture,
                            "Step {0}/{1}: timeout to ({2:0.###}, {3:0.###}). Sequence aborted.",
                            i + 1, positions.Count, p.x, p.y);
                        return false;
                    }

                    // 2) Action with same timeout rule
                    CancellationTokenSource stepCts = null;
                    CancellationTokenSource linked = null;
                    try
                    {
                        stepCts = new CancellationTokenSource(perStepTimeoutMs);
                        linked = CancellationTokenSource.CreateLinkedTokenSource(cts.Token, stepCts.Token);

                        if (perPointAction != null)
                            await perPointAction(i, linked.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        LastArrivedOk = false;
                        LastArrivedNote = string.Format(
                            CultureInfo.InvariantCulture,
                            "Step {0}/{1}: action exceeded {2} ms. Sequence aborted.",
                            i + 1, positions.Count, perStepTimeoutMs);
                        return false;
                    }
                    catch (Exception ex)
                    {
                        LastArrivedOk = false;
                        LastArrivedNote = string.Format(
                            CultureInfo.InvariantCulture,
                            "Step {0}/{1}: action error: {2}. Sequence aborted.",
                            i + 1, positions.Count, ex.Message);
                        return false;
                    }
                    finally
                    {
                        if (linked != null) linked.Dispose();
                        if (stepCts != null) stepCts.Dispose();
                    }
                }

                LastArrivedOk = true;
                LastArrivedNote = string.Format(CultureInfo.InvariantCulture, "Sequence complete: {0} point(s).", positions.Count);
                return true;
            }
            finally
            {
                cts.Dispose();
            }
        }

        // Parse "x,y" lines
        private static List<(double x, double y)> ParseSequencePoints(string text)
        {
            var list = new List<(double x, double y)>();
            if (string.IsNullOrWhiteSpace(text)) return list;

            var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                var parts = trimmed.Split(new[] { ',', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                double x, y;
                if (parts.Length >= 2 &&
                    double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x) &&
                    double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y))
                {
                    list.Add((x, y));
                }
            }
            return list;
        }


    }



    // Minimal RelayCommand
    public class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        private readonly Predicate<object> _canExecute;
        public RelayCommand(Action<object> execute, Predicate<object> canExecute = null)
        {
            _execute = execute; _canExecute = canExecute;
        }
        public bool CanExecute(object parameter) => _canExecute?.Invoke(parameter) ?? true;
        public void Execute(object parameter) => _execute(parameter);
        public event EventHandler CanExecuteChanged { add { } remove { } }
    }

}
