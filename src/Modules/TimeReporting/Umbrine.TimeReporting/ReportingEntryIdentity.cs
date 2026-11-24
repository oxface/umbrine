using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Umbrine.TimeReporting;

internal static class ReportingEntryIdentity
{
    internal static Guid For(Guid sourceId, int slot)
    {
        Span<byte> bytes = stackalloc byte[20];
        sourceId.TryWriteBytes(bytes);
        BinaryPrimitives.WriteInt32LittleEndian(bytes[16..], slot);
        return new Guid(SHA256.HashData(bytes).AsSpan(0, 16));
    }
}
