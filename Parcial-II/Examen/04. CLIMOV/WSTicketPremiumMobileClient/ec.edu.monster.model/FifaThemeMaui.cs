namespace ec.edu.monster.model
{
    public static class FifaThemeMaui
    {
        public static bool IsDark { get; private set; } = false; // Modo Claro por defecto igual que CLIWEB y CLIESC

        public static string ThemeButtonText => IsDark ? "☀ Claro" : "🌙 Oscuro";

        public static void Apply(bool dark)
        {
            IsDark = dark;
            var res = Application.Current?.Resources;
            if (res == null) return;

            if (!dark)
            {
                res["BgColor"] = Color.FromArgb("#F3F6FB");
                res["SurfaceColor"] = Color.FromArgb("#FFFFFF");
                res["SurfaceAltColor"] = Color.FromArgb("#EEF3FA");
                res["BorderColor"] = Color.FromArgb("#DCE4F0");
                res["TextColor"] = Color.FromArgb("#0F172A");
                res["TextStrongColor"] = Color.FromArgb("#020617");
                res["MutedColor"] = Color.FromArgb("#475569");
                res["GoldColor"] = Color.FromArgb("#B68209");
                res["PrimaryBgColor"] = Color.FromArgb("#0047AB");
                res["PrimaryTextColor"] = Color.FromArgb("#FFFFFF");
                res["OutlineColor"] = Color.FromArgb("#0047AB");
                res["StadiumBoardColor"] = Color.FromArgb("#EBF1F8");
                res["ZoneBgColor"] = Color.FromArgb("#FFFFFF");
                res["OkTextColor"] = Color.FromArgb("#006B31");
                res["ErrTextColor"] = Color.FromArgb("#B8001A");
            }
            else
            {
                res["BgColor"] = Color.FromArgb("#070D19");
                res["SurfaceColor"] = Color.FromArgb("#0E1A30");
                res["SurfaceAltColor"] = Color.FromArgb("#091326");
                res["BorderColor"] = Color.FromArgb("#22375E");
                res["TextColor"] = Color.FromArgb("#F1F5F9");
                res["TextStrongColor"] = Color.FromArgb("#FFFFFF");
                res["MutedColor"] = Color.FromArgb("#94A3B8");
                res["GoldColor"] = Color.FromArgb("#E5BC4B");
                res["PrimaryBgColor"] = Color.FromArgb("#E5BC4B");
                res["PrimaryTextColor"] = Color.FromArgb("#0B1221");
                res["OutlineColor"] = Color.FromArgb("#E5BC4B");
                res["StadiumBoardColor"] = Color.FromArgb("#0A1529");
                res["ZoneBgColor"] = Color.FromArgb("#10203D");
                res["OkTextColor"] = Color.FromArgb("#86EFAC");
                res["ErrTextColor"] = Color.FromArgb("#FDA4AF");
            }

            if (Application.Current?.Windows.FirstOrDefault()?.Page is NavigationPage nav)
            {
                nav.BarBackgroundColor = dark ? Color.FromArgb("#070D19") : Color.FromArgb("#FFFFFF");
                nav.BarTextColor = dark ? Colors.White : Color.FromArgb("#0F172A");
            }
        }

        public static void Toggle() => Apply(!IsDark);
    }
}
