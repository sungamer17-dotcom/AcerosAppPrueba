using AcerosApp.Models;
using AcerosApp.Models.Ventas;
using CommunityToolkit.Maui.Views;
using Microsoft.IdentityModel.Abstractions;
using System.Threading.Tasks;

namespace AcerosApp.Views;

public partial class OperacionCarritoPopup : Popup
{
    private readonly ApiServices _api = new ApiServices();


	public string Resultado { get; private set; }
    private bool _procesando = false;
	public OperacionCarritoPopup()
	{
		InitializeComponent();
    }

    private async Task AnimarPresion(View view)
    {
        await view.ScaleTo(0.93, 80, Easing.CubicOut);
        await view.ScaleTo(1, 80, Easing.CubicIn);
    }


	private async void Venta_Clicked(object sender, TappedEventArgs e)
	{
        if (_procesando)
        {
            return;
        }
        _procesando = true;
        try
        {
            if (sender is View view)
            {
                await AnimarPresion(view);
            }
            Resultado = "VENTA";
            Close(Resultado);
        }
        catch(Exception ex)
        {
            await Shell.Current.DisplayAlert("Error",ex.Message,"Aceptar");
        }
        finally
        {
            _procesando = false;
        }
    }

	private async void Cotizacion_Clicked(object sender, TappedEventArgs e)
	{
        if (_procesando)
        {
            return;
        }
        _procesando = true;
        try
        {
            if (sender is View view)
            {
                await AnimarPresion(view);
            }
            Resultado = "COTIZACION";
            Close(Resultado);
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Error",ex.Message,"Aceptar");
        }
        finally
        {
            _procesando = false;
        }
        
    }

    private void Regresar_Clicked(object sender, EventArgs e)
    {
        Close(null);
    }
}