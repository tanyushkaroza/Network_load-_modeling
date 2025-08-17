using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace NetworkLoadModeling
{
    public class Client
    {
        private readonly Server _server;    //сервер
        private readonly Channel _channel; //канал связи
        private readonly int _id;         // идентификатор клиента
        private readonly PerformanceMetrics _metrics;//метрика
        private readonly Random _random = new();//генератор случайных чисел
        private readonly double _requestRate;  // среднее количество запросов в секунду (λ для Пуассона)

        //Конструктор
        public Client(int id, Server server, Channel channel, PerformanceMetrics metrics, double requestRate)
        {
            _id = id;
            _server = server;
            _channel = channel;
            _metrics = metrics;
            _requestRate = requestRate;
        }

        /* Метод RunAsync реального неравномерного потока запросов использует свойство Пуассоновского процесса
         для имитации реального неравномерного потока запросов */
        public async Task RunAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                /* Формула для расчёта случайного времени ожидания между последовательными запросами 
                   intervalMs = -ln(1 - U)/λ * 1000
                   U - случайное число [0,1) (_random.NextDouble())
                   λ - интенсивность запросов (запросов/сек, _requestRate) */
                double intervalMs = -Math.Log(1 - _random.NextDouble()) / _requestRate * 1000;

                // Ожидание рассчитанного интервала (с проверкой отмены)
                await Task.Delay((int)intervalMs, ct);

                // Точное время начала обработки для замера
                var startTime = DateTime.UtcNow;

                // Генерация тестового пакета 100-1000 байт
                var packet = GenerateRandomPacket(100, 1000);

                try
                {
                    // Попытка отправить данные через канал
                    bool success = await _channel.SendDataAsync(packet, ct);
                    if (!success)
                    {
                        // Если канал вернул false (переполнение/ошибка) и фиксация потери пакета
                        _metrics.RecordDroppedPacket();

                        // Переход к следующей итерации
                        continue;
                    }

                    //Обработка успешной отправки пакета
                    await ProcessResponse(packet, startTime, ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        //Метод GenerateRandomPacket генерирует случайный пакет данных
        private byte[] GenerateRandomPacket(int minSize, int maxSize)
        {
            var packet = new byte[_random.Next(minSize, maxSize)];
            _random.NextBytes(packet);
            return packet;
        }

        //Метод ProcessResponse обрабатывает ответ от сервера и записывает метрику
        private async Task ProcessResponse(byte[] packet, DateTime startTime, CancellationToken ct)
        {
            var response = await _server.ProcessRequestAsync(packet, ct);
            long latencyMs = (long)(DateTime.UtcNow - startTime).TotalMilliseconds;
            _metrics.RecordProcessedRequest(latencyMs);
        }
    }
}