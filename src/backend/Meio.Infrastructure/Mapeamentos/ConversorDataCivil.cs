using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class ConversorDataCivil() : ValueConverter<DateOnly, DateTime>(
    valor => valor.ToDateTime(TimeOnly.MinValue),
    valor => DateOnly.FromDateTime(valor));
