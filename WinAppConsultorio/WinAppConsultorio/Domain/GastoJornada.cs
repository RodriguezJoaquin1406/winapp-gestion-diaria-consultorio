namespace WinAppConsultorio.Domain;

public sealed class GastoJornada
{
    public int GastoId { get; set; }

    public DateTime Fecha { get; set; } = DateTime.Today;

    public int CategoriaId { get; set; }

    public string NombreCategoria { get; set; } = string.Empty;

    public string Descripcion { get; set; } = string.Empty;

    public decimal Monto { get; set; }

    public bool SeDescuentaCaja { get; set; }
}
