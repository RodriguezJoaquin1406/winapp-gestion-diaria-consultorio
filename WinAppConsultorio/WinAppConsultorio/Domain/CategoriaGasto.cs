namespace WinAppConsultorio.Domain;

public sealed class CategoriaGasto
{
    public int CategoriaId { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;

    public override string ToString()
    {
        return this.Nombre;
    }
}
