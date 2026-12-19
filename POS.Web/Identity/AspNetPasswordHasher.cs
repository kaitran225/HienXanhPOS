using Microsoft.AspNetCore.Identity;
using POS.Application.Abstractions;
using POS.Core.Models;

namespace POS.Web.Identity;

public sealed class AspNetPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<AppUser> _inner = new();
    private readonly AppUser _user = new();

    public string Hash(string password) => _inner.HashPassword(_user, password);
    public bool Verify(string hash, string password)
    {
        var result = _inner.VerifyHashedPassword(_user, hash, password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
