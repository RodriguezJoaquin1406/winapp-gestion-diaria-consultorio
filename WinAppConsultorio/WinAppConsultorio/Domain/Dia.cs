namespace WinAppConsultorio.Domain;

public sealed class Dia
{
    public DateTime Fecha { get; set; } = DateTime.Today;

    public List<JornadaDoctor> Doctores { get; set; } = [];

    public List<GastoJornada> Gastos { get; set; } = [];

    public string Notas { get; set; } = string.Empty;

    public decimal RecaudacionTotal => Doctores.Sum(doctor => doctor.GananciaTotal);

    public decimal TotalEfectivoIngresado => Doctores.Sum(doctor => doctor.MontoGananciaEfectivo);

    public decimal TotalTransferenciaIngresado => Doctores.Sum(doctor => doctor.MontoGananciaTransferencia);

    public decimal TotalSeniasIngresado => Doctores.Sum(doctor => doctor.MontoGananciaSenia?.Monto ?? 0m);

    public decimal TotalGastos => Gastos.Sum(gasto => gasto.Monto);

    public decimal TotalGastosEfectivoCaja => Gastos.Where(gasto => gasto.SeDescuentaCaja).Sum(gasto => gasto.Monto);

    public decimal TotalGastosTransferencia => Gastos.Where(gasto => !gasto.SeDescuentaCaja).Sum(gasto => gasto.Monto);

    public decimal SaldoEfectivoEnCaja => TotalEfectivoIngresado - TotalGastosEfectivoCaja;

    public decimal GananciaNetaConsultorio =>
        Doctores.Sum(doctor => doctor.GananciaConsultorio) - TotalGastos;

    public decimal GananciaNetaGlobal => RecaudacionTotal - TotalGastos;
}
