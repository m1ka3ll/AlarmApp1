using AlarmApp.Models;
using AlarmApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlarmApp.ViewModels;

public partial class AddAlarmViewModel : ObservableObject
{
    private readonly AlarmService _alarmService;

    [ObservableProperty]
    private string title = string.Empty;

    [ObservableProperty]
    private string description = string.Empty;

    // Свойство для биндинга с TimePicker (он работает с TimeSpan)
    [ObservableProperty]
    private TimeSpan timeSpan = DateTime.Now.AddHours(1).TimeOfDay;

    public AddAlarmViewModel(AlarmService alarmService)
    {
        _alarmService = alarmService;
    }

    [RelayCommand]
    private async Task SaveAlarm()
    {
        // Конвертация выбранного значения в TimeOnly
        var selectedTime = TimeOnly.FromTimeSpan(TimeSpan);

        var newAlarm = new Alarm
        {
            Title = Title,
            Description = Description,
            Time = selectedTime,
            IsEnabled = true,
            IsRepeating = false
        };

        await _alarmService.SaveAlarmAsync(newAlarm);
        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private async Task Cancel()
    {
        await Shell.Current.GoToAsync("..");
    }
}
