using HabitTracker.Mobile.Services;

namespace HabitTracker.Mobile;

public partial class AddHabitPage : ContentPage
{
    private readonly ApiHabitService _apiService; // nomainīts uz ApiHabitService

    public AddHabitPage()
    {
        InitializeComponent();
        _apiService = new ApiHabitService();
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

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        var button = sender as Button;
        if (button != null)
        {
            if (!button.IsEnabled) return;
            button.IsEnabled = false;
        }

        ErrorLabel.IsVisible = false; //paslepj kludas pazinojumu pec katra meginajuma

        try
        {
            var newHabit = new HabitTracker.Domain.Habit // jauna ieraduma izveide
            {
                ID = Guid.NewGuid(),
                UserID = "user1",
                Name = NameEntry.Text ?? "",
                Description = DescriptionEntry.Text ?? "",
                Schedule = BuildScheduleValue(),
                CreatedAt = DateTime.Now,
                IsArchived = false
            };

            // ja viss katriba tad pievieno
            bool success = await _apiService.AddHabitAsync(newHabit);

            if (success)
            {
                await Navigation.PopModalAsync();
            }
            else
            {
                ErrorLabel.Text = "Neizdevās sazināties ar API serveri.";
                ErrorLabel.IsVisible = true;
            }
        }
        catch (Exception ex) // ja kluda ir nokerta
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