using System.Security.Cryptography;

namespace StepWise.Encryption;


public static class Constants {
    public static readonly int RSAKeySize = 3072;
    public static readonly RSAEncryptionPadding RSAPadding = RSAEncryptionPadding.OaepSHA256;
}