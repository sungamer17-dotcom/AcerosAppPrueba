using AcerosApp.Models;
using CommunityToolkit.Maui.Alerts;

namespace AcerosApp.Views;

public partial class DetalleProducto : ContentPage
{
	public Producto Producto { get; set; }
	private int _cantidad = 1;
	public int Cantidad
	{
		get => _cantidad;
		set { _cantidad = value; OnPropertyChanged(); }
	}
	private readonly ApiServices _api = new ApiServices();

	// Aqui se reciben los datos del producto seleccionado en la ventana Ventas
	public DetalleProducto(int ProductoID, int IDSucursal, string NombreSucursal)
	{
		InitializeComponent();
		BindingContext = this;

		CargarProducto(ProductoID, IDSucursal, NombreSucursal);
	}

	private async void CargarProducto(int id, int idSucursal, string nombreSuc)
	{
		try
		{
			var producto = await _api.ObtenerProductoIdAsync(id, idSucursal, nombreSuc, 1);
			if (producto != null)
			{
				this.Producto = producto;
				OnPropertyChanged(nameof(Producto));
			}
		}
		catch(Exception ex)
		{
			await DisplayAlert("Error", "No se pudo cargar el detalle: " + ex.Message, "OK");

        }
	}

    // Métodos para los botones + y -
    private void OnSumarClicked(object sender, EventArgs e)
	{
		if (Cantidad < Producto.Existencia)
		{
			Cantidad++;
		}
	}
    private void OnRestarClicked(object sender, EventArgs e)
	{
		if (Cantidad > 1)
		{
			Cantidad--;
		}
	}

	private async void OnAgregarClicked(object sender, EventArgs e)
	{
		try
		{
            var boton = sender as Button;

            await boton.ScaleTo(0.9, 80);
            await boton.ScaleTo(1, 80);

            int IDEmpleado = SesionUsuario.IDUsuario;
            var exito = await _api.AgregarProductoCarritoAsync(
                IDEmpleado,
                SesionUsuario.IDSucursal,
                Producto.Id,
                Producto.Descripcion,
                Cantidad,
                Producto.Precio);

            if (exito)
            {
                string Mensaje = $"{Producto.Descripcion} agregado.";
                var toast = Toast.Make(Mensaje, CommunityToolkit.Maui.Core.ToastDuration.Short, 16);
                await toast.Show();
                await Navigation.PopAsync();
            }
            else
            {
                await DisplayAlert("Error", "No se puede agregar el producto", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Operacion Rechazada", ex.Message, "OK");
        }
    }
}