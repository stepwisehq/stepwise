using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using StepWise.Data.Models;

namespace StepWise.Encryption;

public class EncryptionService(
    IDataProtectionProvider dp,
    StepWiseDbContext db
) {
    private readonly IPersistedDataProtector _dp = (IPersistedDataProtector)dp.CreateProtector("EncryptionService");
    private readonly StepWiseDbContext _db = db;

    public async Task<RsaKey> CreateKey(int orgId) {
        using var rsa = RSA.Create(3072);
        var pubKey = rsa.ExportRSAPublicKey();
        var privKey = rsa.ExportRSAPrivateKey();

        var encPubKey = _dp.Protect(pubKey);
        var encPrivKey = _dp.Protect(privKey);

        var key = new RsaKey {
            OrgId = orgId,
            PublicKey = encPubKey,
            PrivateKey = encPrivKey,
        };

        await _db.Keys.AddAsync(key);
        await _db.SaveChangesAsync();
        _db.Entry(key).State = EntityState.Detached;

        return key;
    }

    public async Task<RsaKey> GetKey(int orgId) {
        var key = await _db.Keys.AsNoTracking().Where(k => k.OrgId == orgId).FirstOrDefaultAsync();
        if (key is null) key = await CreateKey(orgId);
        key.Unlock(_dp);
        return key;
    }
}