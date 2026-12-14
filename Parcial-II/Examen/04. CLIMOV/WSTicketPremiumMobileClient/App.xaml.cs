using ec.edu.monster.model;
using ec.edu.monster.view;

namespace ec.edu.monster
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            FifaThemeMaui.Apply(false); // Inicia en Modo Claro FIFA 2026 (#WeAre26)
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new NavigationPage(new LoginView())
            {
                BarBackgroundColor = Color.FromArgb("#FFFFFF"),
                BarTextColor = Color.FromArgb("#0F172A")
            });
        }
    }
}
