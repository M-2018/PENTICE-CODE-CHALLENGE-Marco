using System.Security.Cryptography;
using Pentice.Backend.Domain;

namespace Pentice.Backend.Infrastructure;

public class AlphanumericCodeGenerator : ICodeGenerator
{
    private const string Alphabet = "abcdefghijklmnopqrstuvwxyz0123456789";
    private const int Length = 5;

    public string Generate()
    {
        Span<char> chars = stackalloc char[Length];
        for (int i = 0; i < Length; i++)
            chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        return new string(chars);
    }
}