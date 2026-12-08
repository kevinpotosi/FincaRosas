using FincaRosas.Data;
using FincaRosas.Models;

namespace FincaRosas.Views;

public partial class BoncheFormPage : ContentPage
{
    private static readonly List<string> Causas = new()
    {
        "Botrytis",
        "Tallo torcido",
        "Cabeza pequeña",
        "Daño mecánico",
        "Plaga (trips / ácaros)",
        "Punto de corte incorrecto",
        "Longitud irregular",
        "Otra"
    };

    private readonly int _cajaId;
    private readonly int? _boncheId;
    private Bonche _bonche = new();
    private List<Variedad> _variedades = new();
    private bool _cargado;

    public BoncheFormPage(int cajaId, int? boncheId)
    {
        InitializeComponent();
        _cajaId = cajaId;
        _boncheId = boncheId;

        PkCausa.ItemsSource = Causas;
        Title = boncheId == null ? "Nuevo bonche" : "Editar bonche";
        BtnEliminar.IsVisible = boncheId != null;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_cargado) return;
        _cargado = true;

        _variedades = await App.Db.GetVariedadesAsync();
        PkVariedad.ItemsSource = _variedades;

        if (_boncheId != null)
        {
            var b = await App.Db.GetBoncheAsync(_boncheId.Value);
            if (b != null)
            {
                _bonche = b;
                PkVariedad.SelectedItem = _variedades.FirstOrDefault(v => v.Id == b.VariedadId);
                TxtBloque.Text = b.Bloque;
                TxtCosechador.Text = b.Cosechador;
                TxtLongitud.Text = b.LongitudCm.ToString();
                ChkRechazado.IsChecked = b.Rechazado;
                PkCausa.SelectedItem = b.CausaRechazo;
            }
        }

        ActualizarCalculos();
    }

    private void OnVariedadCambiada(object sender, EventArgs e) => ActualizarCalculos();

    private void OnLongitudCambiada(object sender, TextChangedEventArgs e) => ActualizarCalculos();

    private void OnRechazadoCambiado(object sender, CheckedChangedEventArgs e) => ActualizarCalculos();

    // Muestra en vivo el rango, los tallos calculados y la validación de longitud
    private void ActualizarCalculos()
    {
        var v = PkVariedad.SelectedItem as Variedad;
        LblRango.Text = v == null
            ? "Seleccione una variedad para ver el rango permitido"
            : $"Rango permitido: {v.LongitudMinCm} - {v.LongitudMaxCm} cm";

        if (int.TryParse(TxtLongitud.Text, out int longitud) && longitud > 0)
        {
            LblTallos.Text = $"Tallos: {Reglas.CalcularTallos(longitud)}";

            bool fueraDeRango = v != null && !Reglas.LongitudValida(v, longitud);
            LblValidacion.Text = "⚠ La longitud está fuera del rango de la variedad";
            LblValidacion.IsVisible = fueraDeRango;
        }
        else
        {
            LblTallos.Text = "Tallos: -";
            LblValidacion.IsVisible = false;
        }

        PanelCausa.IsVisible = ChkRechazado.IsChecked;
    }

    private async void OnGuardarClicked(object sender, EventArgs e)
    {
        if (PkVariedad.SelectedItem is not Variedad v)
        {
            await DisplayAlert("Validación", "Seleccione la variedad.", "OK");
            return;
        }
        if (!int.TryParse(TxtLongitud.Text, out int longitud) || longitud <= 0)
        {
            await DisplayAlert("Validación", "Ingrese una longitud válida en cm.", "OK");
            return;
        }

        _bonche.CajaId = _cajaId;
        _bonche.VariedadId = v.Id;
        _bonche.Bloque = TxtBloque.Text?.Trim() ?? "";
        _bonche.Cosechador = TxtCosechador.Text?.Trim() ?? "";
        _bonche.LongitudCm = longitud;
        _bonche.Rechazado = ChkRechazado.IsChecked;
        _bonche.CausaRechazo = PkCausa.SelectedItem as string;

        string? error = await App.Db.GuardarBoncheAsync(_bonche);
        if (error != null)
        {
            await DisplayAlert("No permitido", error, "OK");
            return;
        }

        await Navigation.PopAsync();
    }

    private async void OnEliminarClicked(object sender, EventArgs e)
    {
        bool confirmar = await DisplayAlert("Eliminar", "¿Eliminar este bonche?", "Sí", "No");
        if (!confirmar) return;

        string? error = await App.Db.EliminarBoncheAsync(_bonche);
        if (error != null)
        {
            await DisplayAlert("No permitido", error, "OK");
            return;
        }

        await Navigation.PopAsync();
    }
}