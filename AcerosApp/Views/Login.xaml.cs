using AcerosApp.Models;
using AcerosApp.Services;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using System.Text.Json;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
namespace AcerosApp.Views;

public partial class Login : ContentPage
{
    int ID = 0;
    int IDEASISTENCIA = 0;
    int IDEmpleadoJ = 0;
    int IDEncargado = 0;
    string SucursalUsuario = "";
    int Inasistencia;
    int Justificantes;
    string TotalConteo;
    string PuestoEmpleado;
    string IDNotificacionAsistencia;
    string EstatusJustificanteVisto;

    public Login()
	{
		InitializeComponent();
        VersionLabel.Text = $"Versión {AppInfo.Current.VersionString}";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Task.Delay(500);
        await Task.Run(async () =>
        {
            await UpdateService.CheckForUpdates(progreso =>
            {
                if (!DownloadOverlay.IsVisible)
                {
                    MainContent.IsEnabled = false;// Mostramos el panel de bloqueo antes de que inicie el proceso.
                    DownloadOverlay.IsVisible = true;
                }
                UpdateProgressBar.Progress = progreso; // Actualizamos la barra de 0 a 1
                PercentLabel.Text = $"{Math.Round(progreso * 100)}%"; // Texto porcentaje
                if (progreso >= 1)
                {
                    DownloadOverlay.IsVisible = false;
                    MainContent.IsEnabled = true;
                }
            });
        });
    }
    private readonly ApiServices _api = new ApiServices();
    private async Task ProbarConexion()
    {
        try
        {
            using (SqlConnection con = Conexion.Obtnerconexion())
            {
                con.Open();
                await Application.Current.MainPage.DisplayAlert("Éxito", "Conexión exitosa", "OK");
            }
        }
        catch (Exception ex)
        {
            await Application.Current.MainPage.DisplayAlert("Error de conexión", ex.Message, "OK");
        }
    }
    
    private async void CrearUsuario_Clicked(object sender, EventArgs e)
    {
        FrameSugerencias.IsVisible = false;
        //await Navigation.PushAsync(new CrearUsuario());
    }

    private async void InicioSesion_Clicked(object sender, EventArgs e)
    {
        try
        {
            FrameSugerencias.IsVisible = false;
            LoaderOverlay.IsVisible = true;
            Loader.IsRunning = true;

            var user = NombreUsuario.Text;
            var pass = Contraseña.Text;

            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
            {
                DisplayAlert("Datos Incompletos", "Por favor, introduzca su usuario y contraseña", "OK");
                return;
            }
            var usuario = await _api.LoginAsync(user, pass);

            if (usuario != null)
            {
                GuardarUsuarioHistorial(user);
                // Guardar en sesión (ejemplo simple con clase estática)
                SesionUsuario.IDUsuario = usuario.Id;
                SesionUsuario.Usuario = usuario.UsuarioNombre;
                SesionUsuario.PuestoUsuario = usuario.Puesto;
                SesionUsuario.NombreSucursal = usuario.SucursalUsuario;
                SesionUsuario.FotoUsuario = usuario.FotoUsuario;
                SesionUsuario.NombreGafete = usuario.NombreGafete;
                string NombreIniciado = usuario.UsuarioNombre;
                //await DisplayAlert("Acceso Concedido", "¡Bienvenido " + NombreIniciado + "!", "OK");

                // Navegar al menú principal
                var nuevoshell = new AppShell();
                App.Current.MainPage = nuevoshell;
                nuevoshell.ActualizarPerfilUsuario(); //Cargar Perfil(foto y datos) en el AppShell

                string PrimerNombre = usuario.UsuarioNombre?.Trim().Split(' ').FirstOrDefault() ?? "Usuario";
                //Creamos el TOAST
                string MensajeBienvenida = $"¡Bienvenido, {PrimerNombre}! Acceso concedido en {usuario.SucursalUsuario}.";
                var duracion = ToastDuration.Short;
                double tamañoMensaje = 14;

                var toast = Toast.Make(MensajeBienvenida, duracion, tamañoMensaje);
                await toast.Show();
            }
            else
            {
                await DisplayAlert("Fallo de Autenticación", "El usuario o la contraseña son incorrectos. Si el problema persiste, contacte al administrador del sistema.", "OK");
            }
        }
        catch(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[LOGIN_CRASH] Error letal: {ex.Message} | Fuente: {ex.Source}");

            // Mensaje limpio
            await DisplayAlert("Error de Conexión", "No se pudo establecer comunicación con el servidor. Verifique su conexión a la red interna.", "OK");
        }
        finally 
        {
            Loader.IsRunning = false;
            LoaderOverlay.IsVisible = false;
        }
    }

    private void GuardarUsuarioHistorial(string usuario)
    {
        var json = Preferences.Get("HistorialUsuarios", "[]");
        var lista = JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();

        if (lista.Contains(usuario))
        {
            lista.Remove(usuario);
        }
        lista.Add(usuario);
        Preferences.Set("HistorialUsuarios", JsonSerializer.Serialize(lista));
    }

    private void FiltrarYMostrarSugerencias(string textobusqueda)
    {
        var json = Preferences.Get("HistorialUsuarios", "[]");
        var historial = JsonSerializer.Deserialize<List<string>>(json);
        if (historial == null || !historial.Any())
        {
            FrameSugerencias.IsVisible = false;
            return;
        }
        List<string> filtrados;
        if (string.IsNullOrWhiteSpace(textobusqueda))
        {
            filtrados = historial.AsEnumerable().Reverse().Take(3).ToList();
        }
        else
        {
            filtrados = historial.Where(u => u.ToLower().Contains(textobusqueda.ToLower())).Take(3).ToList();
        }

        if (filtrados.Any())
        {
            ListaSugerencias.ItemsSource = filtrados;
            FrameSugerencias.IsVisible = true;
        }
        else
        {
            FrameSugerencias.IsVisible = false;
        }
    }

    private void NombreUsuario_Completed(object sender, EventArgs e)
    {
        Contraseña.Focus();
    }

    private void Contraseña_Completed(object sender, EventArgs e)
    {
        InicioSesion_Clicked(sender, e);
    }

    private void VerContraseña_Clicked(object sender, EventArgs e)
    {
        Contraseña.IsPassword = !Contraseña.IsPassword;

        var FuenteIcono = VerContraseña.Source as FontImageSource;
        if (FuenteIcono != null)
        {
            FuenteIcono.Glyph = Contraseña.IsPassword ? "\uf06e" : "\uf070";
        }
    }

    private void NombreUsuario_TextChanged(object sender, TextChangedEventArgs e)
    {
        FiltrarYMostrarSugerencias(NombreUsuario.Text);
    }

    private void OnUsuarioSugeridoTapped(object sender, EventArgs e)
    {
        var usuarioseleccionado = (sender as Label).Text;
        NombreUsuario.Text = usuarioseleccionado;
        FrameSugerencias.IsVisible = false;
    }

    private void NombreUsuario_Focused(object sender, FocusEventArgs e)
    {
        FiltrarYMostrarSugerencias(NombreUsuario.Text);
    }

    private void NombreUsuario_Unfocused(object sender, FocusEventArgs e)
    {
        FrameSugerencias.IsVisible = false;
    }
}