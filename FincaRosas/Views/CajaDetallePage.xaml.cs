using FincaRosas.Data;
using FincaRosas.Models;

namespace FincaRosas.Views;

public partial class CajaDetallePage : ContentPage
{
    private readonly int _cajaId;
    private Caja? _caja;

    public CajaDetallePage(int cajaId)
    {
        InitializeComponent();
        _cajaId = cajaId;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        _caja = await App.Db.GetCajaAsync(_cajaId);
        if (_caja == null)
        {
            await Navigation.PopAsync();
            return;
        }

        var bonches = await App.Db.GetBonchesAsync(_cajaId);
        var r = Reglas.Resumir(bonches);

        LblCodigo.Text = _caja.CodigoEtiqueta;
        LblCliente.Text = $"Cliente: {_caja.Cliente} · Tipo: {_caja.TipoCaja} (máx. {_caja.CapacidadMaxima})";

        LblEstado.Text = _caja.EstaCerrada
            ? $"Estado: Cerrada ({_caja.FechaCierre:dd/MM/yyyy HH:mm})"
            : "Estado: Armando";
        LblEstado.TextColor = _caja.EstaCerrada ? Colors.Red : Colors.Green;

        LblReapertura.IsVisible = !string.IsNullOrEmpty(_caja.MotivoReapertura);
        LblReapertura.Text = $"Última reapertura ({_caja.FechaReapertura:dd/MM/yyyy HH:mm}): {_caja.MotivoReapertura}";

        LblBonches.Text = $"{r.Bonches}/{_caja.CapacidadMaxima}";
        LblTallos.Text = r.Tallos.ToString();
        LblVariedades.Text = r.Variedades.Count.ToString();
        LblVariedadesNombres.Text = r.Variedades.Count == 0 ? "Sin variedades" : string.Join(", ", r.Variedades);
        LblRechazados.Text = $"Bonches rechazados (no cuentan): {r.Rechazados}";

        ListaBonches.ItemsSource = bonches;

        BtnAgregar.IsEnabled = !_caja.EstaCerrada;
        BtnCerrar.Text = _caja.EstaCerrada ? "Reabrir caja" : "Cerrar caja";
    }

    private async void OnAgregarClicked(object sender, EventArgs e)
    {
        if (_caja == null) return;
        if (_caja.EstaCerrada)
        {
            await DisplayAlert("Caja cerrada", "Reabra la caja indicando el motivo para poder editarla.", "OK");
            return;
        }
        await Navigation.PushAsync(new BoncheFormPage(_cajaId, null));
    }

    private async void OnBoncheSeleccionado(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Bonche bonche) return;
        ListaBonches.SelectedItem = null;

        if (_caja == null) return;
        if (_caja.EstaCerrada)
        {
            await DisplayAlert("Caja cerrada", "Reabra la caja indicando el motivo para poder editarla.", "OK");
            return;
        }
        await Navigation.PushAsync(new BoncheFormPage(_cajaId, bonche.Id));
    }

    private async void OnCerrarReabrirClicked(object sender, EventArgs e)
    {
        if (_caja == null) return;
        string? error;

        if (_caja.EstaCerrada)
        {
            string? motivo = await DisplayPromptAsync("Reabrir caja",
                "Motivo de la reapertura (obligatorio):", "Reabrir", "Cancelar");
            if (motivo == null) return; // canceló
            error = await App.Db.ReabrirCajaAsync(_caja, motivo);
        }
        else
        {
            bool confirmar = await DisplayAlert("Cerrar caja",
                "¿Desea cerrar la caja? Ya no podrá editarse.", "Sí, cerrar", "No");
            if (!confirmar) return;
            error = await App.Db.CerrarCajaAsync(_caja);
        }

        if (error != null)
            await DisplayAlert("No permitido", error, "OK");

        await CargarAsync();
    }
}