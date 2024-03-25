using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using StepWise.Data.Models;
using StepWise.Encryption;

namespace StepWise.KeyValueStorage;

public class KeyValueService(StepWiseDbContext db, EncryptionService enc) {
    private readonly StepWiseDbContext _db = db;
    private readonly EncryptionService _enc = enc;

    public async Task<List<KeyValue>> List(int orgId, int? workspaceId, KeyValueType? type) {
        var query = _db.KeyValues.AsNoTracking().Where(s => s.OrgId == orgId && s.WorkspaceId == workspaceId);
        if (type is not null) query.Where(s => s.Type == type);

        var keyValues = await query.Select(kv => new KeyValue() {
            OrgId = kv.OrgId,
            Type = kv.Type,
            Name = kv.Name,
            Value = kv.Type == KeyValueType.Secret ? null : kv.Value,
            KeyId = kv.KeyId
        }).ToListAsync();

        return keyValues;
    }

    public async Task<KeyValue> Get(int orgId, int? workspaceId, string name, KeyValueType type) =>
        await _db.KeyValues.AsNoTracking().Where(s => s.OrgId == orgId && s.WorkspaceId == workspaceId && s.Name == name && s.Type == type).FirstAsync();

    public async Task<KeyValue> GetSecret(int orgId, int? workspaceId, string name, bool unlock) {
        var keyvalue = await Get(orgId, workspaceId, name, KeyValueType.Secret);

        if (unlock) {
            var key = await _enc.GetKey(orgId);
            using var rsa = key.CreateRSA();
            if (keyvalue.Value is not null) keyvalue.Value = rsa.Decrypt(keyvalue.Value, RSAEncryptionPadding.OaepSHA256);
        }

        return keyvalue;
    }

    public async Task<KeyValue> Create(int orgId, int? workspaceId, string name, string value, KeyValueType type) {
        var variable = type switch {
            KeyValueType.Secret => await CreateSecret(orgId, workspaceId, name, value),
            KeyValueType.Variable => await CreateVariable(orgId, workspaceId, name, value)
        };

        await _db.KeyValues.AddAsync(variable);
        await _db.SaveChangesAsync();
        return variable;
    }

    public async Task Delete(int orgId, int? workspaceId, string name, KeyValueType type) {
        await _db.KeyValues.Where(s => s.OrgId == orgId && s.WorkspaceId == workspaceId && s.Name == name && s.Type == type).ExecuteDeleteAsync();
    }

    private async Task<KeyValue> CreateSecret(int orgId, int? workspaceId, string name, string value) {
        var key = await _enc.GetKey(orgId);

        using var rsa = key.CreateRSA();
        var encryptedValue = rsa.Encrypt(Encoding.Default.GetBytes(value), RSAEncryptionPadding.OaepSHA256);

        var variable = new KeyValue {
            Type = KeyValueType.Secret,
            OrgId = orgId,
            Name = name,
            Value = encryptedValue,
            KeyId = key.Id
        };

        return variable;
    }

    private Task<KeyValue> CreateVariable(int orgId, int? workspaceId, string name, string value) {
        var valBytes = Encoding.Default.GetBytes(value);

        var variable = new KeyValue {
            Type = KeyValueType.Variable,
            OrgId = orgId,
            Name = name,
            Value = valBytes,
        };

        return Task.FromResult(variable);
    }
}