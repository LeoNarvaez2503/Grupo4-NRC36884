namespace ec.edu.monster.model;

// Numeración del calendario FIFA 2026. No depende de cómo se escriba cada selección.
public static class GruposMundial
{
    public const string Todos = "Todos los grupos";
    public const string Eliminatorias = "Eliminatorias";
    public static readonly string[] Opciones =
    [
        Todos, "Grupo A", "Grupo B", "Grupo C", "Grupo D", "Grupo E", "Grupo F",
        "Grupo G", "Grupo H", "Grupo I", "Grupo J", "Grupo K", "Grupo L", Eliminatorias
    ];

    public static string Obtener(string codigo)
    {
        if (codigo is not { Length: 7 } || !codigo.StartsWith("PAR-", System.StringComparison.Ordinal)
            || !int.TryParse(codigo.AsSpan(4), out int numero))
            return "Sin grupo";

        return numero switch
        {
            1 or 2 or 25 or 28 or 53 or 54 => "Grupo A",
            3 or 5 or 26 or 27 or 49 or 50 => "Grupo B",
            6 or 7 or 30 or 31 or 51 or 52 => "Grupo C",
            4 or 8 or 29 or 32 or 59 or 60 => "Grupo D",
            9 or 11 or 34 or 35 or 55 or 56 => "Grupo E",
            10 or 12 or 33 or 36 or 57 or 58 => "Grupo F",
            14 or 16 or 38 or 40 or 65 or 66 => "Grupo G",
            13 or 15 or 37 or 39 or 63 or 64 => "Grupo H",
            17 or 18 or 42 or 43 or 61 or 62 => "Grupo I",
            19 or 20 or 41 or 44 or 71 or 72 => "Grupo J",
            21 or 24 or 45 or 48 or 69 or 70 => "Grupo K",
            22 or 23 or 46 or 47 or 67 or 68 => "Grupo L",
            >= 73 and <= 104 => Eliminatorias,
            _ => "Sin grupo"
        };
    }
}
