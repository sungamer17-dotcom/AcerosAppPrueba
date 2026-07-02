using Microsoft.Data.SqlClient;
using AcerosApp.Models;
using System.Collections.ObjectModel;
using CommunityToolkit.Maui.Views;

namespace AcerosApp.Views;

public partial class VentasRecogidas : ContentPage
{
    string Suc;
    private int TipoAlmacen;
    public ObservableCollection<BusquedaVentasRecogidas> Ventas { get; set; }

    public VentasRecogidas(string sucursal,int Tipo)
	{
		InitializeComponent();
        Suc = sucursal;
        TipoAlmacen = Tipo;
        Ventas = new ObservableCollection<BusquedaVentasRecogidas>();
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarVentas();
    }

    private async Task CargarVentas()
    {
        ApiServices api = new ApiServices();
        var lista = await api.ObtenerVentasRecogidasAsync(Suc, TipoAlmacen);
        Ventas.Clear();
        foreach (var venta in lista)
        {
            Ventas.Add(venta);
        }
    }

    private async void OnVentaDoubleTapped(object sender, TappedEventArgs e)
    {
        if (sender is Grid grid && grid.BindingContext is BusquedaVentasRecogidas venta)
        {
            cvVentas.SelectedItem = venta;
            var popup = new VentasRecogidasPopup(venta, TipoAlmacen);
            var resultado = await this.ShowPopupAsync(popup);
            if (resultado is bool recibido && recibido)
            {
                await DisplayAlert("VENTA RECOGIDA", $"Entrega Realizada con Exito", "OK");
                //CARGA DE NUEVO LAS VENTAS RECOGIDAS QUE ESTEN PENDIENTES
                await CargarVentas();
            }
        }
    }
}