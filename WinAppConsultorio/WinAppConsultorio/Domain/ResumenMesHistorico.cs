namespace WinAppConsultorio.Domain;

public sealed class ResumenMesHistorico
{
    public int Anio { get; set; }
    public int Mes { get; set; }
    public string NombreMes { get; set; } = string.Empty;
    public int DiasTrabajados { get; set; }
    public decimal RecaudacionTotal { get; set; }
    public decimal GastosTotales { get; set; }
    public decimal GananciaNeta => RecaudacionTotal - GastosTotales;
    public EstadoMesHistorico Estado { get; set; }
}

public enum EstadoMesHistorico
{
    Pasado,
    Actual,
    Futuro
}
