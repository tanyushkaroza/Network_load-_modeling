using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace NetworkLoadModeling
{
    public static class NetworkSimulator
    {
        /*MonitorProgressAsync реализует фоновый мониторинг состояния системы, 
        периодически выводя ключевые метрики системы */
        private static async Task MonitorProgressAsync(Channel channel,            //канал связи
                                                       PerformanceMetrics metrics,//метрики
                                                       CancellationToken ct)     //токен для контроля отмены
        {
            try
            {
                //цикл работает до тех пор, пока не будет запрошена отмена через токен ct
                while (!ct.IsCancellationRequested)
                {
                    await Task.Delay(2000, ct);//приостанавливает MonitorProgressAsync на 2 секунды
                                              //и освобождает текущий поток во время ожидания

                    var (processed, dropped, avgLatency, lossRate) = metrics.GetMetrics();

                    Console.WriteLine($"Обработано: {processed}, Потеряно: {dropped}, " +
                                      $"Задержка: {avgLatency:F1} мс, Потери: {lossRate:P1}, " +
                                      $"Текущий размер очереди / Текущая нагрузка (байт): {channel.QueueSize}/{channel.CurrentLoad}");
                }
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Мониторинг остановлен");
            }
        }
        public static async Task RunScenarioAsync(string scenarioName,     //название сценария
                                                  int clientCount,        //количество клиентов
                                                  double clientRequestRate, //интенсивность запросов (запросов/сек)
                                                  int channelCapacity,     //пропускная способность канала (байт/сек)
                                                  int maxQueueSize,       //максимальный размер очереди
                                                  int durationSec)       //длительность теста (в секундах)
        {
            Console.WriteLine($"\n─────────── Сценарий {scenarioName} ───────────────────\n" +
                              $"Клиенты: {clientCount} | " +
                              $"Запросов/сек: {clientRequestRate:F1} | " +
                              $"Пропуск. способность: {channelCapacity} байт/сек | " +
                              $"Макс. очередь: {maxQueueSize}\n" +
                              $"────────────────────────────────────────────────────────────────────────────────────────");

            /*Создание токен отмены cts, который сработает через durationSec секунд
            (в классе Program durationSec присвоила значения 10) */
            using var cts = new CancellationTokenSource();
            cts.CancelAfter(TimeSpan.FromSeconds(durationSec));


            /*Создание компонентов системы*/
            var channel = new Channel(channelCapacity, maxQueueSize); //Канал связи
            var metrics = new PerformanceMetrics();                  //метрики
            var server = new Server(channel);                       //сервер


            /*Создаём пустой список для хранения задач Task,
            которые будут предоставлять работу каждого клиента*/
            var tasks = new List<Task>();


            //Цикл создания клиентов
            for (int i = 0; i < clientCount; i++)
            {
                var client = new Client(i + 1, server, channel, metrics, clientRequestRate);
                tasks.Add(client.RunAsync(cts.Token));//запуск клиента и сохранение задачи
            }

            // Запуск фонового мониторинга
            var monitorTask = Task.Run(() => MonitorProgressAsync(channel, metrics, cts.Token));

            try
            {
                // Ожидание завершения всех клиентских задач
                await Task.WhenAll(tasks);
            }
            catch (OperationCanceledException) { }

            // Ожидание завершения мониторинга
            await monitorTask;

            //Итоговый отчёт
            PrintFinalReport(scenarioName, metrics, durationSec);
        }

       
        private static void PrintFinalReport(string scenarioName,        //название сценария
                                             PerformanceMetrics metrics,//метрика
                                             int durationSec)          //длительность теста (в секундах)
        {
            var (processed, dropped, avgLatency, lossRate) = metrics.GetMetrics();
            Console.WriteLine(
                $"\n──────────────────────ИТОГО | Сценария: {scenarioName}\n────────────────────────\n" +
                $"• Всего запросов: {processed + dropped}\n" +
                $"• Производительность: {processed / (double)durationSec:F1} запр/сек\n" +
                $"• Потеряно пакетов: {dropped} ({lossRate:P1})\n" +
                $"• Средняя задержка: {avgLatency:F1} мс\n" +
                $"───────────────────────────────────────────────────────────────────────────");
        }
    }
    
}