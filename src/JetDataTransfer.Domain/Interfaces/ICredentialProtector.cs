namespace JetDataTransfer.Domain.Interfaces;

public interface ICredentialProtector
{
    string Encrypt(string plainText);
    string Decrypt(string cipherText);
}
