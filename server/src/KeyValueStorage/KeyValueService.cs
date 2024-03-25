using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using StepWise.Data.Models;
using StepWise.Encryption;

namespace StepWise.KeyValueStorage;

public class KeyValueService(StepWiseDbContext db, EncryptionService enc) {
    private readonly StepWiseDbContext _db = db;
    private readonly EncryptionService _enc = enc;

    public async Task<List<KeyValue>> List(int orgId, int? workspaceId, bool encrypted) {
        var container = encrypted ? Constants.SecretContainer : Constants.VarContainer;
        var variables = await _db.KeyValues.Where(s => s.OrgId == orgId && s.WorkspaceId == workspaceId && s.Container == container).ToListAsync();
        return variables;
    }

    public async Task<KeyValue> Get(int orgId, int? workspaceId, string name, bool encrypted) {
        var container = encrypted ? Constants.SecretContainer : Constants.VarContainer;
        return await _db.KeyValues.Where(s => s.OrgId == orgId && s.WorkspaceId == workspaceId && s.Name == name && s.Container == container).FirstAsync();
    }

    public async Task<KeyValue> Create(int orgId, int? workspaceId, string name, string value, bool encrypted) {
        var variable = encrypted switch {
            true => await CreateSecret(orgId, workspaceId, name, value),
            false => await CreateVariable(orgId, workspaceId, name, value)
        };

        await _db.KeyValues.AddAsync(variable);
        await _db.SaveChangesAsync();
        return variable;
    }

    public async Task Delete(int orgId, int? workspaceId, string name) {
        await _db.KeyValues.Where(s => s.OrgId == orgId && s.WorkspaceId == workspaceId && s.Name == name).ExecuteDeleteAsync();
    }

    private async Task<KeyValue> CreateSecret(int orgId, int? workspaceId, string name, string value) {
        var key = await _enc.GetKey(orgId);

        using var rsa = key.CreateRSA();
        var encryptedValue = rsa.Encrypt(Encoding.Default.GetBytes(value), RSAEncryptionPadding.OaepSHA512);

        var variable = new KeyValue {
            OrgId = orgId,
            Name = name,
            Value = encryptedValue,
            Container = Constants.SecretContainer,
            KeyId = key.Id
        };

        return variable;
    }

    private Task<KeyValue> CreateVariable(int orgId, int? workspaceId, string name, string value) {
        var valBytes = Encoding.Default.GetBytes(value);

        var variable = new KeyValue {
            OrgId = orgId,
            Name = name,
            Value = valBytes,
            Container = Constants.VarContainer,
        };

        return Task.FromResult(variable);
    }
}