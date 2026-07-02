namespace AcerosApp.Views;
using AcerosApp.Models;
using CommunityToolkit.Maui.Views;
using System.Collections.ObjectModel;
using System.Diagnostics;

public partial class TransferenciasPendientes : ContentPage
{
	string Suc;
    private int TipoAlmacen;
    private readonly ApiServices _api = new ApiServices();

    public ObservableCollection<BusquedaTransferencias> Transferencias { get; set; }

    public TransferenciasPendientes(string sucursal, int Tipo)
	{
		InitializeComponent();
        Suc = sucursal;
        TipoAlmacen = Tipo;
        Transferencias = new ObservableCollection<BusquedaTransferencias>();
        BindingContext = this;
        //CargarTransferencias();
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarTransferencias();
    }

    private async Task CargarTransferencias()
    {
        ApiServices api = new ApiServices();
        var lista = await api.ObtenerTransferenciasAsync(Suc,TipoAlmacen);
        Transferencias.Clear();
        foreach (var transferencia in lista)
        {
            Transferencias.Add(transferencia);
        }
    }

    private async void OnTransferenciaDoubleTapped(object sender, TappedEventArgs e)
    {
        if (sender is Grid grid && grid.BindingContext is BusquedaTransferencias tran)
        {
            cvTransferencias.SelectedItem = tran;
            var popup = new TransferenciaInformacion(tran, TipoAlmacen, Suc);
            var resultado = await this.ShowPopupAsync(popup);
            if(resultado is bool recibido && recibido)
            {
                string sucursal = tran.Sucursal;
                string prefijoSucursal = sucursal.Length >= 3 ? sucursal.Substring(0, 3).ToUpper() : sucursal.ToUpper();
                string folioCompleto = $"TS{prefijoSucursal}={tran.Folio}";
                await DisplayAlert("TRANSFERENCIA", $"Se ha generado el Folio: {folioCompleto}", "OK");
                var ticket = new TicketEntregaMaterial(folioCompleto, Suc, "EntradaTransferencia", "", TipoAlmacen);
                await this.ShowPopupAsync(ticket);
                await GenerarTicketPdf(folioCompleto, Suc, "EntradaTransferencia", "", TipoAlmacen);
                //CARGAR LAS TRANSFERENCIAS PENDIENTES
                await CargarTransferencias();

            }
        }
    }

    private async Task GenerarTicketPdf(string folio,string sucursal,string tipoDocumento,string observaciones,int almacen)
    {
        // Obtener encabezado del ticket
        var datos = await _api.ObtenerDatosTicketMaterial(folio, almacen);

        if (datos == null)
        {
            await DisplayAlert("Error", "No fue posible obtener la información del ticket.", "Aceptar");
            return;
        }

        //// Obtener detalle de productos
        //var productos = await _api.ObtenerDatosProductos(folio, almacen, "Transferencia");
    }
}