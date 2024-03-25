using System.ComponentModel.DataAnnotations.Schema;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace StepWise.Encryption;

public class RsaKey {
    public Guid Id { get; init; } = Guid.NewGuid();
    public required int OrgId { get; init; }

    public byte[]? PublicKey { get; init; }
    public byte[]? PrivateKey { get; init; }

    [NotMapped]
    public bool Unlocked { get; protected set; } = false;

    public void Unlock(IPersistedDataProtector dp) {
        if (PublicKey is not null) dp.Unprotect(PublicKey);
        if (PrivateKey is not null) dp.Unprotect(PrivateKey);
        Unlocked = true;
    }

    public RSA CreateRSA() {
        if (!Unlocked) throw new Exception("RsaKey must be unlocked before creating RSA instances!");
        var rsa = RSA.Create();
        if (PrivateKey is not null)
            rsa.ImportRSAPrivateKey(PrivateKey, out _);
        else if (PublicKey is not null)
            rsa.ImportRSAPublicKey(PrivateKey, out _);
        else
            throw new Exception("Public and private key material is null");

        return rsa;
    }
}