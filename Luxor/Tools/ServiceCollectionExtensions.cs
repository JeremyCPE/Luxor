using System;
using Luxor.Controller;
using Luxor.Services;
using Luxor.Settings;
using Luxor.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Luxor.Tools;

public static class ServiceCollectionExtensions
{
    public static void AddCommonServices(this IServiceCollection collection)
    {
        collection.AddSingleton(TimeProvider.System);
        collection.AddSingleton<IDisplayController, WindowsDisplayController>();
        collection.AddSingleton<IStartupServices>(_ => new StartupServices());
        collection.AddSingleton(_ => new UserSettingsServices(UserSettingsServices.DefaultPath));
        collection.AddSingleton<ILuxorServices, LuxorServices>();
        collection.AddSingleton(provider => new MainViewModel(
            provider.GetRequiredService<ILuxorServices>(),
            provider.GetRequiredService<IStartupServices>()));
    }
}
