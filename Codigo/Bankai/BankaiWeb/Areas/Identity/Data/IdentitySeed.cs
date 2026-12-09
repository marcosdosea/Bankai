using BankaiWeb.Utils;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BankaiWeb.Areas.Identity.Data;

public static class IdentitySeed
{
    public static async Task InicializarAsync(
        IServiceProvider serviceProvider,
        IHostEnvironment environment,
        IConfiguration configuration)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeed");

        try
        {
            var identityContext = services.GetRequiredService<IdentityContext>();
            if (identityContext.Database.IsRelational())
            {
                await identityContext.Database.MigrateAsync();
            }

            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            await GarantirPerfisAsync(roleManager);

            if (environment.IsDevelopment())
            {
                var userManager = services.GetRequiredService<UserManager<UsuarioIdentity>>();
                var adminEmail = configuration["SeedAdmin:Email"] ?? "admin@bankai.com";
                var adminPassword = configuration["SeedAdmin:Password"] ?? "Admin@123";
                var adminNome = configuration["SeedAdmin:Nome"] ?? "Administrador Bankai";

                await GarantirAdministradorDesenvolvimentoAsync(
                    userManager,
                    adminEmail,
                    adminPassword,
                    adminNome,
                    logger);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Não foi possível inicializar o banco de dados ou os perfis do Identity.");
        }
    }

    public static async Task GarantirPerfisAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var perfil in PerfilUsuario.Todos)
        {
            if (!await roleManager.RoleExistsAsync(perfil))
            {
                await roleManager.CreateAsync(new IdentityRole(perfil));
            }
        }
    }

    public static async Task GarantirAdministradorDesenvolvimentoAsync(
        UserManager<UsuarioIdentity> userManager,
        string email,
        string senha,
        string nomeCompleto,
        ILogger? logger = null)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
        {
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin == null)
        {
            admin = new UsuarioIdentity
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                NomeCompleto = nomeCompleto
            };

            var resultado = await userManager.CreateAsync(admin, senha);
            if (!resultado.Succeeded)
            {
                var erros = string.Join("; ", resultado.Errors.Select(e => e.Description));
                logger?.LogWarning("Falha ao criar administrador inicial ({Email}): {Erros}", email, erros);
                return;
            }
        }

        if (!await userManager.IsInRoleAsync(admin, PerfilUsuario.Administrador))
        {
            await userManager.AddToRoleAsync(admin, PerfilUsuario.Administrador);
        }
    }
}
