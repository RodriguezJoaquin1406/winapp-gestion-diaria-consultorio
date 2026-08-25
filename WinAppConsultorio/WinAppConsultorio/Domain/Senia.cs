
namespace WinAppConsultorio.Domain
{
    internal class Senia
    {
        public Senia() { }

        public int SeniaId { get; set; }

        public decimal Monto { get; set; }

        public DateTime FechaIngreso { get; set; } = DateTime.Today;

        public DateTime FechaEgreso { get; set; } = DateTime.Today;

        public string NombrePaciente { get; set; } = string.Empty;

        public string Notas { get; set; } = string.Empty;
        public bool Activa { get; set; } = false;

    }
}
