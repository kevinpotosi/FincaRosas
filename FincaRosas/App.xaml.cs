using FincaRosas.Data;
using FincaRosas.Views;

namespace FincaRosas;

public partial class App : Application
{
    public static BaseDatos Db { get; } = new BaseDatos();

    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new NavigationPage(new CajasPage()));
    }
}