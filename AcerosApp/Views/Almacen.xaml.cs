using AcerosApp.Models;
using CommunityToolkit.Maui.Views;
using System.Threading.Tasks;

namespace AcerosApp.Views;

public partial class Almacen : ContentPage
{
    private ApiServices _api;
    int IDUsuario;
    public int TipoAlmacen { get; set; } = 1;
    public Almacen()
	{
		InitializeComponent();
	}
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            if (_api == null) _api = new ApiServices();
            IDUsuario = SesionUsuario.IDUsuario;
            await CargarSucursales();
            if (SucursalPicker.ItemsSource is List<Sucursal> lista && lista.Count > 0)
            {
                var sucursalSeleccionada = lista.FirstOrDefault(s => s.Nombre == SesionUsuario.NombreSucursal);
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    SucursalPicker.SelectedItem = sucursalSeleccionada;
                });
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error de carga", ex.Message, "OK");
        }
    }

    private void TipoAlmacenSwitch_Toggled(object sender, ToggledEventArgs e)
    {
        TipoAlmacen = e.Value ? 2 : 1;
    }

    private void TapGestureRecognizer_Tapped(object sender, TappedEventArgs e)
    {

    }

    private async void OnVentasRecogidasTapped(object sender, TappedEventArgs e)
    {
        var grid = sender as Grid;
        await grid.ScaleTo(0.8, 50);
        await grid.ScaleTo(1, 50);

        var NombreSucursal = SucursalPicker.SelectedItem as Sucursal;

        await Navigation.PushAsync(new VentasRecogidas(NombreSucursal.Nombre,TipoAlmacen));
    }

    private async void OnTransferenciasPendientesRecibirTapped(object sender, TappedEventArgs e)
    {
        var grid = sender as Grid;
        await grid.ScaleTo(0.8, 50);
        await grid.ScaleTo(1, 50);

        var NombreSucursal = SucursalPicker.SelectedItem as Sucursal;

        await Navigation.PushAsync(new TransferenciasPendientes(NombreSucursal.Nombre, TipoAlmacen));
    }

    private async void OnFoliosPendientesRecibirTapped(object sender, TappedEventArgs e)
    {
        var grid = sender as Grid;
        await grid.ScaleTo(0.8, 50);
        await grid.ScaleTo(1, 50);

        await Navigation.PushAsync(new FoliosPendientesRecibir());
    }

    private async void OnOrdenesCompraPendientesRecibirTapped(object sender, TappedEventArgs e)
    {
        var grid = sender as Grid;
        await grid.ScaleTo(0.8, 50);
        await grid.ScaleTo(1, 50);

        var NombreSucursal = SucursalPicker.SelectedItem as Sucursal;

        await Navigation.PushAsync(new OrdenesCompraPendientes(NombreSucursal.Nombre, TipoAlmacen));
    }

    private void OnActualizarTapped(object sender, TappedEventArgs e)
    {

    }

    private async Task CargarSucursales()
    {
        try
        {
            var sucursales = await _api.ObtenerSucursalesUsuarioAsync(SesionUsuario.IDUsuario);
            if (sucursales == null || sucursales.Count == 0)
            {
                // Si entra aquí, la API devolvió lista vacía o error
                await DisplayAlert("Aviso", "No se encontraron sucursales para este usuario", "OK");
                return;
            }
            SucursalPicker.ItemsSource = sucursales;
            SucursalPicker.ItemDisplayBinding = new Binding(nameof(Sucursal.Nombre));
        }
        catch (Exception ex)
        {
            // Esto te dirá si el error es de JSON, de Red o de Timeout
            await DisplayAlert("Error Interno", ex.ToString(), "OK");
        }
    }
}