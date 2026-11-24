namespace SGIF.Classes
{
    // Guarda se o sistema está em modo SIMULAÇÃO (leituras geradas pelo sistema)
    // ou em modo REAL (leituras vindas do Arduino/IoT). Os dois serviços de leitura
    // (SimuladorLeituras e LeitorArduino) consultam este objeto a cada rodada, então
    // dá para trocar de modo sem reiniciar o sistema.
    // Registrado como Singleton: o mesmo objeto é compartilhado por todo o sistema.
    // O valor inicial vem de appsettings.json (Simulador:Ativo); depois de um reinício
    // volta a esse valor.
    public class ModoSimulacao
    {
        private volatile bool _ativo;

        public ModoSimulacao(IConfiguration config)
        {
            _ativo = config.GetValue<bool>("Simulador:Ativo");
        }

        public bool Ativo => _ativo;

        public void Definir(bool ativo)
        {
            _ativo = ativo;
        }
    }
}
