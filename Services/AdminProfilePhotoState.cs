namespace LaboratoryManagementSystem.Web.Services;

public sealed class AdminProfilePhotoState
{
    public string? DataUrl { get; private set; }

    public event Action? Changed;

    public void Set(string? dataUrl)
    {
        DataUrl = string.IsNullOrWhiteSpace(dataUrl) ? null : dataUrl;
        Changed?.Invoke();
    }
}
