using AcerosApp.Models;
//using AVKit;
using Microsoft.Data.SqlClient;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace AcerosApp.Views;

public partial class MenuPrincipal : ContentPage
{
    int IDUsuario;
    private ApiServices _api;
    public MenuPrincipal()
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
            //Consultamos si tiene un carrito en la sucursal actual
            if (SesionUsuario.IDSucursal > 0)
            {
                var resumen = await _api.ObtenerResumenCarritoAsync(IDUsuario, SesionUsuario.IDSucursal);
                SesionUsuario.IDCarrito = resumen.idCarrito;
                SesionUsuario.IDClienteCarrito = resumen.idCliente;
                SesionUsuario.NombreCliente = resumen.nombreCliente;
                SesionUsuario.FormaEntregaCarrito = resumen.formaEntrega;
                ActualizarConteoCarrito(resumen.conteo);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error de carga", ex.Message, "OK");
        }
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

    private async void OnCarritoClicked(object sender, EventArgs e)
    {
        var grid = sender as Grid;
        await grid.ScaleTo(0.8, 50);
        await grid.ScaleTo(1, 50);

        await Navigation.PushAsync(new Carrito());
    }

    public void ActualizarConteoCarrito(int cantidad)
    {
        // Forzamos que se ejecute en el hilo principal de la interfaz
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (cantidad > 0)
            {
                CartCountLabel.Text = cantidad > 9 ? "+9" : cantidad.ToString();
                CartBadge.IsVisible = true; // Aquí CartBadge ahora es el Grid
            }
            else
            {
                CartBadge.IsVisible = false;
            }
        });
    }
    private async void SucursalPicker_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (SucursalPicker.SelectedItem is not Sucursal sucursal)
        {
            return;
        }
        // Guardamos la seleccion
        SesionUsuario.IDSucursal = sucursal.IdSucursal;
        SesionUsuario.NombreSucursal = sucursal.Nombre;

        // Refrescamos el carrito ya que estamos en otra sucursal
        var resumen = await _api.ObtenerResumenCarritoAsync(SesionUsuario.IDUsuario, SesionUsuario.IDSucursal);

        SesionUsuario.IDCarrito = resumen.idCarrito;
        SesionUsuario.IDClienteCarrito = resumen.idCliente;
        SesionUsuario.NombreCliente = resumen.nombreCliente;
        SesionUsuario.FormaEntregaCarrito = resumen.formaEntrega;
        if (Shell.Current is AppShell shell)
        {
            ActualizarConteoCarrito(resumen.conteo);
        }
    }

    private async void OnVentasTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//Ventas");
    }

    private async void OnAlmacenTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//Almacen");
    }

    private async void OnCajasTapped(object sender, EventArgs e)
    {

    }

    private async void OnLogisticaTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//Logistica");
    }
}