namespace ec.edu.monster.model
{
    public static class ConfiguracionServidor
    {
        public static string HostDefecto =>
            DeviceInfo.Platform == DevicePlatform.Android ? "10.0.2.2" : "localhost";

        public static string EndpointUrl => $"http://{HostDefecto}:5230/api";
    }
}
