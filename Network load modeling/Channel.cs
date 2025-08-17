using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace NetworkLoadModeling
{
    public class Channel
    {
        private readonly int _capacityBytesPerSec;                     // пропускная способность канала (байт/сек)
        private readonly ConcurrentQueue<byte[]> _packetQueue = new();// потокобезопасная очередь пакетов
        private readonly SemaphoreSlim _queueSemaphore;              // семафор для контроля размера очереди
        private int _currentLoadBytes;                              // текущая нагрузка в байтах (с учетом всех пакетов в обработке)

        //Конструктор
        public Channel(int capacityBytesPerSec, int maxQueueSize)
        {
            _capacityBytesPerSec = capacityBytesPerSec;
            _queueSemaphore = new SemaphoreSlim(maxQueueSize, maxQueueSize);
        }

        // Метод SendDataAsync асинхронно отправляет данных через канал
        public async Task<bool> SendDataAsync(byte[] data, CancellationToken ct)
        {
            // Попытка занять место в очереди без ожидания
            if (!await _queueSemaphore.WaitAsync(0, ct))
                // Очередь переполнена - отбрасываем пакет
                return false;

            try
            {
                // Атомарное увеличение текущей нагрузки
                Interlocked.Add(ref _currentLoadBytes, data.Length);
                // Добавление пакета в очередь
                _packetQueue.Enqueue(data);

                /* Моделирование обработки пакета с учетом пропускной способности:
                 Время обработки delayMs = (размер пакета / пропускную способность) в мс */
                int delayMs = (int)(data.Length / (double)_capacityBytesPerSec * 1000);
                await Task.Delay(delayMs, ct);

                // После обработки удаляем пакет из очереди
                if (_packetQueue.TryDequeue(out _))
                    Interlocked.Add(ref _currentLoadBytes, -data.Length);

                return true;
            }
            finally
            {
                // Освобождаем место в очереди независимо от результата
                _queueSemaphore.Release();
            }
        }

        // Свойства для мониторинга состояния канала

        public int CurrentLoad => _currentLoadBytes;
        public int QueueSize => _packetQueue.Count;
        public int Capacity => _capacityBytesPerSec;
    }
}