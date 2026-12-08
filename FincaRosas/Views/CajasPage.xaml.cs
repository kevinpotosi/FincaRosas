using FincaRosas.Models;

namespace FincaRosas.Views;

public partial class CajasPage : ContentPage
{
    public CajasPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        ListaCajas.ItemsSource = await App.Db.GetCajasAsync();
    }

    private async void OnNuevaCajaClicked(object sender, EventArgs e)
    {
        string? cliente = await DisplayPromptAsync("Nueva caja", "Cliente:", "Siguiente", "Cancelar");
        if (string.IsNullOrWhiteSpace(cliente)) return;

        string tipo = await DisplayActionSheet("Tipo de caja", "Cancelar", null,
            "QB (máx. 4 bonches)", "HB (máx. 8 bonches)");
        if (tipo == null || tipo == "Cancelar") return;

        string? codigo = await DisplayPromptAsync("Nueva caja", "Código de etiqueta:", "Crear", "Cancelar",
            initialValue: $"CJ-{DateTime.Now:yyMMddHHmmss}");
        if (string.IsNullOrWhiteSpace(codigo)) return;

        var caja = new Caja
        {
            Cliente = cliente.Trim(),
            TipoCaja = tipo.StartsWith("HB") ? "HB" : "QB",
            CodigoEtiqueta = codigo.Trim()
        };

        string? error = await App.Db.CrearCajaAsync(caja);
        if (error != null)
        {
            await DisplayAlert("Error", error, "OK");
            return;
        }

        await Navigation.PushAsync(new CajaDetallePage(caja.Id));
    }

    private async void OnCajaSeleccionada(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Caja caja) return;
        ListaCajas.SelectedItem = null;
        await Navigation.PushAsync(new CajaDetallePage(caja.Id));
    }

    private async void OnReporteClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new ReporteRechazosPage());
    }
}