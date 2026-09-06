namespace WinAppConsultorio.Domain;
 
public sealed class ResumenCategoriaGasto
{
    public int CategoriaId { get; set; }
 
    public string NombreCategoria { get; set; } = string.Empty;
 
    public decimal TotalMonto { get; set; }
 
    public int CantidadGastos { get; set; }
}
