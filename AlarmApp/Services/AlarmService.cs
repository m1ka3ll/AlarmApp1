using AlarmApp.Data;
using AlarmApp.Models;
using Microsoft.EntityFrameworkCore;
using Plugin.Maui.Audio;
using System.Timers; // ✅ Явно указываем System.Timers.Timer

namespace AlarmApp.Services;

public class AlarmService : IDisposable // ✅ Реализуем IDisposable
{
    private readonly AlarmDbContext _context;
    private readonly IAudioManager _audioManager;
    private System.Timers.Timer? _timer; // ✅ Полное имя класса
    private IAudioPlayer? _currentPlayer;


    public AlarmService(AlarmDbContext context, IAudioManager audioManager)
    {
        _context = context;
        _audioManager = audioManager;
        _context.Database.EnsureCreated();
        StartTimer();
    }

    public async Task<List<Alarm>> GetAlarmsAsync()
    {
        return await _context.Alarms.AsNoTracking().ToListAsync();
    }

    public async Task SaveAlarmAsync(Alarm alarm)
    {
        // Если новый – просто добавляем
        if (alarm.Id == 0)
        {
            _context.Alarms.Add(alarm);
        }
        else
        {
            // Для существующего – загружаем из БД и копируем поля
            var existing = await _context.Alarms.FirstOrDefaultAsync(a => a.Id == alarm.Id);
            if (existing != null)
            {
                existing.Title = alarm.Title;
                existing.Description = alarm.Description;
                existing.Time = alarm.Time;
                existing.IsEnabled = alarm.IsEnabled;
                existing.IsRepeating = alarm.IsRepeating;
            }
            else
            {
                // На всякий случай – если объект не отслеживается
                _context.Alarms.Attach(alarm);
                _context.Entry(alarm).State = EntityState.Modified;
            }
        }

        await _context.SaveChangesAsync();
    }


    public async Task DeleteAlarmAsync(int alarmId)
    {
        var alarm = await _context.Alarms.FindAsync(alarmId);
        if (alarm != null)
        {
            _context.Alarms.Remove(alarm);
            await _context.SaveChangesAsync();
        }
    }

    private void StartTimer()
    {
        _timer = new System.Timers.Timer(60000); // ✅ Каждую минуту
        _timer.Elapsed += async (sender, e) => await CheckAlarmsAsync();
        _timer.AutoReset = true;
        _timer.Start();
    }

    private async Task CheckAlarmsAsync()
    {
        try
        {
            var now = TimeOnly.FromDateTime(DateTime.Now);
            System.Diagnostics.Debug.WriteLine($"[CHECK] Now = {now}");

            // Берём все включённые будильники
            var activeAlarms = await _context.Alarms
                .Where(a => a.IsEnabled)
                .ToListAsync();

            // Лог для отладки
            foreach (var alarm in activeAlarms)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[ALARM] Id={alarm.Id}, Time={alarm.Time}, Enabled={alarm.IsEnabled}");
            }

            // Фильтруем те, которые должны сработать в эту минуту
            var alarmsToFire = activeAlarms
                .Where(a => a.Time.Hour == now.Hour && a.Time.Minute == now.Minute)
                .ToList();

            foreach (var alarm in alarmsToFire)
            {
                await Application.Current.Windows[0].Page.DisplayAlert(
                    "Проверка", $"Нашёл будильник {alarm.Title} {alarm.Time:HH\\:mm}", "OK");

                await PlayAlarmSoundAsync(alarm);
            }

            foreach (var alarm in alarmsToFire)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[FIRE] Id={alarm.Id}, Time={alarm.Time}");

                // Звук + окно с кнопкой "Выключить" и отключение внутри PlayAlarmSoundAsync
                await PlayAlarmSoundAsync(alarm);
            }

            // Если внутри PlayAlarmSoundAsync менялись IsEnabled, сохраняем изменения
            if (alarmsToFire.Any())
            {
                await _context.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Alarm check error: {ex}");
        }
    }



    private async Task PlayAlarmSoundAsync(Alarm alarm)
    {
        try
        {
            // если уже что‑то играет – сначала останавливаем
            if (_currentPlayer != null)
            {
                _currentPlayer.Stop();
                _currentPlayer.Dispose();
                _currentPlayer = null;
            }

            var stream = await FileSystem.OpenAppPackageFileAsync("alarm.mp3");
            _currentPlayer = _audioManager.CreatePlayer(stream);
            _currentPlayer.Volume = 1.0f;
            _currentPlayer.Loop = true;      // пусть крутится, пока не выключим
            _currentPlayer.Play();

            // показываем окно прямо поверх текущей страницы
            var page = Application.Current?.MainPage;
            if (page != null)
            {
                string title = "Будильник";
                string message = $"Сработал будильник: {alarm.Title}\nВремя: {alarm.Time:HH\\:mm}";
                string stop = "Выключить";

                // Alert с одной кнопкой – пока пользователь не нажмёт, окно висит
                await page.DisplayAlert(title, message, stop);

                // после нажатия – выключаем звук и (если нужно) помечаем будильник как отключённый
                _currentPlayer.Stop();
                _currentPlayer.Dispose();
                _currentPlayer = null;

                if (!alarm.IsRepeating)
                {
                    alarm.IsEnabled = false;
                    await _context.SaveChangesAsync();
                }
            }
            else
            {
                // запасной вариант – если по какой‑то причине MainPage недоступен
                await Task.Delay(10000);
                _currentPlayer.Stop();
                _currentPlayer.Dispose();
                _currentPlayer = null;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Sound/alert error: {ex}");
            if (_currentPlayer != null)
            {
                _currentPlayer.Stop();
                _currentPlayer.Dispose();
                _currentPlayer = null;
            }
        }
    }


    public void Dispose()
    {
        _timer?.Stop();
        _timer?.Dispose();
        _context.Dispose();
    }
}
