using System;
using System.Text;
using System.Security.Cryptography;
internal static class SessionIdentity {
    internal static string Create(Uri endpoint, string seed, int team, int slot) {
        if (string.IsNullOrWhiteSpace(seed) || team < 0 || slot < 1) throw new ArgumentException("Invalid room identity");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("APFEP-room-v30|"+endpoint.AbsoluteUri+"|"+seed+"|"+team+"|"+slot)));
    }
}
internal sealed class SessionConflictException : System.IO.IOException {
    internal SessionConflictException(string message):base(message) {}
}
