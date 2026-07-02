using AcerosApp.Views;

namespace AcerosApp
{
    public partial class App : Application
    {
        public App()
        {
            try
            {
                InitializeComponent();
                Current.UserAppTheme = AppTheme.Light; 
                MainPage = new NavigationPage(new Login());
            }
            catch (Exception ex)
            {
                //Exception inner = ex;
                //// Buscamos hasta el fondo de la excepción
                //while (inner.InnerException != null)
                //{
                //    inner = inner.InnerException;
                //}

                //// Esto lanzará el mensaje REAL en tu pantalla
                //throw new Exception("EL CULPABLE ES: " + inner.Message);
            }
        }

        //protected override Window CreateWindow(IActivationState? activationState)
        //{
        //    return new Window(new Login());
        //}
    }
}