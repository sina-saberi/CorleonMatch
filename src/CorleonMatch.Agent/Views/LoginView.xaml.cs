using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using CorleonMatch.Agent.ViewModels;
using CorleonMatch.Agent.Localization;

namespace CorleonMatch.Agent.Views;

public partial class LoginView : UserControl
{
    private bool _passwordVisible;

    public LoginView()
    {
        InitializeComponent();
        Loaded += (_, _) => StartSpinner();
        Unloaded += (_, _) => LoginSpinnerRotation.BeginAnimation(RotateTransform.AngleProperty, null);
        var version = typeof(LoginView).Assembly.GetName().Version;
        VersionLabel.Text = version is null ? "CorleonMatch" : $"v{version.ToString(3)}";
    }

    private void PasswordInput_PasswordChanged(object sender, RoutedEventArgs e) => UpdatePlaceholder();

    private void VisiblePasswordInput_TextChanged(object sender, TextChangedEventArgs e) => UpdatePlaceholder();

    private void UpdatePlaceholder()
    {
        if (PasswordPlaceholder is null || PasswordInput is null || VisiblePasswordInput is null) return;
        var empty = _passwordVisible ? VisiblePasswordInput.Text.Length == 0 : PasswordInput.SecurePassword.Length == 0;
        PasswordPlaceholder.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
    }

    private void PasswordVisibility_Click(object sender, RoutedEventArgs e)
    {
        if (!_passwordVisible)
        {
            _passwordVisible = true;
            VisiblePasswordInput.Text = PasswordInput.Password;
            PasswordInput.Clear();
            PasswordInput.Visibility = Visibility.Collapsed;
            VisiblePasswordInput.Visibility = Visibility.Visible;
            VisiblePasswordInput.Focus();
            VisiblePasswordInput.CaretIndex = VisiblePasswordInput.Text.Length;
        }
        else
        {
            _passwordVisible = false;
            PasswordInput.Password = VisiblePasswordInput.Text;
            VisiblePasswordInput.Clear();
            VisiblePasswordInput.Visibility = Visibility.Collapsed;
            PasswordInput.Visibility = Visibility.Visible;
            PasswordInput.Focus();
        }

        UpdateVisibilityButton();
        UpdatePlaceholder();
    }

    private void UpdateVisibilityButton()
    {
        var label = AgentLocalization.Instance.Translate(_passwordVisible ? "Hide password" : "Show password");
        PasswordVisibilityIcon.Text = _passwordVisible ? "\uED1A" : "\uE890";
        PasswordVisibilityButton.ToolTip = label;
        AutomationProperties.SetName(PasswordVisibilityButton, label);
    }

    private void StartSpinner() => LoginSpinnerRotation.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation
    {
        From = 0, To = 360,
        Duration = new Duration(TimeSpan.FromMilliseconds(850)),
        RepeatBehavior = RepeatBehavior.Forever
    });

    private async void SignIn_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not LoginViewModel vm || vm.IsBusy) return;
        var password = _passwordVisible ? VisiblePasswordInput.Text : PasswordInput.Password;
        _passwordVisible = false;
        PasswordInput.Password = password;
        VisiblePasswordInput.Clear();
        VisiblePasswordInput.Visibility = Visibility.Collapsed;
        PasswordInput.Visibility = Visibility.Visible;
        UpdateVisibilityButton();
        UpdatePlaceholder();
        // The spinner is animated while the view is loaded; visibility is bound to IsBusy.
        try
        {
            if (await vm.SignInAsync(password)) PasswordInput.Clear();
        }
        finally
        {
            password = "";
        }
    }
}
