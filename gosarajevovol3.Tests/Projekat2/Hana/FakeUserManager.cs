using gosarajevovol3.Models;
using Microsoft.AspNetCore.Identity;

namespace gosarajevovol3.Tests.Projekat2.Hana;

// Zamjenski UserManager za testove ResetPassword metode (bez baze i bez Moq-a).
// Vraca unaprijed zadane vrijednosti i pamti s kojim argumentima je pozvan,
// sto koristimo za data flow testove (provjera da vrijednost stigne od definicije do upotrebe).
internal sealed class FakeUserManager : UserManager<User>
{
    public User? KorisnikZaVratiti { get; set; }
    public IdentityResult RezultatReseta { get; set; } = IdentityResult.Success;

    public int BrojPozivaFindByEmail { get; private set; }
    public int BrojPozivaReset { get; private set; }
    public string? PrimljeniEmail { get; private set; }
    public User? PrimljeniKorisnik { get; private set; }
    public string? PrimljeniToken { get; private set; }
    public string? PrimljenaLozinka { get; private set; }

    public FakeUserManager()
        : base(new PrazanUserStore(), null!, null!, null!, null!, null!, null!, null!, null!)
    {
    }

    public override Task<User?> FindByEmailAsync(string email)
    {
        BrojPozivaFindByEmail++;
        PrimljeniEmail = email;
        return Task.FromResult(KorisnikZaVratiti);
    }

    public override Task<IdentityResult> ResetPasswordAsync(User user, string token, string newPassword)
    {
        BrojPozivaReset++;
        PrimljeniKorisnik = user;
        PrimljeniToken = token;
        PrimljenaLozinka = newPassword;
        return Task.FromResult(RezultatReseta);
    }

    // UserManager zahtijeva store u konstruktoru; nijedna metoda se ne poziva u testovima.
    private sealed class PrazanUserStore : IUserStore<User>
    {
        public void Dispose() { }
        public Task<string> GetUserIdAsync(User user, CancellationToken ct) => throw new NotImplementedException();
        public Task<string?> GetUserNameAsync(User user, CancellationToken ct) => throw new NotImplementedException();
        public Task SetUserNameAsync(User user, string? userName, CancellationToken ct) => throw new NotImplementedException();
        public Task<string?> GetNormalizedUserNameAsync(User user, CancellationToken ct) => throw new NotImplementedException();
        public Task SetNormalizedUserNameAsync(User user, string? normalizedName, CancellationToken ct) => throw new NotImplementedException();
        public Task<IdentityResult> CreateAsync(User user, CancellationToken ct) => throw new NotImplementedException();
        public Task<IdentityResult> UpdateAsync(User user, CancellationToken ct) => throw new NotImplementedException();
        public Task<IdentityResult> DeleteAsync(User user, CancellationToken ct) => throw new NotImplementedException();
        public Task<User?> FindByIdAsync(string userId, CancellationToken ct) => throw new NotImplementedException();
        public Task<User?> FindByNameAsync(string normalizedUserName, CancellationToken ct) => throw new NotImplementedException();
    }
}
