// mi izmantoju gemini, pie koda fragmentiem ir pielikts, ja tas ir mi generets
// uzspiezot uz balta fona var atvert redigesanas un informacijas apskates sadalu
using HabitTracker.Mobile.Services;

namespace HabitTracker.Mobile
{
    public partial class MainPage : ContentPage
    {
        private readonly ApiHabitService _habitService; // nomainits uz ApiHabitService
        private bool _isNavigating;

        public MainPage()
        {
            InitializeComponent();
            _habitService = new ApiHabitService();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            _isNavigating = false;
            await LoadHabitsAsync();
        }

        private async Task LoadHabitsAsync()
        {
            int pendingBefore = _habitService.PendingActionsCount; // skaits cik izmainas offline rezima
            var allHabits = await _habitService.GetHabitsAsync();

            var habits = allHabits.Where(h => !h.IsArchived).ToList(); // ielade nearhivetus ieradumus
            HabitsList.ItemsSource = null;
            HabitsList.ItemsSource = habits;

            int completedToday = habits.Count(h => h.IsCompleted);
            TodayProgressLabel.Text = $"Izpildīts šodien: {completedToday} no {habits.Count}";

            if (_habitService.IsOffline)
            {
                ConnectionStatusBorder.BackgroundColor = Color.FromArgb("#FEF3C7");
                ConnectionStatusBorder.Stroke = Color.FromArgb("#F59E0B");
                ConnectionStatusLabel.TextColor = Color.FromArgb("#B45309");
                ConnectionStatusLabel.Text = _habitService.PendingActionsCount > 0
                    ? $"Offline režīms (Gaida sinhronizāciju: {_habitService.PendingActionsCount})"
                    : "Offline režīms";
            }
            else
            {
                ConnectionStatusBorder.BackgroundColor = Color.FromArgb("#DBEAFE");
                ConnectionStatusBorder.Stroke = Color.FromArgb("#93C5FD");
                ConnectionStatusLabel.TextColor = Color.FromArgb("#1D4ED8");
                ConnectionStatusLabel.Text = pendingBefore > 0
                    ? $"Online režīms (Sinhronizētas {pendingBefore} izmaiņas!)"
                    : "Online režīms";
            }
        }

        private async void OnRefreshClicked(object sender, EventArgs e)
        {
            RefreshButton.IsEnabled = false;
            RefreshButton.Text = "Ielādē";

            try
            {
                await LoadHabitsAsync();
            }
            finally
            {
                RefreshButton.Text = "↻ Atjaunot";
                RefreshButton.IsEnabled = true;
            }

            if (_habitService.IsOffline)
            {
                await DisplayAlert("Nav savienojuma", "API serveris nav sasniedzams. Dati tiek rādīti no bezsaistes kešatmiņas.", "Labi");
            }
        }

        private async void OnRefreshing(object sender, EventArgs e)
        {
            try
            {
                await LoadHabitsAsync();
            }
            finally
            {
                HabitsRefreshView.IsRefreshing = false;
            }

            if (_habitService.IsOffline)
            {
                await DisplayAlert("Nav savienojuma", "API serveris nav sasniedzams. Dati tiek rādīti no bezsaistes kešatmiņas.", "Labi");
            }
        }

        private async void OnCompleteButtonClicked(object sender, EventArgs e)
        {
            var button = sender as Button;
            if (button != null)
            {
                if (!button.IsEnabled) return;
                button.IsEnabled = false;
            }

            var habit = button?.CommandParameter as HabitTracker.Domain.Habit;

            try
            {
                if (habit != null)
                {
                    // izveido sarakstu ja tukss
                    if (habit.Record == null)
                    {
                        habit.Record = new List<HabitTracker.Domain.HabitRecord>();
                    }

                    if (!habit.IsCompletedToday()) //parbauda vai nav izpildits sodien
                    {
                        // (Lokālā datuma pievienošana vairs nav jāraksta, jo API to izdara savā galā)
                        bool success = await _habitService.CompleteHabitAsync(habit.ID);

                        if (success)
                        {
                            // saglaba (vairs nav jāsaglabā failā, tāpēc izsaucam tikai OnAppearing)

                            // no 48 lidz 60 rindinai ir gemini kods
                            // man bija await DisplayAlert bet visu laiku meta error
                            await LoadHabitsAsync();

                            await Application.Current.MainPage.DisplayAlert("Gatavs!", "Ieradums veiksmIgi atzīmēts kā izpildīts.", "Labi");
                        }
                    }
                    else
                    {
                        await Application.Current.MainPage.DisplayAlert("Pazinojums", "Ieradums sodien jau ir izpildits", "Labi");
                    }
                }
            }
            finally
            {
                if (button != null && (habit == null || !habit.IsCompletedToday()))
                {
                    button.IsEnabled = true;
                }
            }
        }

        private async void OnAddNewClicked(object sender, EventArgs e) //jauna ieraduma pievienosana
        {
            if (_isNavigating) return;
            _isNavigating = true;

            try
            {
                await Navigation.PushModalAsync(new AddHabitPage());
            }
            finally
            {
                _isNavigating = false;
            }
        }

        private async void OnHabitSelected(object sender, SelectionChangedEventArgs e) // ieraduma apskate un redigesana
        {
            if (e.CurrentSelection.FirstOrDefault() is HabitTracker.Domain.Habit selectedHabit)
            {
                HabitsList.SelectedItem = null;

                if (_isNavigating) return;
                _isNavigating = true;

                try
                {
                    await Navigation.PushModalAsync(new EditHabitPage(selectedHabit));
                }
                finally
                {
                    _isNavigating = false;
                }
            }
        }

        private async void OnHabitTapped(object sender, TappedEventArgs e)
        { // gemini ieteica so izmantot, jo uz android nevareja atvert ieraduma apskati un redigesanas logu
            if (_isNavigating) return;

            var element = sender as VisualElement;

            if (element?.BindingContext is HabitTracker.Domain.Habit selectedHabit)
            {
                _isNavigating = true;

                try
                {
                    await Navigation.PushModalAsync(new EditHabitPage(selectedHabit));
                }
                finally
                {
                    _isNavigating = false;
                }
            }
        }
    }
}