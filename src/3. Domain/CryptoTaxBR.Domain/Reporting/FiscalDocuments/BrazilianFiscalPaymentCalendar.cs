namespace CryptoTaxBR.Domain.Reporting.FiscalDocuments;

/// <summary>
/// Datas de vencimento simplificadas para apoio à preparação (último dia civil do mês seguinte à competência).
/// Ajustes de dias úteis e regras específicas devem ser versionados em política fiscal.
/// </summary>
public static class BrazilianFiscalPaymentCalendar
{
  public static DateOnly GetMonthlyDarfDueDate(int competenceYear, int competenceMonth)
  {
    var (dueYear, dueMonth) = competenceMonth == 12
      ? (competenceYear + 1, 1)
      : (competenceYear, competenceMonth + 1);

    var lastDay = DateTime.DaysInMonth(dueYear, dueMonth);
    return new DateOnly(dueYear, dueMonth, lastDay);
  }
}