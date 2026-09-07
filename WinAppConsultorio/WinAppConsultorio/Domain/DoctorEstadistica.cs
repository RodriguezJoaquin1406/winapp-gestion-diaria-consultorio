namespace WinAppConsultorio.Domain;

public sealed class DoctorEstadistica
{
    public int DoctorId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public int DiasTrabajados { get; set; }
    public decimal TotalGananciaDoctor { get; set; }
    public decimal TotalGananciaConsultorio { get; set; }
    public decimal TotalRecaudado => TotalGananciaDoctor + TotalGananciaConsultorio;
}
