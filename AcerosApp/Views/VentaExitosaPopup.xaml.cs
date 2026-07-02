using CommunityToolkit.Maui.Views;

namespace AcerosApp.Views;

public partial class VentaExitosaPopup : Popup
{
	public VentaExitosaPopup(int folio, string Titulo, string Mensaje)
	{
		InitializeComponent();
		lblTitulo.Text = Titulo;
		lblMensaje.Text = Mensaje;
		lblFolio.Text = folio.ToString();
		Opened += VentaExitosaPopup_Loaded;
	}

	private async void VentaExitosaPopup_Loaded(object? sender, EventArgs e)
	{
		await IconoExito.FadeTo(1, 250);
		await IconoExito.ScaleTo(1, 350, Easing.SpringOut);
	}

	private void Cerrar_Clicked(object sender, EventArgs e)
	{
		Close();
	}
}