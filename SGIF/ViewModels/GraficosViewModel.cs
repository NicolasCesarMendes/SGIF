namespace SGIF.Models
{
    // Configuração da seção de gráficos (parcial _Graficos), usada no Painel, na Ficha e nos Relatórios
    public class GraficosViewModel
    {
        public string Url { get; set; } = string.Empty;      // endpoint JSON (Home/Serie ou Ficha/Serie)
        public string Titulo { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;     // opcional: mostra só um tipo de sensor
    }
}
