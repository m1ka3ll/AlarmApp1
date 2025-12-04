using AlarmApp.Models;
using AlarmApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace AlarmApp.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly AlarmService _alarmService;

    [ObservableProperty]
    private ObservableCollection<Alarm> alarms = new();

    public MainViewModel(AlarmService alarmService)
    {
        _alarmService = alarmService;
        LoadAlarmsCommand.Execute(null);
    }

    // Загрузка списка будильников
    [RelayCommand]
    private async Task LoadAlarms()
    {
        var alarmList = await _alarmService.GetAlarmsAsync();

        // Меняем СУЩЕСТВУЮЩУЮ коллекцию, не создаём новую
        Alarms.Clear();
        foreach (var alarm in alarmList)
            Alarms.Add(alarm);
    }

    // Удаление будильника
    [RelayCommand]
    private async Task DeleteAlarm(Alarm alarm)
    {
        if (alarm is null)
            return;

        // Сначала удаляем из коллекции (это безопасно для CollectionView)
        var existing = Alarms.FirstOrDefault(a => a.Id == alarm.Id);
        if (existing != null)
            Alarms.Remove(existing);

        // Потом удаляем в БД
        await _alarmService.DeleteAlarmAsync(alarm.Id);
        // Дополнительной полной перезагрузки списка не делаем
    }

    // Включение/выключение будильника по галочке
    [RelayCommand]
    private async Task ToggleAlarm(Alarm alarm)
    {
        if (alarm is null)
            return;

        // Просто меняем флаг в объекте, не трогая коллекцию и порядок элементов
        alarm.IsEnabled = !alarm.IsEnabled;

        // Сохраняем изменения
        await _alarmService.SaveAlarmAsync(alarm);

        // Никакого LoadAlarms() здесь — иначе как раз и ловим несоответствие индексов
    }

    [RelayCommand]
    private async Task AddAlarm()
    {
        await Shell.Current.GoToAsync("//addalarmpage");
    }
}
