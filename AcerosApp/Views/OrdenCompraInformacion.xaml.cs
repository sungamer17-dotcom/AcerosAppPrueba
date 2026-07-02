namespace AcerosApp.Views;

using AcerosApp.Models;
using CommunityToolkit.Maui.Views;

public partial class OrdenCompraInformacion : Popup
{
    private BusquedaOrdenesCompra _orden;
    int TipoAlmacen;
    string Sucursal;
    private readonly ApiServices _api = new ApiServices();

    public OrdenCompraInformacion(BusquedaOrdenesCompra orden, string Suc, int Tipo)
	{
		InitializeComponent();
        _orden = orden;
        Sucursal= Suc;
        TipoAlmacen = Tipo;
        string folioorden = orden.Folio.Substring(1);
        lblFolioOC.Text = $"OC{folioorden}";
        lblProveedor.Text = $"{orden.Proveedor}";
        _ = CargarDatosOrden();
    }

    private async void OnGuardarClicked(object sender, EventArgs e)
    {
        //OBTIENE LOS DATOS DE LA ORDEN DE COMPRA
        var datosOC = await _api.ObtenerDatosOrdenCompra(_orden.Folio);

        if (string.IsNullOrWhiteSpace(txtFolioDocumento.Text))
        {
            await Shell.Current.DisplayAlert("FALTAN DATOS", "INGRESE EL FOLIO DEL DOCUMENTO DE ORDEN DE COMPRA", "ACEPTAR");
            txtFolioDocumento.Focus();
            return;
        }
        // VALIDAR FOLIO PARCIAL ANTES DE GUARDAR
        if (!string.IsNullOrWhiteSpace(datosOC.FolioParcial) && datosOC.Estatus == "Recibida Parcial" && datosOC.FolioParcial != txtFolioDocumento.Text)
        {
            await Shell.Current.DisplayAlert("FOLIO DOCUMENTO DIFERENTE", "FAVOR DE INGRESAR EL MISMO FOLIO QUE SE INGRESO DEL OTRO ALMACEN", "Aceptar");

            txtFolioDocumento.Focus();
            return;
        }
        DateTime fechaDocumento = dtpFechaDocumento.Date;
        var productos = cvProductos.ItemsSource as List<BusquedaDatosOrdenCompra>;
        if (productos == null || productos.Count == 0) return;

        int totalProductos = productos.Count;
        int contador = productos.Count(p =>decimal.TryParse(p.CantidadRecibida, out decimal cantidad) && cantidad == 0m);

        bool confirmacion = false;
        bool confirmacionCancelacion = false;

        //TODOS LOS PRODUCTOS EN 0
        if (contador == totalProductos)
        {
            bool continuar = await Shell.Current.DisplayAlert("CANCELAR RECEPCIÓN", "Todos los productos están en 0.\nLa orden será cancelada.\n\n¿Desea continuar?", "SI", "NO");

            if (!continuar) return;
            confirmacionCancelacion = true;
        }
        //ALGUNOS PRODUCTOS EN 0
        else if (contador > 0)
        {
            bool continuar = await Shell.Current.DisplayAlert("PRODUCTOS EN CERO", $"Existen {contador} productos con cantidad 0.\n¿Desea continuar?", "SI", "NO");

            if (!continuar) return;
            confirmacion = true;
        }
        else
        {
            confirmacion = true;
        }

        bool ok = await _api.OrdenCompraEntregado(Sucursal,Convert.ToInt32(_orden.Folio), txtFolioDocumento.Text, txtObservaciones.Text, datosOC.NombreFactura, TipoAlmacen, fechaDocumento, datosOC.TipoOrden, datosOC.TotalDiasCredito, confirmacionCancelacion, confirmacion, productos);

        if (ok)
        {
            var datos = await _api.OrdenesCompraPedido(_orden.Folio);
            if (datos.ConteoPendientes == 0)
            {
                if (datos.AlmacenExt == "SI" && datos.AlmacenInt == "SI")
                {
                    await _api.ActualizarOrdenTerminada(_orden.Folio);
                }
            }
            else
            {
                await _api.ActualizarOrdenPendiente(_orden.Folio, TipoAlmacen);
            }
            await _api.MovimientoOrdenCompra(_orden.Folio, TipoAlmacen, Sucursal);

            if (confirmacionCancelacion)
            {
                Close("CANCELADA");
            }
            else
            {
                Close("RECIBIDA");
            }
        }
        else
        {
            await Shell.Current.DisplayAlert("ERROR", "No fue posible guardar la recepción.", "ACEPTAR");
        }
    }

    private void OnCancelarClicked(object sender, EventArgs e)
    {
        Close(false);
    }

    //private void OnCloseClicked(object sender, EventArgs e)
    //{
    //    Close(false);
    //}

    private void CantidadRecibida_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is Entry entry)
        {
            string texto = entry.Text ?? "";
            bool puntoEncontrado = false;
            string resultado = new string(texto.Where(c =>
            {
                if (char.IsDigit(c))
                    return true;

                if (c == '.' && !puntoEncontrado)
                {
                    puntoEncontrado = true;
                    return true;
                }
                return false;

            }).ToArray());

            if (entry.Text != resultado)
            {
                entry.Text = resultado;
            }
        }
    }

    private async Task CargarDatosOrden()
    {
        ApiServices api = new ApiServices();
        int folio = int.Parse(_orden.Folio);
        var datos = await api.DatosOrdenCompra(folio, TipoAlmacen);
        cvProductos.ItemsSource = datos;
    }

    private async void CantidadRecibida_Unfocused(object sender, FocusEventArgs e)
    {
        if (sender is Entry entry && entry.BindingContext is BusquedaDatosOrdenCompra producto)
        {
            if (decimal.TryParse(entry.Text, out decimal cantidadRecibida))
            {
                decimal cantidadSolicitada = decimal.Parse(producto.CantidadSolicitada);

                if (cantidadRecibida > cantidadSolicitada)
                {
                    await Shell.Current.DisplayAlert("CANTIDAD INVALIDA","La cantidad recibida no puede superar la cantidad solicitada.","Aceptar");
                    entry.Text = "0.00";
                    return;
                }
                entry.Text = cantidadRecibida.ToString("0.00");
            }
            else
            {
                entry.Text = "0.00";
            }
        }
    }
    private void CantidadRecibida_Completed(object sender, EventArgs e)
    {
        CantidadRecibida_Unfocused(sender, null);
    }
    private void CantidadRecibida_Focused(object sender, FocusEventArgs e)
    {
        if (sender is Entry entry)
        {
            if (decimal.TryParse(entry.Text, out decimal valor) && valor == 0)
            {
                entry.Text = "";
            }
        }
    }

}