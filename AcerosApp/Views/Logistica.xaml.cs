using AcerosApp.Models;

namespace AcerosApp.Views;

public partial class Logistica : ContentPage
{
    private ApiServices _api;
    int IDUsuario;
    public Logistica()
	{
		InitializeComponent();
	}

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            if (_api == null)
                _api = new ApiServices();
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
        CargarOpcionesFolio();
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
    //Carga los datos del picker
    private void CargarOpcionesFolio()
    {
        FolioPicker.Items.Clear();
        FolioPicker.Items.Add("TODAS");
        FolioPicker.Items.Add("VENTAS PENDIENTES DE ENVIAR");
        FolioPicker.Items.Add("VENTAS POSTERIORES");
        FolioPicker.Items.Add("VENTAS SURTIDAS");
        FolioPicker.Items.Add("VENTAS ENTREGADAS PENDIENTES DE PAGO");
        FolioPicker.Items.Add("ORDENES COMPRA PENDIENTES DE ENVIAR");
        FolioPicker.Items.Add("TRANSFERENCIAS");
        FolioPicker.SelectedIndex = 0;
    }

    private void FolioPicker_SelectedIndexChanged(object sender, EventArgs e)
    {

    }

    private async void OnHistorialRutasTapped(object sender, TappedEventArgs e)
    {

    }
}