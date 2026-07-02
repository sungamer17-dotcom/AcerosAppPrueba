namespace AcerosApp.Views;
using CommunityToolkit.Maui.Views;

public partial class TicketEntregaMaterial : Popup
{
	string FolioTransferencia;
    string Sucursal;
	string Ticket;
	string VentaAnticipada; 
    int TipoAlmacen;
	public TicketEntregaMaterial(string Folio, string Suc, string TipoTicket, string FolioVentaAnticipada, int Almacen)
	{
		InitializeComponent();
		FolioTransferencia = Folio;
        Sucursal = Suc;
		Ticket = TipoTicket;
		VentaAnticipada = FolioVentaAnticipada;
        TipoAlmacen = Almacen;
	}

    private async void OnGuardarPdfClicked(object sender, EventArgs e)
    {

    }
}