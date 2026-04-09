namespace JetDataTransfer.Domain.Interfaces;

public record TableInfo(string Schema, string Name, long? RowCount);
public record ColumnInfo(string Name, string DataType, int? MaxLength, bool IsNullable, bool IsPrimaryKey, int OrdinalPosition);
