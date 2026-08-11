namespace WinAppConsultorio.Domain;

public sealed class JornadaDoctor
{
    public DateTime Fecha { get; set; } = DateTime.Today;

    public int DoctorId { get; set; }

    public string NombreDoctor { get; set; } = string.Empty;

    public decimal GananciaDoctor { get; set; }

    public decimal GananciaConsultorio { get; set; }

    public decimal GananciaTotal => GananciaDoctor + GananciaConsultorio;
}
