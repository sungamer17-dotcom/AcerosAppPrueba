using AcerosApp.Models;
using CommunityToolkit.Maui.Views;
using System.Collections.ObjectModel;

namespace AcerosApp.Views;

public partial class VentasRecogidasPopup : Popup
{
    private BusquedaVentasRecogidas _venta;
    private readonly ApiServices _api = new ApiServices();
    int TipoAlmacen;
    public VentasRecogidasPopup(BusquedaVentasRecogidas venta ,int Tipo)
    {
        InitializeComponent();
        _venta = venta;
        TipoAlmacen = Tipo;
        lblFolio.Text = $"{venta.Folio}";
        lblCliente.Text = $"{venta.Cliente}";
    }

    private async void OnRecibirClicked(object sender, EventArgs e)
    {
        try
        {
            int idEmpleado = 0;
            string tipoEntrega = await _api.ObtenerTipoEntrega(_venta.Folio.ToString(),_venta.Sucursal);
            ////EL PRODUCTO CUENTA CON ORDEN DE CORTE
            //if (!string.IsNullOrWhiteSpace(_venta.OrdenCorte))
            //{
            //    bool continuar = await ValidarOrdenCorte();
            //    if (!continuar) return;
            //}
            idEmpleado = SesionUsuario.IDUsuario;
            bool ok = await _api.VentaEntregado(Convert.ToInt32(_venta.Folio), idEmpleado, tipoEntrega, TipoAlmacen, _venta.Sucursal, _venta.FolioIncremental, _venta.OrdenCorte, _venta.EstatusEntrega);
            if (ok)
            {
                await Application.Current.MainPage.DisplayAlert("VENTA RECOGIDA", "¡Entrega realizada con éxito!", "Aceptar");
                Close(true);
            }
            else
            {
                Close(false);
            }
        }
        catch (Exception ex)
        {
            await Application.Current.MainPage.DisplayAlert("Error", ex.Message,"OK");
        }
    }

    private void OnCancelarClicked(object sender, EventArgs e)
    {
        Close(false);
    }
}