using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class ConversorInstanteUtc() : ValueConverter<DateTimeOffset, DateTime>(
    valor => valor.UtcDateTime,
    valor => new DateTimeOffset(DateTime.SpecifyKind(valor, DateTimeKind.Utc)));
