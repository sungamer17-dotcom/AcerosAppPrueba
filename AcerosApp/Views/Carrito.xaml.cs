using AcerosApp.Models;
using AcerosApp.ViewModels;

namespace AcerosApp.Views;

public partial class Carrito : ContentPage
{
	private CarritoViewModel _viewModel;

	public Carrito()
	{
		InitializeComponent();
		_viewModel = new CarritoViewModel();
		BindingContext = _viewModel;
    }

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _viewModel.CargarCarrito(); // Se llama al metodo que carga el carrito cada vez que entramos
	}
    private readonly ApiServices _api = new ApiServices();

	private async void OnVaciarCarrito_Clicked(object sender, EventArgs e)
	{
        if (SesionUsuario.IDCarrito == 0) return; //En caso de que no tenga un id asignado.
        bool Confirmacion = await DisplayAlert("Vaciar Carrito", "¿Estas seguro que deseas eliminar todos los productos del carrito?", "Si", "Cancelar");
		if (Confirmacion)
		{
			try
			{
				int IDCarritoActual = SesionUsuario.IDCarrito;
				var exito = await _api.VaciarCarritoAsync(IDCarritoActual);
				if (exito)
				{
					SesionUsuario.IDCarrito = 0;
                    SesionUsuario.NombreGafete = null;
                    SesionUsuario.IDClienteCarrito = 0;
                    SesionUsuario.NombreCliente = null;
                    SesionUsuario.FormaEntregaCarrito = null;
                    await _viewModel.CargarCarrito(); //Esto actualiza toda la ventana(lista, botones y total)
                    await DisplayAlert("Borrado", "El carrito ha sido vaciado,", "OK");
				}
			}
            catch (Exception ex)
            {
                await DisplayAlert("Error", "Ocurrió un problema técnico.", "OK");
            }
        }
	}
}