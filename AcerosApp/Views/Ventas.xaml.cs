namespace AcerosApp.Views;

using AcerosApp.Models;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Views;
using Microsoft.Extensions.Logging.Abstractions;
using Syncfusion.Maui.Toolkit.NumericEntry;
//using AudioUnit;
//using AVFoundation;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;

public partial class Ventas : ContentPage, INotifyPropertyChanged
{
    private List<Producto> _todosProductos; // todos los productos (simulación)
    private ObservableCollection<Producto> _productosFiltrados;
    private readonly ApiServices _api;
    int idSucursalSel;
    string nombreSucursalSel;
    bool _navegando = false;
    bool SeleccionManual = false;
    bool IsBusy = false;
    public Ventas()
	{
		InitializeComponent();
        _api = new ApiServices();
        EditarCarritoCommand = new Command(OnEditarCarrito);
        BindingContext = this;
    }

    public ICommand EditarCarritoCommand { get; set; }

    private async void OnEditarCarrito()
    {
        if (IsBusy)
        {
            return;
        }
        IsBusy = true;
        try
        {
            if (SesionUsuario.IDCarrito == 0)
            {
                int nuevoCarrito = await _api.CrearCarritoAsync(SesionUsuario.IDUsuario, 1 ,SesionUsuario.IDSucursal);
                if (nuevoCarrito <= 0)
                {
                    await Application.Current.MainPage.DisplayAlert("Error", "No se pudo inicializar el carrito de ventas.", "OK");
                    return;
                }
                Debug.WriteLine($"Nuevo carrito creado: {nuevoCarrito}");
                SesionUsuario.IDCarrito = nuevoCarrito;
                SesionUsuario.IDClienteCarrito = 1;
            }

            var popup = new EditarCarritoPopup(
                SesionUsuario.IDCarrito,
                SesionUsuario.IDClienteCarrito,
                NombreCliente,
                FormaEntrega,
                TipoPago,
                Inventario,
                FechaEnvio);

            var resultado = await Shell.Current.CurrentPage.ShowPopupAsync(popup);

            if (resultado is bool guardado && guardado)
            {
                await InicializacionPantallaVentasAsync();
            }
        }
        catch (Exception ex)
        {
            await Application.Current.MainPage.DisplayAlert("Error", $"No se pudo abrir el editor: {ex.Message}", "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await InicializacionPantallaVentasAsync();
    }

    private async Task InicializacionPantallaVentasAsync()
    {
        SetCargando(true);
        try
        {
            idSucursalSel = SesionUsuario.IDSucursal;
            nombreSucursalSel = SesionUsuario.NombreSucursal;

            //Consultamos si tiene un carrito en la sucursal actual
            var resumen = await _api.ObtenerResumenCarritoAsync(SesionUsuario.IDUsuario, idSucursalSel);
            SesionUsuario.IDCarrito = resumen.idCarrito;
            SesionUsuario.IDClienteCarrito = resumen.idCliente;
            SesionUsuario.NombreCliente = resumen.nombreCliente;
            SesionUsuario.FormaEntregaCarrito = resumen.formaEntrega;
            ActualizarConteoCarrito(resumen.conteo);
            //Cargamos los datos del carrito(en caso de tener uno abierto)
            await CargarInformacionVenta();

            //Si el usuario escribio algo en el buscador, refrescamos
            if (!string.IsNullOrWhiteSpace(BuscarProducto.Text))
            {
                // Reemplaza por el nombre exacto de tu método de búsqueda (ej: BuscarProductosBaseAsync())
                await EjecutarBusqueda();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error al recargar la ventana completa: {ex.Message}");
            await Application.Current.MainPage.DisplayAlert("Error de Red", "No se pudieron sincronizar los datos de venta.", "OK");
        }
        finally
        {
            SetCargando(false);
        }
    }

    private async void OnCarritoClicked(object sender, EventArgs e)
    {
        var grid = sender as Grid;
        await grid.ScaleTo(0.8, 50);
        await grid.ScaleTo(1, 50);

        await Navigation.PushAsync(new Carrito());
    }

    public void ActualizarConteoCarrito(int cantidad)
    {
        // Forzamos que se ejecute en el hilo principal de la interfaz
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (cantidad > 0)
            {
                CartCountLabel.Text = cantidad > 9 ? "+9" : cantidad.ToString();
                CartBadge.IsVisible = true; // Aquí CartBadge ahora es el Grid
            }
            else
            {
                CartBadge.IsVisible = false;
            }
        });
    }

    private CancellationTokenSource _cts;

    private void SetCargando(bool estaCargando)
    {
        CargandoOverlay.IsVisible = estaCargando;
        ProductosDisp.IsEnabled = !estaCargando;
    }

    private async Task CargarProductos()
    {
        // Cancelar búsqueda anterior si el usuario sigue escribiendo
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        try
        {
            // Validar texto
            var TextoPnl = BuscarProducto.Text?.Trim();
            if (string.IsNullOrEmpty(TextoPnl))
            {
                ListaProductos.ItemsSource = null;
                ListaProductos.IsVisible = false;
                PanelBusqueda.IsVisible = false;
                return;
            }
            //Esperar 300 ms antes de buscar
            await Task.Delay(300, _cts.Token);
            //Se llama a la api
            var productos = await _api.ObtenerProductosLigeros(TextoPnl);
            bool HayProductos = productos.Any();
            ListaProductos.ItemsSource = productos;
            PanelBusqueda.IsVisible = productos.Any();
            ListaProductos.IsVisible = productos.Any();
            PanelBusquedaVacia.IsVisible = false;
            PanelSinResultado.IsVisible = !HayProductos;
        }
        catch (TaskCanceledException)
        {
            // Normal: el usuario sigue escribiendo
        }

    }

    private async Task EjecutarBusqueda(string textoSelec = null)
    {
        var texto = (textoSelec ?? BuscarProducto.Text)?.Trim();
        if (string.IsNullOrWhiteSpace(texto))
        {
            //await CargarPopularesDefault();
            return;
        }
        SetCargando(true);
        // Cambiamos el título para indicar que son resultados
        TituloSeccion.Text = $"Resultados para: \"{texto}\"";
        BuscarProducto.Text = texto;
        var productos = await _api.BuscarProductosAsync(texto, idSucursalSel, nombreSucursalSel, SesionUsuario.IDClienteCarrito);
        ProductosDisp.ItemsSource = productos;
        PanelBusqueda.IsVisible = false;
        BuscarProducto.Unfocus();
        SetCargando(false);
    }

    private async Task CargarPopularesDefault()
    {
        SetCargando(true);
        TituloSeccion.Text = "Los más vendidos del mes";
        var populares = await _api.BuscarProductosPopularesAsync(idSucursalSel, nombreSucursalSel, SesionUsuario.IDClienteCarrito);
        MainThread.BeginInvokeOnMainThread(() =>
        {
            ProductosDisp.ItemsSource = populares;
            PanelBusqueda.IsVisible = false;
            SetCargando(false);
        });
    }

    private async void BuscarProducto_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is SearchBar searchBar)
        {
            string texto = e.NewTextValue ?? "";
            texto = texto.ToUpper(); // Convertir a mayusculas

            //Eliminar comillas y acentos simples
            texto = texto.Replace("\"", "")
                .Replace("'", "")
                .Replace("´", "");
            if (searchBar.Text != texto)//Solo actualizar si cambio(evita loops)
            {
                searchBar.Text = texto;
                return;
            }

            if (string.IsNullOrWhiteSpace(texto))
            {
                ListaProductos.ItemsSource = null;
                ListaProductos.IsVisible = false;
                PanelBusqueda.IsVisible = false;
                // Lista principal de productos
                ProductosDisp.ItemsSource = null;
                PanelBusquedaVacia.IsVisible = true;
                PanelSinResultado.IsVisible = false;
                TituloSeccion.Text = "";
                return;
            }
        }
        if (SeleccionManual)
        {
            return;
        }
        await CargarProductos();
    }

    private void BuscarProducto_Focused(object sender, FocusEventArgs e)
    {
        
    }

    private void BuscarProducto_Unfocused(object sender, FocusEventArgs e)
    {
        PanelBusqueda.IsVisible = false;
    }

    private void ListaSeleccionados_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {

    }

    private void AgregarCarrito_Clicked(object sender, EventArgs e)
    {

    }

    private void Producto_Tapped(object sender, EventArgs e)
    {

    }

    private async void BuscarProducto_SearchButtonPressed(object sender, EventArgs e)
    {
        await EjecutarBusqueda();
    }

    private async void OnVerDetalle_Clicked(object sender, EventArgs e)
    {
        var button = sender as Button;
        var producto = button?.CommandParameter as Producto; // Asegúrate que el tipo sea 'Producto'

        if (producto != null)
        {
            // Navegamos pasando el ID y los datos de sucursal que ya tienes en la clase
            await Navigation.PushAsync(new DetalleProducto(producto.Id, idSucursalSel, nombreSucursalSel));
        }
    }

    private async void OnProductoTap(object sender, TappedEventArgs e)
    {
        if (_navegando)
        {
            return;
        }
        try
        {
            _navegando = true;
            if (sender is Border card)
            {
                // Animacion tipo presion
                await card.ScaleTo(0.95, 80);
                await card.ScaleTo(1, 80);
            }

            var producto = e.Parameter as Producto;
            if (producto == null)
            {
                return;
            }
            // Abrir detalle del producto
            await Navigation.PushAsync(new DetalleProducto(producto.Id, idSucursalSel, nombreSucursalSel));
        }
        finally
        {
            await Task.Delay(300);
            _navegando = false;
        }
        
    }

    private async void OnCardLoaded(object sender, EventArgs e)
    {
        if (sender is Border card)
        {
            // pequeña variacion para que no aparezcan todas al mismo tiempo
            await Task.Delay(Random.Shared.Next(20,120));

            await Task.WhenAll(
                card.FadeTo(1, 250, Easing.CubicOut),
                card.TranslateTo(0,0,250, Easing.CubicOut));
        }
    }

    private void OnImagenLoaded(object sender, EventArgs e)
    {
        //var img = sender as Image;
        //var producto = img.BindingContext as Producto;
        //if (producto?.ImagenSource != null)
        //{
        //    img.Source = producto.ImagenSource;
        //}
    }

    private async void ListaProductos_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var productoSeleccionado = e.CurrentSelection.FirstOrDefault() as ProductoBusqueda;

        if (productoSeleccionado != null)
        {
            SeleccionManual = true; // Se bloquea la busqueda
            PanelBusqueda.IsVisible = false;
            BuscarProducto.Unfocus();
            await EjecutarBusqueda(productoSeleccionado.Descripcion); // Se llama a la busqueda con el producto que hemos seleccionado
            ((CollectionView)sender).SelectedItem = null;
            SeleccionManual = false; // Se libera para la siguiente
        }
    }

    private void BuscarProducto_Unfocused_1(object sender, FocusEventArgs e)
    {

    }

    private void OnSumarCantidad_Clicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        var producto = boton.CommandParameter as Producto;

        if (producto != null && producto.Cantidad < producto.Existencia)
        {
            producto.Cantidad++;
        }
    }

    private void OnRestarCantidad_Clicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        var producto = boton.CommandParameter as Producto;
        if (producto != null && producto.Cantidad > 1)
        {
            producto.Cantidad--;
        }
    }
    // Metodo para agregar directo al carrito
    private async void OnAgregarCarrito_Clicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        var producto = boton?.CommandParameter as Producto;
        if (producto == null)
        {
            return;
        }
        if (producto.Existencia <= 0)
        {
            await DisplayAlert("Sin existencia", $"El producto {producto.Descripcion} no tiene existencias disponibles", "OK");
            return;
        }
        try
        {
            //Animacion de feedback
            await boton.ScaleTo(0.9, 80);
            await boton.ScaleTo(1, 80);
            int IDEmpleado = SesionUsuario.IDUsuario;

            var exito = await _api.AgregarProductoCarritoAsync(
                IDEmpleado,
                SesionUsuario.IDSucursal,
                producto.Id,
                producto.Descripcion,
                producto.Cantidad,
                producto.Precio);
            if (exito)
            {
                var resumen = await _api.ObtenerResumenCarritoAsync(SesionUsuario.IDUsuario, SesionUsuario.IDSucursal);

                if (resumen.idCarrito > 0)
                {
                    SesionUsuario.IDCarrito = resumen.idCarrito; //Guardamos el id carrito en caso de agregar un producto nuevo.
                    SesionUsuario.IDClienteCarrito = resumen.idCliente;
                    SesionUsuario.NombreCliente = resumen.nombreCliente;
                    SesionUsuario.FormaEntregaCarrito = resumen.formaEntrega;
                    ActualizarConteoCarrito(resumen.conteo);
                }

                // Resetear cantidad a 1 después de agregar
                producto.Cantidad = 1;
                string Mensaje = $"{producto.Descripcion} agregado.";
                var toast = Toast.Make(Mensaje, CommunityToolkit.Maui.Core.ToastDuration.Short, 16);
                await toast.Show();
                //await DisplayAlert("Carrito", $"{producto.Descripcion} agregado", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Operacion Rechazada", ex.Message, "OK");
        }
    }
    // --- PROPIEDADES PARA EL XAML ---
    private string _nombreCliente;
    public string NombreCliente
    {
        get => _nombreCliente;
        set { _nombreCliente = value; OnPropertyChanged(); }
    }

    private string _tipoPago;
    public string TipoPago
    {
        get => _tipoPago;
        set { _tipoPago = value; OnPropertyChanged(); }
    }

    private string _formaEntrega;
    public string FormaEntrega
    {
        get => _formaEntrega;
        set { _formaEntrega = value; OnPropertyChanged(); }
    }

    private string _inventario;
    public string Inventario
    {
        get => _inventario;
        set { _inventario = value; OnPropertyChanged(); }
    }

    private DateTime _fechaEnvio = DateTime.Today;
    public DateTime FechaEnvio
    {
        get => _fechaEnvio;
        set { _fechaEnvio = value; OnPropertyChanged(); }
    }

    public async Task CargarInformacionVenta()
    {
        if (SesionUsuario.IDCarrito == 0)
        {
            CargarValoresPorDefecto();
            return;
        }
        var data = await _api.ObtenerEncabezadoCarritoAsync(SesionUsuario.IDCarrito);
        if (data != null && data.existe)
        {
            SesionUsuario.IDClienteCarrito = data.idCliente;
            NombreCliente = data.nombreCliente;
            TipoPago = data.tipoPago;
            FormaEntrega = data.formaEntrega;
            Inventario = data.tipoInventario;
            FechaEnvio = data.fechaEnvio ?? DateTime.Today;
        }
    }

    private void CargarValoresPorDefecto()
    {
        NombreCliente = "PUBLICO GENERAL";
        FormaEntrega = "Recogido";
        TipoPago = "Contado";
        Inventario = "PRINCIPAL";
        FechaEnvio = DateTime.Today; // Fecha Actual
    }

    public event PropertyChangedEventHandler PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private async void OnEditarCarrito_Clicked(object sender, EventArgs e)
    {

    }
}