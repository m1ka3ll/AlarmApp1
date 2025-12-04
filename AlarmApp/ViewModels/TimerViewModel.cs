using System;
using System.Diagnostics;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.Dispatching;

namespace AlarmApp.ViewModels
{
    public class TimerViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        void OnPropertyChanged([CallerMemberName] string propertyName = "")
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        // ----- Режимы -----
        private bool _isTimerMode = true;
        public bool IsTimerMode
        {
            get => _isTimerMode;
            set
            {
                if (_isTimerMode == value) return;
                _isTimerMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TimerButtonColor));
                OnPropertyChanged(nameof(StopwatchButtonColor));
            }
        }

        public string TimerButtonColor => IsTimerMode ? "#F97316" : "#2D4A40";
        public string StopwatchButtonColor => IsTimerMode ? "#2D4A40" : "#F97316";

        // ----- Отображаемое время -----
        private string _displayTime = "00:00:00";
        public string DisplayTime
        {
            get => _displayTime;
            set
            {
                if (_displayTime == value) return;
                _displayTime = value;
                OnPropertyChanged();
            }
        }

        // ----- Поля ввода для таймера -----
        private string _timerHours = "0";
        public string TimerHours
        {
            get => _timerHours;
            set
            {
                if (_timerHours == value) return;
                _timerHours = value;
                OnPropertyChanged();
            }
        }

        private string _timerMinutes = "0";
        public string TimerMinutes
        {
            get => _timerMinutes;
            set
            {
                if (_timerMinutes == value) return;
                _timerMinutes = value;
                OnPropertyChanged();
            }
        }

        private string _timerSeconds = "0";
        public string TimerSeconds
        {
            get => _timerSeconds;
            set
            {
                if (_timerSeconds == value) return;
                _timerSeconds = value;
                OnPropertyChanged();
            }
        }

        // ----- Таймер -----
        private readonly IDispatcherTimer _dispatcherTimer;
        private TimeSpan _timerRemaining;
        private bool _isRunning;

        // ----- Секундомер -----
        private readonly Stopwatch _stopwatch = new Stopwatch();

        // ----- Команды -----
        public ICommand SetModeCommand { get; }
        public ICommand StartCommand { get; }
        public ICommand PauseCommand { get; }
        public ICommand ResetCommand { get; }

        public TimerViewModel()
        {
            SetModeCommand = new Command<string>(SetMode);
            StartCommand = new Command(Start);
            PauseCommand = new Command(Pause);
            ResetCommand = new Command(Reset);

            _dispatcherTimer = Application.Current.Dispatcher.CreateTimer();
            _dispatcherTimer.Interval = TimeSpan.FromMilliseconds(100);
            _dispatcherTimer.Tick += OnTimerTick;
        }

        private void SetMode(string? mode)
        {
            if (string.Equals(mode, "Timer", StringComparison.OrdinalIgnoreCase))
            {
                IsTimerMode = true;
                Reset();
            }
            else
            {
                IsTimerMode = false;
                Reset();
            }
        }

        private void Start()
        {
            if (IsTimerMode)
            {
                int h = ParseOrZero(TimerHours);
                int m = ParseOrZero(TimerMinutes);
                int s = ParseOrZero(TimerSeconds);

                _timerRemaining = new TimeSpan(h, m, s);
                if (_timerRemaining <= TimeSpan.Zero)
                    return;

                _isRunning = true;
                _dispatcherTimer.Start();
                UpdateDisplayFromTimer();
            }
            else
            {
                if (!_stopwatch.IsRunning)
                {
                    _stopwatch.Start();
                    _dispatcherTimer.Start();
                }
            }
        }

        private void Pause()
        {
            if (IsTimerMode)
            {
                _isRunning = false;
            }
            else
            {
                if (_stopwatch.IsRunning)
                    _stopwatch.Stop();
            }
        }

        private void Reset()
        {
            if (IsTimerMode)
            {
                _isRunning = false;
                _timerRemaining = TimeSpan.Zero;
                DisplayTime = "00:00:00";
            }
            else
            {
                _stopwatch.Reset();
                DisplayTime = "00:00:00";
            }

            _dispatcherTimer.Stop();
        }

        private void OnTimerTick(object? sender, EventArgs e)
        {
            if (IsTimerMode)
            {
                if (!_isRunning)
                    return;

                _timerRemaining -= TimeSpan.FromMilliseconds(100);

                if (_timerRemaining <= TimeSpan.Zero)
                {
                    _timerRemaining = TimeSpan.Zero;
                    _isRunning = false;
                    _dispatcherTimer.Stop();
                    DisplayTime = "00:00:00";

                    // TODO: здесь добавь воспроизведение звука/уведомления
                    return;
                }

                UpdateDisplayFromTimer();
            }
            else
            {
                if (_stopwatch.IsRunning)
                {
                    TimeSpan t = _stopwatch.Elapsed;
                    DisplayTime = $"{t.Hours:00}:{t.Minutes:00}:{t.Seconds:00}";
                }
            }
        }

        private void UpdateDisplayFromTimer()
        {
            DisplayTime = $"{_timerRemaining.Hours:00}:{_timerRemaining.Minutes:00}:{_timerRemaining.Seconds:00}";
        }

        private int ParseOrZero(string? value)
        {
            return int.TryParse(value, out int n) && n >= 0 ? n : 0;
        }
    }
}
