namespace Harv.Edc.Application.Abstractions;

public interface ISecretProtector
{
    string Protect(string plaintext);
    string Unprotect(string value);
    string KeyedHash(string value);
}
