namespace SGIF.Classes
{
    // Define sozinha os limites de alarme (atenção e crítico) quando o usuário deixa os campos vazios.
    //
    // Ordem de decisão:
    //  1) Se o usuário informou a faixa de medição (mínimo e máximo): atenção em 70% e crítico em 90% da faixa.
    //  2) Senão, usa o valor padrão do tipo de sensor (tabela abaixo).
    //  3) Se o usuário informou só um dos limites, o outro é calculado a partir dele.
    //
    // ATENÇÃO: os valores da tabela abaixo são referências gerais (vibração: zonas da norma ISO 10816;
    // temperatura: referência usual de mancais). Para basear no dataset do Kaggle, basta trocar
    // estes números pelos percentis calculados dele (ex.: atenção = P95 e crítico = P99 das leituras
    // de equipamentos sem falha); o restante do sistema não muda.
    public static class LimitesPadrao
    {
        private const decimal PercentualAtencao = 0.70m;
        private const decimal PercentualCritico = 0.90m;

        // Tabela por tipo de sensor: (atenção, crítico)
        private static (decimal Atencao, decimal Critico) PadraoDoTipo(string tipo)
        {
            return tipo switch
            {
                "Vibracao" => (4.5m, 7.1m),        // mm/s
                "Temperatura" => (80m, 100m),      // °C
                _ => (70m, 90m)
            };
        }

        // Completa os limites que estiverem vazios. Devolve true se algum foi definido automaticamente.
        public static bool Completar(string tipo, decimal? minimo, decimal? maximo,
                                     ref decimal? atencao, ref decimal? critico)
        {
            if (atencao.HasValue && critico.HasValue)
            {
                return false;
            }

            if (!atencao.HasValue && !critico.HasValue)
            {
                if (minimo.HasValue && maximo.HasValue && maximo > minimo)
                {
                    decimal faixa = maximo.Value - minimo.Value;
                    atencao = Math.Round(minimo.Value + faixa * PercentualAtencao, 2);
                    critico = Math.Round(minimo.Value + faixa * PercentualCritico, 2);
                }
                else
                {
                    var padrao = PadraoDoTipo(tipo);
                    atencao = padrao.Atencao;
                    critico = padrao.Critico;
                }
            }
            else if (critico.HasValue)
            {
                // Só o crítico foi informado: atenção 20% abaixo dele
                atencao = Math.Round(critico.Value - Math.Max(Math.Abs(critico.Value) * 0.2m, 0.01m), 2);
            }
            else
            {
                // Só a atenção foi informada: crítico 25% acima dela
                critico = Math.Round(atencao!.Value + Math.Max(Math.Abs(atencao.Value) * 0.25m, 0.01m), 2);
            }

            return true;
        }
    }
}
