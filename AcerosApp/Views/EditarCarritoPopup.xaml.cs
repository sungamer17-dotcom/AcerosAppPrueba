using AcerosApp.Models;
using AcerosApp.ViewModels;
using CommunityToolkit.Maui.Views;
using Microsoft.Maui.Controls;
using System.Threading.Tasks;

namespace AcerosApp.Views;

public partial class EditarCarritoPopup : Popup
{
	public EditarCarritoPopup(int IDCarrito, int IDCliente, string NombreCliente, string Entrega, string Pago, string Inventario, DateTime FechaEnvio)
	{
		InitializeComponent();
		// Se asigna el ViewModel
		BindingContext = new EditarCarritoViewModel(IDCarrito, IDCliente, NombreCliente, Entrega, Pago, Inventario, FechaEnvio, SesionUsuario.IDSucursal, this);
	}

    private void OnClienteTapped(object sender, EventArgs e)
    {
        // Oculta el teclado
        ClienteSearchBar.Unfocus();
        var element = sender as Element;
		var cliente = element?.BindingContext as ClienteModel;

		if (cliente != null)
		{
			var vm = this.BindingContext as EditarCarritoViewModel;
			if (vm != null)
			{
				vm.ClienteSeleccionado = cliente;
				vm.MostrarResultados = false;
				vm.TextoBusqueda = string.Empty;
				vm.ResultadosClientes.Clear();
			}
		}
    }
	private string tipoEdicion = "";
	private void OnCancelarClicked(object sender, EventArgs e)
	{
		Close(null);
	}

    private void OnToggleEntrega_Tapped(object sender, EventArgs e)
    {
		tipoEdicion = "Entrega";
		ListaOpciones.ItemsSource = new List<string> {"Recogido", "Enviado"};
        PanelOpciones.Margin = new Thickness(0, 55, 170, 0); // Ajustamos margen para que caiga en la col 0
		PanelOpciones.IsVisible = true;
        
    }

	private void OnTogglePago_Tapped(object sender, EventArgs e)
	{
		tipoEdicion = "Pago";
		ListaOpciones.ItemsSource = new List<string> { "Contado", "Crédito" };
        PanelOpciones.Margin = new Thickness(170, 55, 0, 0); // Ajustamos margen para que caiga en la col 1
        PanelOpciones.IsVisible = true;
    }

	private void OnToggleInventario_Tapped(object sender, EventArgs e)
	{
		tipoEdicion = "Inventario";
		ListaOpciones.ItemsSource = new List<string> { "PRINCIPAL", "DAÑADO" };
		// Ajustar el Margin del panel si es necesario para que aparezca más abajo
		PanelOpciones.Margin = new Thickness(0, 115, 0, 0);
		PanelOpciones.IsVisible = true;
    }

    private async void ListaOpciones_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
		var seleccion = e.CurrentSelection.FirstOrDefault() as string;
		if (string.IsNullOrWhiteSpace(seleccion))
		{
			return;
		}
        var vm = (EditarCarritoViewModel)this.BindingContext;

		if (tipoEdicion == "Entrega")
			vm.EntregaSeleccionada = seleccion;
		else if (tipoEdicion == "Pago")
			vm.PagoSeleccionado = seleccion;
		else if (tipoEdicion == "Inventario")
			vm.InventarioSeleccionado = seleccion;
			// 2. Esperamos un instante para que el usuario vea el color naranja
			await Task.Delay(150);
        // Limpiamos y cerramos
        ((CollectionView)sender).SelectedItem = null;
        PanelOpciones.IsVisible = false;
    }

	private void OnFondo_Tapped(object sender, EventArgs e)
	{
		// Si el usuario toca el fondo, cerramos el panel de opciones
		ClienteSearchBar.Unfocus();
        if (PanelOpciones.IsVisible)
        {
            PanelOpciones.IsVisible = false;
        }
    }
}