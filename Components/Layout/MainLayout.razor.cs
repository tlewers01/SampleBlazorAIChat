using Microsoft.AspNetCore.Components;

namespace SampleBlazorAIChat.Components.Layout;

public partial class MainLayout
{
    private bool _drawerOpen = true;

    private void ToggleDrawer()
    {
        _drawerOpen = !_drawerOpen;
    }

    private void StartNewConversation()
    {
        // TODO: Implement navigation to new conversation
        // Navigation.NavigateTo("/");
    }
}