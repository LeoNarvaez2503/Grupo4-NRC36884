namespace ec.edu.monster.model
{
    public static class ConfiguracionServidor
    {
        private const int PuertoDefecto = 5230;
        private const string Ruta = "/api";

        public static string Host { get; } = LeerPropiedad("servidor.host", "EUREKABANK_HOST", "localhost");
        public static int Puerto { get; } = int.TryParse(LeerPropiedad("servidor.ticketpremium.puerto", "TICKETPREMIUM_PORT", "5230"), out int p) ? p : PuertoDefecto;

        public static string EndpointUrl => $"http://{Host}:{Puerto}{Ruta}";

        private static string LeerPropiedad(string clave, string envVar, string valorDefecto)
        {
            string val = valorDefecto;
            try
            {
                string archivo = Path.Combine(AppContext.BaseDirectory, "servidor.properties");
                if (File.Exists(archivo))
                {
                    foreach (string linea in File.ReadAllLines(archivo))
                    {
                        string l = linea.Trim();
                        if (l.Length == 0 || l.StartsWith('#')) continue;
                        int i = l.IndexOf('=');
                        if (i > 0 && l[..i].Trim() == clave && l[(i + 1)..].Trim().Length > 0)
                            val = l[(i + 1)..].Trim();
                    }
                }
            }
            catch { }
            string? env = Environment.GetEnvironmentVariable(envVar);
            return string.IsNullOrWhiteSpace(env) ? val : env.Trim();
        }
    }
}
