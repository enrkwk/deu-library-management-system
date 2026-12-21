using LibrarySupport.Core.Abstractions;
using LibrarySupport.Core.ViewModels.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace LibrarySupport.App.Services;

internal sealed class PageFactory(IServiceProvider services) : IPageFactory
{
    public TPage Create<TPage>() where TPage : PageViewModel => services.GetRequiredService<TPage>();
}
