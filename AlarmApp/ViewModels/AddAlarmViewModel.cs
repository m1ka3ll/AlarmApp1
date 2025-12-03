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

    [ObservableProperty]
    private TimeOnly time = TimeOnly.FromDateTime(DateTime.Now.AddHours(1));

    public AddAlarmViewModel(AlarmService alarmService)
    {
        _alarmService = alarmService;
    }

    [RelayCommand]
    private async Task SaveAlarm()
    {
        var newAlarm = new Alarm
        {
            Title = Title,
            Description = Description,
            Time = Time,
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
