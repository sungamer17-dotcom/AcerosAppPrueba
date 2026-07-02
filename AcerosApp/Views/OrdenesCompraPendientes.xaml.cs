namespace AcerosApp.Views;
using System.Collections.ObjectModel;
using AcerosApp.Models;
using CommunityToolkit.Maui.Views;

public partial class OrdenesCompraPendientes : ContentPage
{
    string Suc;
    private int TipoAlmacen;
    public ObservableCollection<BusquedaOrdenesCompra> Ordenes { get; set; }

    public OrdenesCompraPendientes(string sucursal,int Tipo)
	{
		InitializeComponent();
        Suc = sucursal;
        TipoAlmacen = Tipo;
        Ordenes = new ObservableCollection<BusquedaOrdenesCompra>();
        BindingContext = this;
        CargarOrdenes();
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarOrdenes();
    }

    private async Task CargarOrdenes()
    {
        ApiServices api = new ApiServices();
        var lista = await api.ObtenerOrdenesAsync(Suc,TipoAlmacen);
        Ordenes.Clear();
        foreach (var orden in lista)
        {
            Ordenes.Add(orden);
        }
    }

    private async void OnOrdenesDoubleTapped(object sender, TappedEventArgs e)
    {
        if (sender is Grid grid && grid.BindingContext is BusquedaOrdenesCompra orden)
        {
            cvOrden.SelectedItem = orden;
            var popup = new OrdenCompraInformacion(orden, Suc, TipoAlmacen);
            var resultado = await this.ShowPopupAsync(popup);
            if (resultado is string estado)
            {
                if (estado == "RECIBIDA")
                {
                    await DisplayAlert("ORDEN DE COMPRA", $"Orden de Compra Entregada Correctamente: {orden.Folio}", "OK");
                }
                else if (estado == "CANCELADA")
                {
                    await DisplayAlert("ORDEN DE COMPRA", $"Orden de Compra Cancelada Correctamente: {orden.Folio}", "OK");
                }
                await CargarOrdenes();
            }
        }
    }
}