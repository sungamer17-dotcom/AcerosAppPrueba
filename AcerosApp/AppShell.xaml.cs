using AcerosApp.Models;
using AcerosApp.Views;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Net.Http;
using System.IO;
using System.Threading.Tasks;
using Font = Microsoft.Maui.Font;
using System.Diagnostics;

namespace AcerosApp
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            var currentTheme = Application.Current!.RequestedTheme;
            // Ejecutar revision de actualizacion
            Task.Run(async () =>
            {
                await Task.Delay(2000); // Espera 2 seg a que la app cargue
                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    await UpdateService.CheckForUpdates();
                });
            });
        }
        
        public static async Task DisplaySnackbarAsync(string message)
        {
            CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();

            var snackbarOptions = new SnackbarOptions
            {
                BackgroundColor = Color.FromArgb("#FF3300"),
                TextColor = Colors.White,
                ActionButtonTextColor = Colors.Yellow,
                CornerRadius = new CornerRadius(0),
                Font = Font.SystemFontOfSize(18),
                ActionButtonFont = Font.SystemFontOfSize(14)
            };

            var snackbar = Snackbar.Make(message, visualOptions: snackbarOptions);

            await snackbar.Show(cancellationTokenSource.Token);
        }

        public static async Task DisplayToastAsync(string message)
        {
            // Toast is currently not working in MCT on Windows
            if (OperatingSystem.IsWindows())
                return;

            var toast = Toast.Make(message, textSize: 18);

            var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await toast.Show(cts.Token);
        }

        private void SfSegmentedControl_SelectionChanged(object sender, Syncfusion.Maui.Toolkit.SegmentedControl.SelectionChangedEventArgs e)
        {
            Application.Current!.UserAppTheme = e.NewIndex == 0 ? AppTheme.Light : AppTheme.Dark;
        }

        private async void OnCerrarSesion_Clicked(object sender, EventArgs e)
        {
            bool Confirmar = await shell.DisplayAlert("Confirmar", "¿Deseas cerrar sesión?", "Si", "No");
            if (Confirmar)
            {
                SesionUsuario.LimpiarSesion();
                Application.Current.MainPage = new Login();
            }
        }

        protected override async void OnNavigating(ShellNavigatingEventArgs args)
        {
            base.OnNavigating(args);

            if (!SesionUsuario.SesionActiva && !args.Target.Location.OriginalString.Contains("Login"))
            {
                args.Cancel();
                await Shell.Current.GoToAsync("//Login");
            }

            if (args.Target.Location.OriginalString.Contains("VentasPage"))
            {
                if (SesionUsuario.IDSucursal == 0)
                {
                    args.Cancel();

                    await Shell.Current.DisplayAlert("Aviso", "Seleccione una sucursal", "OK");
                }
            }
        }

        private async void OnCarritoClicked(object sender, EventArgs e)
        {
            var grid = sender as Grid;
            await grid.ScaleTo(0.8, 50);
            await grid.ScaleTo(1, 50);

            await Navigation.PushAsync(new Carrito());
        }

        //public void ActualizarConteoCarrito(int cantidad)
        //{
        //    // Forzamos que se ejecute en el hilo principal de la interfaz
        //    MainThread.BeginInvokeOnMainThread(() =>
        //    {
        //        if (cantidad > 0)
        //        {
        //            CartCountLabel.Text = cantidad > 9 ? "+9" : cantidad.ToString();
        //            CartBadge.IsVisible = true; // Aquí CartBadge ahora es el Grid
        //        }
        //        else
        //        {
        //            CartBadge.IsVisible = false;
        //        }
        //    });
        //}

        private void EstablecerIconoDefault()
        {
            ImgEmpleado.Source = new FontImageSource
            {
                FontFamily = "AwesomeSolid",
                Glyph = "\uf2bd",
                Color = Colors.White,
                Size = 80
            };
        }

        public void ActualizarPerfilUsuario()
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                lblNombreEmpleado.Text = SesionUsuario.NombreGafete;
                lblPuestoEmpleado.Text = SesionUsuario.PuestoUsuario;
                if (!string.IsNullOrEmpty(SesionUsuario.FotoUsuario)) // Si tiene foto el usuario
                {
                    try
                    {
                        // 1. Convertimos la cadena Base64 a un arreglo de bytes
                        byte[] imageBytes = Convert.FromBase64String(SesionUsuario.FotoUsuario);

                        // 2. Asignamos al Source usando un Stream
                        ImgEmpleado.Source = ImageSource.FromStream(() => new MemoryStream(imageBytes));
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Error al convertir Base64: " + ex.Message);
                        EstablecerIconoDefault();
                    }
                }
                else
                {
                    EstablecerIconoDefault();
                }
            });
        }
    }
}
