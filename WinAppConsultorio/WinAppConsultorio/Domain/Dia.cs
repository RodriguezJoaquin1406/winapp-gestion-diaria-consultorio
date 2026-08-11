namespace WinAppConsultorio.Domain;

public sealed class Dia
{
    public DateTime Fecha { get; set; } = DateTime.Today;

    public List<JornadaDoctor> Doctores { get; set; } = [];

    public List<GastoJornada> Gastos { get; set; } = [];

    public string Notas { get; set; } = string.Empty;

    public decimal RecaudacionTotal => Doctores.Sum(doctor => doctor.GananciaTotal);

    public decimal GananciaNetaConsultorio =>
        Doctores.Sum(doctor => doctor.GananciaConsultorio) - Gastos.Sum(gasto => gasto.Monto);
}
