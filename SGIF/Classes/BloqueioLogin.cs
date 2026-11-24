using System.Collections.Concurrent;

namespace SGIF.Classes
{
    // Bloqueio temporário contra tentativas de adivinhar senha (força bruta).
    // Depois de várias senhas erradas para o mesmo e-mail, o login desse e-mail
    // fica bloqueado por alguns minutos. Vale para qualquer e-mail digitado (existente ou não),
    // para não revelar quais e-mails têm conta.
    // Fica na memória do servidor (registrado como Singleton): reiniciar o sistema zera os contadores.
    public class BloqueioLogin
    {
        public const int MaximoTentativas = 5;
        public static readonly TimeSpan TempoBloqueio = TimeSpan.FromMinutes(15);

        private class Registro
        {
            public int Falhas;
            public DateTime? BloqueadoAte;
        }

        private readonly ConcurrentDictionary<string, Registro> _registros = new();

        // Se o e-mail está bloqueado, devolve true e quantos minutos faltam
        public bool EstaBloqueado(string email, out int minutosRestantes)
        {
            minutosRestantes = 0;

            if (!_registros.TryGetValue(Chave(email), out Registro? registro))
            {
                return false;
            }

            lock (registro)
            {
                if (registro.BloqueadoAte == null)
                {
                    return false;
                }

                if (registro.BloqueadoAte <= DateTime.UtcNow)
                {
                    // O tempo passou: libera e recomeça a contagem
                    registro.BloqueadoAte = null;
                    registro.Falhas = 0;
                    return false;
                }

                minutosRestantes = (int)Math.Ceiling((registro.BloqueadoAte.Value - DateTime.UtcNow).TotalMinutes);
                return true;
            }
        }

        // Chamar a cada senha errada. Na 5ª falha seguida, bloqueia.
        public void RegistrarFalha(string email)
        {
            Registro registro = _registros.GetOrAdd(Chave(email), _ => new Registro());

            lock (registro)
            {
                registro.Falhas++;

                if (registro.Falhas >= MaximoTentativas)
                {
                    registro.BloqueadoAte = DateTime.UtcNow.Add(TempoBloqueio);
                }
            }
        }

        // Chamar quando o login der certo: zera a contagem
        public void Limpar(string email)
        {
            _registros.TryRemove(Chave(email), out _);
        }

        private static string Chave(string email)
        {
            return (email ?? string.Empty).Trim().ToLowerInvariant();
        }
    }
}
