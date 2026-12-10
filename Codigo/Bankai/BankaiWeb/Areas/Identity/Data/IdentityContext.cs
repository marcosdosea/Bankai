using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BankaiWeb.Areas.Identity.Data;

public class IdentityContext : IdentityDbContext<UsuarioIdentity>
{
    public IdentityContext(DbContextOptions<IdentityContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<UsuarioIdentity>(entity =>
        {
            entity.Property(u => u.NomeCompleto)
                .HasMaxLength(100);
        });
    }
}
