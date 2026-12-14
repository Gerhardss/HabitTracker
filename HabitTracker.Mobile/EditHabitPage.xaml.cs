using HabitTracker.Mobile.Services;

namespace HabitTracker.Mobile;

public partial class EditHabitPage : ContentPage
{
    private readonly ApiHabitService _apiService; // Nomainīts uz ApiHabitService
    private readonly HabitTracker.Domain.Habit _currentHabit;

    public EditHabitPage(HabitTracker.Domain.Habit habit)
    {
        InitializeComponent(); // padod ieradumu
        _apiService = new ApiHabitService();
        _currentHabit = habit;

        NameEntry.Text = _currentHabit.Name; // info par ieradumu
        DescriptionEntry.Text = _currentHabit.Description;

        if (!string.IsNullOrEmpty(_currentHabit.Schedule) && _currentHabit.Schedule.StartsWith("Manuāla izvēle"))
        {
            SchedulePicker.SelectedItem = "Manuāla izvēle";
            DaysContainer.IsVisible = true;

            var parts = _currentHabit.Schedule.Split(':');
            if (parts.Length > 1)
            {
                var selectedDays = parts[1].Split(',').Select(d => d.Trim()).ToHashSet();
                MonCheckBox.IsChecked = selectedDays.Contains("P");
                TueCheckBox.IsChecked = selectedDays.Contains("O");
                WedCheckBox.IsChecked = selectedDays.Contains("T");
                ThuCheckBox.IsChecked = selectedDays.Contains("C");
                FriCheckBox.IsChecked = selectedDays.Contains("Pk");
                SatCheckBox.IsChecked = selectedDays.Contains("S");
                SunCheckBox.IsChecked = selectedDays.Contains("Sv");
            }
        }
        else
        {
            SchedulePicker.SelectedItem = _currentHabit.Schedule;
        }

        DateLabel.Text = $"Izveidots: {_currentHabit.CreatedAt.ToString("dd.MM.yyyy")}";
        int completionCount = _currentHabit.Record != null ? _currentHabit.Record.Count : 0;
        StatsLabel.Text = $"Kopa izpildits: {completionCount} reizes";

        LoadHistoryTable();
    }

    private void OnScheduleChanged(object sender, EventArgs e)
    {
        DaysContainer.IsVisible = SchedulePicker.SelectedItem?.ToString() == "Manuāla izvēle";
    }

    private string BuildScheduleValue()
    {
        string selected = SchedulePicker.SelectedItem?.ToString() ?? "Katru dienu";
        if (selected != "Manuāla izvēle")
            return selected;

        var days = new List<string>();
        if (MonCheckBox.IsChecked) days.Add("P");
        if (TueCheckBox.IsChecked) days.Add("O");
        if (WedCheckBox.IsChecked) days.Add("T");
        if (ThuCheckBox.IsChecked) days.Add("C");
        if (FriCheckBox.IsChecked) days.Add("Pk");
        if (SatCheckBox.IsChecked) days.Add("S");
        if (SunCheckBox.IsChecked) days.Add("Sv");

        if (days.Count == 0)
            throw new ArgumentException("Izvēlies vismaz vienu dienu!");

        return $"Manuāla izvēle: {string.Join(", ", days)}";
    }

    private void LoadHistoryTable()
    {
        if (_currentHabit.Record == null || _currentHabit.Record.Count == 0)
        {
            EmptyHistoryLabel.IsVisible = true;
            BindableLayout.SetItemsSource(HistoryRowsContainer, null);
            return;
        }

        EmptyHistoryLabel.IsVisible = false;

        var rows = _currentHabit.Record
            .OrderByDescending(r => r.CompletionDate)
            .Select((r, index) => new
            {
                Number = (_currentHabit.Record.Count - index).ToString(),
                DateText = r.CompletionDate.ToString("dd.MM.yyyy"),
                StatusText = "Izpildīts"
            })
            .ToList();

        BindableLayout.SetItemsSource(HistoryRowsContainer, rows);
    }

    private async void OnSaveClicked(object sender, EventArgs e) // datu mainisana
    {
        var button = sender as Button;
        if (button != null)
        {
            if (!button.IsEnabled) return;
            button.IsEnabled = false;
        }

        ErrorLabel.IsVisible = false;
        try
        {
            // Atjaunojam datus objektā tieši no ievades laukiem
            _currentHabit.Name = NameEntry.Text ?? "";
            _currentHabit.Description = DescriptionEntry.Text ?? "";
            _currentHabit.Schedule = BuildScheduleValue();

            // Sūtām atjaunināto ieradumu uz serveri
            bool success = await _apiService.UpdateHabitAsync(_currentHabit);

            if (success)
            {
                await Navigation.PopModalAsync();
            }
            else
            {
                ErrorLabel.Text = "Neizdevās saglabāt izmaiņas serverī.";
                ErrorLabel.IsVisible = true;
            }
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;
        }
        finally
        {
            if (button != null)
            {
                button.IsEnabled = true;
            }
        }
    }

    private async void OnArchiveClicked(object sender, EventArgs e)  // arhivesana
    {
        var button = sender as Button;
        if (button != null)
        {
            if (!button.IsEnabled) return;
            button.IsEnabled = false;
        }

        try
        {
            var confirm = await DisplayAlert("Uzmanibu", "Vai velies arhivet so ieradumu?", "Ja", "Ne");
            if (confirm)
            {
                // Sūtām arhivēšanas pieprasījumu uz API, izmantojot ID
                bool success = await _apiService.ArchiveHabitAsync(_currentHabit.ID);

                if (success)
                {
                    await Navigation.PopModalAsync();
                }
                else
                {
                    await DisplayAlert("Kļūda", "Neizdevās arhivēt ieradumu serverī.", "Labi");
                }
            }
        }
        finally
        {
            if (button != null)
            {
                button.IsEnabled = true;
            }
        }
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        var button = sender as Button;
        if (button != null)
        {
            if (!button.IsEnabled) return;
            button.IsEnabled = false;
        }

        try
        {
            await Navigation.PopModalAsync();
        }
        finally
        {
            if (button != null)
            {
                button.IsEnabled = true;
            }
        }
    }
}