using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace BankaiWeb.Areas.Identity.Data;

public class UsuarioIdentity : IdentityUser
{
    [PersonalData]
    [StringLength(100)]
    public string? NomeCompleto { get; set; }

    public int? IdPessoa { get; set; }
}
