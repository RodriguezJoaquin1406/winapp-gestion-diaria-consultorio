namespace WinAppConsultorio.Domain;

public sealed class Doctor
{
    public int DoctorId { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;

    public override string ToString()
    {
        return this.Nombre;
    }
}
