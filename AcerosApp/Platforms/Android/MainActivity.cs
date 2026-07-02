using Android.App;
using Android.Content.PM;
using Android.OS;

namespace AcerosApp
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            if (Build.VERSION.SdkInt >= BuildVersionCodes.Lollipop)
            {
                Window.SetStatusBarColor(Android.Graphics.Color.ParseColor("#191970"));
            }
        }
        public override void OnBackPressed()
        {
            if (Microsoft.Maui.Controls.Shell.Current != null && Microsoft.Maui.Controls.Shell.Current.Navigation.NavigationStack.Count > 0) // Si la ruta no es la principal navegamos a hacia atras(..)
            {
                Microsoft.Maui.Controls.Shell.Current.GoToAsync("..");
            }
            else
            {
                // Si ya esta en el menu principal, se minimiza o se cierra
                base.OnBackPressed();
            }
        }
    }
}
