namespace AcerosApp.Views;
using AcerosApp.Models;
using CommunityToolkit.Maui.Views;

public partial class TransferenciaInformacion : Popup
{
    private readonly ApiServices _api = new ApiServices();
    private readonly BusquedaTransferencias _transferencia;
    private List<BusquedaDatosTansferencia> DatosTransferencia = new();
    private readonly int tipoAlmacen;
    string Suc;

    public TransferenciaInformacion(BusquedaTransferencias transferencia, int Almacen, string Sucursal)
    {
        InitializeComponent();
        _transferencia = transferencia;
        tipoAlmacen = Almacen;
        Suc = Sucursal;
        string sucursal = _transferencia.Sucursal;
        string prefijoSucursal = sucursal.Length >= 3 ? sucursal.Substring(0, 3).ToUpper() : sucursal.ToUpper();
        lblFolio.Text = $"TS{prefijoSucursal}={_transferencia.Folio}";
        lblSucursal.Text = $"{_transferencia.Sucursal}";
        _ = CargarDatosTransferencia();
    }

    private async Task CargarDatosTransferencia()
    {
        ApiServices api = new ApiServices();
        int folio = int.Parse(_transferencia.Folio);
        DatosTransferencia = await api.DatosTansferencias(folio,_transferencia.Sucursal,tipoAlmacen);
        cvTransferencias.ItemsSource = DatosTransferencia;
    }

    private async void OnGuardarClicked(object sender, EventArgs e)
    {
        bool continuar = await Application.Current.MainPage.DisplayAlert("Generar Folio de Transferencia", "A continuación se va generar un folio de entrada\n\n¿Desea Continuar?", "SÍ", "NO");

        if (continuar == true)
        {
            await _api.TransferenciaEntregado(_transferencia.Folio, lblFolio.Text, _transferencia.Estatus, Suc, lblSucursal.Text, tipoAlmacen, DatosTransferencia);
            Close(true);
        }
        else
        {
            return;

        }
    }

    private void OnCancelarClicked(object sender, EventArgs e)
    {
        Close(false);
    }
}