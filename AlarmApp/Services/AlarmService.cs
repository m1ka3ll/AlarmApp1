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
            var activeAlarms = await _context.Alarms
                .Where(a => a.IsEnabled && a.Time.Hour == now.Hour && a.Time.Minute == now.Minute)
                .ToListAsync();

            foreach (var alarm in activeAlarms)
            {
                await PlayAlarmSoundAsync();

                if (!alarm.IsRepeating)
                {
                    alarm.IsEnabled = false;
                    await _context.SaveChangesAsync();
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Alarm check error: {ex.Message}");
        }
    }

    private async Task PlayAlarmSoundAsync()
    {
        try
        {
            var stream = await FileSystem.OpenAppPackageFileAsync("alarm.mp3");
            var player = _audioManager.CreatePlayer(stream);
            player.Volume = 1.0f;
            // ✅ Looping заменяем на повтор через Task.Delay
            _ = Task.Run(async () =>
            {
                while (true)
                {
                    player.Play();
                    await Task.Delay(2000); // Повтор каждые 2 секунды
                }
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Sound error: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _timer?.Stop();
        _timer?.Dispose();
        _context.Dispose();
    }
}
