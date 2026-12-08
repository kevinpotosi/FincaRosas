namespace FincaRosas.Views;

public partial class ReporteRechazosPage : ContentPage
{
    public ReporteRechazosPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        var rechazados = await App.Db.GetRechazadosAsync();
        int total = await App.Db.ContarBonchesAsync();
        double porcentaje = total == 0 ? 0 : rechazados.Count * 100.0 / total;

        LblTotal.Text = $"Rechazados: {rechazados.Count} de {total} bonches ({porcentaje:0.0} %) · " +
                        $"{rechazados.Sum(b => b.Tallos)} tallos";

        LblPorCausa.Text = rechazados.Count == 0
            ? "Sin rechazos"
            : string.Join("\n", rechazados
                .GroupBy(b => b.CausaRechazo ?? "Sin causa")
                .OrderByDescending(g => g.Count())
                .Select(g => $"• {g.Key}: {g.Count()}"));

        LblPorVariedad.Text = rechazados.Count == 0
            ? "Sin rechazos"
            : string.Join("\n", rechazados
                .GroupBy(b => b.VariedadNombre)
                .OrderByDescending(g => g.Count())
                .Select(g => $"• {g.Key}: {g.Count()}"));

        ListaRechazos.ItemsSource = rechazados;
    }
}