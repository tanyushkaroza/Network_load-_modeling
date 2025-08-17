using System;
namespace NetworkLoadModeling
{
        public class PerformanceMetrics
        {
            private int _processedRequests; // Количество успешно обработанных запросов
            private int _droppedPackets;   // Количество потерянных пакетов
            private long _totalLatencyMs; // Общая задержка всех обработанных запросов (в миллисекундах)
            private readonly object _lock = new(); // Объект для синхронизации доступа к полям класса

        public void RecordProcessedRequest(long latencyMs)
            {
                lock (_lock)
                {
                    _processedRequests++;         // Инкрементируем счетчик успешно обработанных запросов
                    _totalLatencyMs += latencyMs;// Добавляем время задержки к общей сумме задержек всех обработанных запросов
                }
            }

        public void RecordDroppedPacket()
            {
                lock (_lock)
                {
                    _droppedPackets++;// Инкрементируем счетчик потерянных пакетов
                }
            }

        public (int processed, int dropped, double avgLatency, double lossRate) GetMetrics()
            {
                lock (_lock)
                {
                    double avgLatency = _processedRequests > 0 ?
                                        _totalLatencyMs / (double)_processedRequests : 0;//Вычисление средней задержки обработки запроса
                    double lossRate = (_processedRequests + _droppedPackets) > 0?        
                                       _droppedPackets / (double)(_processedRequests + _droppedPackets): 0;//Вычисление коэффициента потерь пакетов
                    return (_processedRequests, _droppedPackets, avgLatency, lossRate);
                }
            }
        }
    }