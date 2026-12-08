using System.Net.Http;
using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent.ViewModels;

public sealed class LoginViewModel(AuthenticationClient authentication, Action<string> signedIn, Action showPreview, AgentLog log) : ViewModelBase
{
    private string _userName = "";
    private string _error = "";
    private bool _isBusy;

    public string UserName { get => _userName; set => SetProperty(ref _userName, value); }
    public string Error { get => _error; private set => SetProperty(ref _error, value); }
    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }

    // Temporary UI-only navigation. Does not create an authenticated session.
    public void OpenPreview() => showPreview();

    public async Task SignInAsync(string password)
    {
        if (IsBusy) return;
        Error = "";
        if (string.IsNullOrWhiteSpace(UserName) || string.IsNullOrEmpty(password))
        {
            Error = "Enter your username and password.";
            return;
        }
        log.Info("Backend sign-in requested.");
        IsBusy = true;
        try { signedIn(await authentication.SignInAsync(UserName.Trim(), password)); }
        catch (InvalidOperationException ex) { Error = ex.Message; log.Warning("Backend sign-in rejected."); }
        catch (HttpRequestException) { log.Warning("Backend connection unavailable."); Error = "Cannot complete sign-in. Check the server connection."; }
        catch (OperationCanceledException) { log.Warning("Backend sign-in timed out."); Error = "The server took too long to respond."; }
        catch (System.Text.Json.JsonException) { log.Error("Unexpected backend sign-in response."); Error = "Unexpected response from the server."; }
        finally { IsBusy = false; }
    }
}
