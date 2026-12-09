namespace BankaiWeb.Utils
{
    public static class PerfilUsuario
    {
        public const string Administrador = "Administrador";
        public const string Profissional = "Profissional";
        public const string Cliente = "Cliente";

        public const string ProfissionalOuAdmin = $"{Profissional},{Administrador}";
        public const string ClienteOuAdmin = $"{Cliente},{Administrador}";
        public const string TodosPerfis = $"{Cliente},{Profissional},{Administrador}";

        public static readonly string[] Todos =
        {
            Administrador,
            Profissional,
            Cliente
        };

        public static readonly string[] AutoCadastro =
        {
            Cliente,
            Profissional
        };

        public static bool EhPerfilAutoCadastroValido(string? perfil) =>
            !string.IsNullOrWhiteSpace(perfil)
            && AutoCadastro.Any(p => string.Equals(p, perfil, StringComparison.Ordinal));
    }
}
