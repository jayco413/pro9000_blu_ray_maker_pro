using System.Data.Common;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Data.Postgres.Repositories
{
    /// <summary>
    /// Reads the current row of a data reader by column name, converting database representations (milliseconds,
    /// snake_case enum names, jsonb text) into domain values.
    /// </summary>
    internal sealed class StudioRow
    {
        private readonly DbDataReader _reader;

        public StudioRow(DbDataReader reader)
        {
            _reader = reader;
        }

        public Guid Guid(string column) => _reader.GetGuid(_reader.GetOrdinal(column));

        public Guid? NullableGuid(string column) => IsNull(column, out int ordinal) ? null : _reader.GetGuid(ordinal);

        public string String(string column) => _reader.GetString(_reader.GetOrdinal(column));

        public string? NullableString(string column) => IsNull(column, out int ordinal) ? null : _reader.GetString(ordinal);

        public int Int32(string column) => _reader.GetInt32(_reader.GetOrdinal(column));

        public int? NullableInt32(string column) => IsNull(column, out int ordinal) ? null : _reader.GetInt32(ordinal);

        public long Int64(string column) => _reader.GetInt64(_reader.GetOrdinal(column));

        public long? NullableInt64(string column) => IsNull(column, out int ordinal) ? null : _reader.GetInt64(ordinal);

        public bool Boolean(string column) => _reader.GetBoolean(_reader.GetOrdinal(column));

        public decimal Decimal(string column) => _reader.GetDecimal(_reader.GetOrdinal(column));

        public byte[]? NullableBytes(string column) => IsNull(column, out int ordinal) ? null : _reader.GetFieldValue<byte[]>(ordinal);

        public DateTimeOffset DateTimeOffset(string column) => _reader.GetFieldValue<DateTimeOffset>(_reader.GetOrdinal(column));

        public DateTimeOffset? NullableDateTimeOffset(string column) =>
            IsNull(column, out int ordinal) ? null : _reader.GetFieldValue<DateTimeOffset>(ordinal);

        public Timecode Timecode(string column) => Domain.Values.Timecode.FromMilliseconds(Int64(column));

        public Timecode? NullableTimecode(string column) =>
            NullableInt64(column) is long ms ? Domain.Values.Timecode.FromMilliseconds(ms) : null;

        public LanguageCode Language(string column) => LanguageCode.Parse(String(column));

        public TEnum Enum<TEnum>(string column)
            where TEnum : struct, Enum => StudioEnumNames.Parse<TEnum>(String(column));

        public AuditInfo Audit() => new(
            String("created_by"),
            DateTimeOffset("created_date"),
            String("modified_by"),
            DateTimeOffset("modified_date"));

        private bool IsNull(string column, out int ordinal)
        {
            ordinal = _reader.GetOrdinal(column);
            return _reader.IsDBNull(ordinal);
        }
    }
}
