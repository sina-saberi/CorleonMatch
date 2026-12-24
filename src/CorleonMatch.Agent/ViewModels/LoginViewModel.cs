using System.Net.Http;
using CorleonMatch.Agent.Authentication;
using CorleonMatch.Agent.Diagnostics;

namespace CorleonMatch.Agent.ViewModels;

public sealed class LoginViewModel(AuthenticationClient authentication, Action<AgentUser> signedIn, AgentLog log) : ViewModelBase
{
    private string _userName = "";
    private string _error = "";
    private bool _isBusy;

    public string UserName { get => _userName; set => SetProperty(ref _userName, value); }
    public string Error { get => _error; private set => SetProperty(ref _error, value); }
    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }

    private bool _isRestoring;
    public bool IsRestoring { get => _isRestoring; private set => SetProperty(ref _isRestoring, value); }

    public void SetRestoring(bool restoring)
    {
        IsRestoring = restoring;
        IsBusy = restoring;
    }

    public void ShowSessionMessage(string message) => Error = message;

    public async Task<bool> SignInAsync(string password)
    {
        if (IsBusy) return false;
        Error = "";
        if (string.IsNullOrWhiteSpace(UserName) || string.IsNullOrEmpty(password))
        {
            Error = "Enter your username and password.";
            return false;
        }
        log.Info("Backend sign-in requested.");
        IsBusy = true;
        try { signedIn(await authentication.SignInAsync(UserName.Trim(), password)); return true; }
        catch (InvalidOperationException ex) { Error = ex.Message; log.Warning("Backend sign-in rejected."); }
        catch (HttpRequestException) { log.Warning("Backend connection unavailable."); Error = "Cannot complete sign-in. Check the server connection."; }
        catch (OperationCanceledException) { log.Warning("Backend sign-in timed out."); Error = "The server took too long to respond."; }
        catch (System.Text.Json.JsonException) { log.Error("Unexpected backend sign-in response."); Error = "Unexpected response from the server."; }
        finally { IsBusy = false; }
        return false;
    }
}
