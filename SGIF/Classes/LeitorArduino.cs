using System.IO.Ports;
using System.Text.Json;
using System.Transactions;
using SGIF.Models;

namespace SGIF.Classes;

// Uma linha do Nano corresponde a uma janela de aproximadamente um segundo.
// Só trabalha quando o modo simulação está DESLIGADO (ver ModoSimulacao): nesse caso abre a porta
// serial e grava as leituras reais. Com a simulação ligada, a porta fica fechada (livre para o Monitor Serial).
public class LeitorArduino(
    IConfiguration config,
    IServiceScopeFactory escopos,
    ILogger<LeitorArduino> logger,
    ModoSimulacao modo) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken parada)
    {
        bool avisouConfiguracao = false;

        while (!parada.IsCancellationRequested)
        {
            try
            {
                // Modo simulação: não usa o Arduino
                if (modo.Ativo)
                {
                    await Task.Delay(TimeSpan.FromSeconds(1), parada);
                    continue;
                }

                // A configuração é lida a cada tentativa, para o botão funcionar mesmo se os IDs foram preenchidos depois
                string? porta = config["Arduino:Porta"];
                int? idTemperatura = config.GetValue<int?>("Arduino:IdSensorTemperatura");
                int? idPulsos = config.GetValue<int?>("Arduino:IdSensorPulsos");
                if (string.IsNullOrWhiteSpace(porta) || (idTemperatura == null && idPulsos == null)
                    || idTemperatura is <= 0 || idPulsos is <= 0 || idTemperatura == idPulsos)
                {
                    if (!avisouConfiguracao)
                    {
                        logger.LogError("Coleta do Arduino parada. Configure Arduino:Porta e ao menos um ID de sensor positivo (IDs distintos) em appsettings.json e reinicie o SGIF.");
                        avisouConfiguracao = true;
                    }
                    await Task.Delay(TimeSpan.FromSeconds(5), parada);
                    continue;
                }

                using var serial = new SerialPort(porta, 9600) { DtrEnable = true, ReadTimeout = 3000 };
                serial.Open();
                logger.LogInformation("Coleta do Arduino conectada a {Porta}.", porta);
                while (!parada.IsCancellationRequested && !modo.Ativo)
                {
                    string linha = serial.ReadLine();
                    if (modo.Ativo)
                    {
                        break;   // o usuário ligou a simulação durante a leitura: descarta e fecha a porta
                    }
                    if (!LerAmostra(linha, out decimal? temperatura, out int pulsos))
                    {
                        logger.LogDebug("Linha serial fora do formato do firmware.");
                        continue;
                    }
                    Registrar(idTemperatura, temperatura, idPulsos, pulsos, DateTime.Now);
                }
                logger.LogInformation("Coleta do Arduino encerrada (porta {Porta} liberada).", porta);
            }
            catch (OperationCanceledException)
            {
                // Aplicação encerrando
                return;
            }
            catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException
                                        or InvalidOperationException or ArgumentException
                                        or Microsoft.Data.SqlClient.SqlException or TransactionException)
            {
                logger.LogWarning("Coleta do Arduino interrompida. Nova tentativa em 5 s. {Motivo}", ex.Message);
            }
            await Task.Delay(TimeSpan.FromSeconds(modo.Ativo ? 1 : 5), parada);
        }
    }

    internal static bool LerAmostra(string linha, out decimal? temperatura, out int pulsos)
    {
        temperatura = null;
        pulsos = 0;
        try
        {
            using var documento = JsonDocument.Parse(linha);
            var raiz = documento.RootElement;
            if (raiz.ValueKind != JsonValueKind.Object
                || !raiz.TryGetProperty("pulsos", out var contagem)
                || contagem.ValueKind != JsonValueKind.Number
                || !contagem.TryGetInt32(out pulsos) || pulsos is < 0 or > 65535
                || !raiz.TryGetProperty("temperatura", out var medida))
                return false;

            if (medida.ValueKind == JsonValueKind.Null)
                return true;
            if (medida.ValueKind != JsonValueKind.Number || !medida.TryGetDecimal(out decimal valor)
                || valor is < -55 or > 125)
                return false;
            temperatura = valor;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private void Registrar(int? idTemperatura, decimal? temperatura, int? idPulsos, int pulsos, DateTime instante)
    {
        using var escopo = escopos.CreateScope();
        var sensores = escopo.ServiceProvider.GetRequiredService<Sensores>();
        var processador = escopo.ServiceProvider.GetRequiredService<ProcessadorLeituras>();
        // Persiste a janela e seus alertas juntos, inclusive se o segundo canal falhar.
        using var transacao = new TransactionScope(TransactionScopeOption.Required,
            new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted });
        RegistrarCanal(idTemperatura, temperatura, TiposSensor.Temperatura);
        RegistrarCanal(idPulsos, pulsos, TiposSensor.Pulsos);
        transacao.Complete();

        void RegistrarCanal(int? id, decimal? valor, string tipo)
        {
            if (!id.HasValue || !valor.HasValue)
                return;
            Sensor? sensor = sensores.BuscarPorId(id.Value);
            if (sensor == null || sensor.Tipo != tipo)
                throw new InvalidOperationException($"O ID {id} deve identificar um sensor do tipo {TiposSensor.Nome(tipo)}.");

            processador.Registrar(sensor, valor.Value, instante);
        }
    }
}
